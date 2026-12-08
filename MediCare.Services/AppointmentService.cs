using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.DTOs;
using MediCare.Services.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

public interface IAppointmentService
{
    Task<List<TimeSlotDto>> GetAvailableSlotsAsync(int doctorId, DateOnly date);
    Task<AppointmentDto> BookAsync(BookAppointmentDto dto, UserContext user);
    Task<AppointmentDto> GetByIdAsync(int id, UserContext user);
    Task<List<AppointmentDto>> GetMineAsync(AppointmentStatus? status, UserContext user);
    Task<AppointmentDto> ConfirmAsync(int id, UserContext user);
    Task<AppointmentDto> RejectAsync(int id, string? reason, UserContext user);
    Task<AppointmentDto> CancelAsync(int id, string? reason, UserContext user);
    Task<AppointmentDto> RescheduleAsync(int id, RescheduleAppointmentDto dto, UserContext user);
    Task<AppointmentDto> StartAsync(int id, UserContext user);
    Task<AppointmentDto> CompleteAsync(int id, UserContext user);
    Task<AppointmentDto> MarkNoShowAsync(int id, UserContext user);
}

public class AppointmentService(MediCareDbContext db, INotificationService notifications) : IAppointmentService
{
    private static readonly AppointmentStatus[] ActiveStatuses =
        { AppointmentStatus.Pending, AppointmentStatus.Confirmed, AppointmentStatus.InProgress };

    // ---------- Slots ----------

    public async Task<List<TimeSlotDto>> GetAvailableSlotsAsync(int doctorId, DateOnly date)
    {
        var doctor = await FindBookableDoctorAsync(doctorId);
        return await ComputeSlotsAsync(doctor, date, ignoreAppointmentId: null);
    }

    // ---------- Booking ----------

    public async Task<AppointmentDto> BookAsync(BookAppointmentDto dto, UserContext user)
    {
        if (!user.IsPatient) throw new ForbiddenException("Only patients can book appointments.");

        var settings = await GetSettingsAsync();
        if (settings.MaintenanceMode) throw new BadRequestException("Booking is temporarily unavailable.");
        if (dto.Type == AppointmentType.Online && !settings.AllowOnlineAppointments)
            throw new BadRequestException("Online appointments are not enabled.");

        var patient = await db.Patients.FirstOrDefaultAsync(p => p.UserId == user.UserId)
            ?? throw new BadRequestException("Patient profile not found.");
        var doctor = await FindBookableDoctorAsync(dto.DoctorId);

        var slot = (await ComputeSlotsAsync(doctor, dto.AppointmentDate, null))
            .FirstOrDefault(s => s.StartTime == dto.StartTime)
            ?? throw new BadRequestException("This time slot is not available.");

        var appointment = new Appointment
        {
            DoctorId = doctor.DoctorId,
            PatientId = patient.PatientId,
            AppointmentDate = dto.AppointmentDate,
            StartTime = slot.StartTime,
            EndTime = slot.EndTime,
            ConsultationFee = doctor.ConsultationFee,
            Type = dto.Type,
            Reason = dto.Reason,
            Status = AppointmentStatus.Pending
        };
        db.Appointments.Add(appointment);
        await SaveBookingAsync(appointment);

        var loaded = await LoadAsync(appointment.AppointmentId);
        await notifications.SendAsync(loaded.Doctor.UserId, NotificationType.AppointmentBooked,
            "New appointment request", $"{loaded.Patient.User.FullName} requested an appointment on {When(loaded)}.",
            loaded.AppointmentId);
        return Map(loaded);
    }

    // ---------- Read ----------

    public async Task<AppointmentDto> GetByIdAsync(int id, UserContext user)
    {
        var a = await LoadAsync(id);
        if (!IsParticipant(a, user)) throw new ForbiddenException();
        return Map(a);
    }

    public async Task<List<AppointmentDto>> GetMineAsync(AppointmentStatus? status, UserContext user)
    {
        var query = Query().AsNoTracking();
        if (user.IsDoctor) query = query.Where(a => a.Doctor.UserId == user.UserId);
        else if (user.IsPatient) query = query.Where(a => a.Patient.UserId == user.UserId);
        else if (!user.IsAdmin) throw new ForbiddenException();

        if (status != null) query = query.Where(a => a.Status == status);

        var list = await query.OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.StartTime).ToListAsync();
        return list.Select(Map).ToList();
    }

    // ---------- Doctor decisions ----------

    public async Task<AppointmentDto> ConfirmAsync(int id, UserContext user)
    {
        var a = await LoadForDoctorAsync(id, user);
        RequireStatus(a, AppointmentStatus.Pending);
        a.Status = AppointmentStatus.Confirmed;
        await SaveAsync(a);
        await NotifyAsync(a.Patient.UserId, NotificationType.AppointmentConfirmed, "Appointment confirmed",
            $"Your appointment on {When(a)} was confirmed.", a);
        return Map(a);
    }

    public async Task<AppointmentDto> RejectAsync(int id, string? reason, UserContext user)
    {
        var a = await LoadForDoctorAsync(id, user);
        RequireStatus(a, AppointmentStatus.Pending);
        a.Status = AppointmentStatus.Rejected;
        a.CancellationReason = reason;
        await SaveAsync(a);
        await NotifyAsync(a.Patient.UserId, NotificationType.AppointmentRejected, "Appointment rejected",
            $"Your appointment request on {When(a)} was rejected." + (string.IsNullOrWhiteSpace(reason) ? "" : $" Reason: {reason}"), a);
        return Map(a);
    }

    public async Task<AppointmentDto> StartAsync(int id, UserContext user)
    {
        var a = await LoadForDoctorAsync(id, user);
        RequireStatus(a, AppointmentStatus.Confirmed);
        a.Status = AppointmentStatus.InProgress;
        await SaveAsync(a);
        return Map(a);
    }

    public async Task<AppointmentDto> CompleteAsync(int id, UserContext user)
    {
        var a = await LoadForDoctorAsync(id, user);
        RequireStatus(a, AppointmentStatus.InProgress);
        a.Status = AppointmentStatus.Completed;
        await SaveAsync(a);
        return Map(a);
    }

    public async Task<AppointmentDto> MarkNoShowAsync(int id, UserContext user)
    {
        var a = await LoadForDoctorAsync(id, user);
        RequireStatus(a, AppointmentStatus.Confirmed);
        if (a.AppointmentDate.ToDateTime(a.StartTime) > DateTime.Now)
            throw new BadRequestException("The appointment time has not arrived yet.");
        a.Status = AppointmentStatus.NoShow;
        await SaveAsync(a);
        return Map(a);
    }

    // ---------- Cancel / reschedule ----------

    public async Task<AppointmentDto> CancelAsync(int id, string? reason, UserContext user)
    {
        var a = await LoadAsync(id, track: true);
        if (!IsParticipant(a, user)) throw new ForbiddenException();
        if (a.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
            throw new BadRequestException("Only pending or confirmed appointments can be cancelled.");

        if (user.IsPatient)
        {
            var settings = await GetSettingsAsync();
            if (!settings.AllowPatientCancellation) throw new ForbiddenException("Cancellation by patients is disabled.");
            RequireDeadline(a, settings.CancellationDeadlineHours, "cancelled");
        }

        a.Status = AppointmentStatus.Cancelled;
        a.CancellationReason = reason;
        a.CancelledAt = DateTime.UtcNow;
        await SaveAsync(a);

        foreach (var other in OtherParties(a, user))
            await NotifyAsync(other, NotificationType.AppointmentCancelled, "Appointment cancelled",
                $"The appointment on {When(a)} was cancelled." + (string.IsNullOrWhiteSpace(reason) ? "" : $" Reason: {reason}"), a);
        return Map(a);
    }

    public async Task<AppointmentDto> RescheduleAsync(int id, RescheduleAppointmentDto dto, UserContext user)
    {
        var a = await LoadAsync(id, track: true);
        if (!IsParticipant(a, user) || user.IsAdmin) throw new ForbiddenException();
        if (a.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
            throw new BadRequestException("Only pending or confirmed appointments can be rescheduled.");

        if (user.IsPatient)
        {
            var settings = await GetSettingsAsync();
            if (!settings.AllowPatientRescheduling) throw new ForbiddenException("Rescheduling by patients is disabled.");
            RequireDeadline(a, settings.RescheduleDeadlineHours, "rescheduled");
        }

        var slot = (await ComputeSlotsAsync(a.Doctor, dto.AppointmentDate, a.AppointmentId))
            .FirstOrDefault(s => s.StartTime == dto.StartTime)
            ?? throw new BadRequestException("This time slot is not available.");

        a.AppointmentDate = dto.AppointmentDate;
        a.StartTime = slot.StartTime;
        a.EndTime = slot.EndTime;
        if (user.IsPatient) a.Status = AppointmentStatus.Pending; // the doctor must confirm the new time
        await SaveBookingAsync(a);

        foreach (var other in OtherParties(a, user))
            await NotifyAsync(other, NotificationType.AppointmentRescheduled, "Appointment rescheduled",
                $"The appointment was moved to {When(a)}.", a);
        return Map(a);
    }

    // ---------- Helpers ----------

    private IQueryable<Appointment> Query() => db.Appointments
        .Include(a => a.Doctor).ThenInclude(d => d.User)
        .Include(a => a.Doctor).ThenInclude(d => d.Specialization)
        .Include(a => a.Patient).ThenInclude(p => p.User);

    private async Task<Appointment> LoadAsync(int id, bool track = false)
    {
        var query = track ? Query() : Query().AsNoTracking();
        return await query.FirstOrDefaultAsync(a => a.AppointmentId == id)
            ?? throw new NotFoundException("Appointment not found.");
    }

    private async Task<Appointment> LoadForDoctorAsync(int id, UserContext user)
    {
        var a = await LoadAsync(id, track: true);
        if (!user.IsDoctor || a.Doctor.UserId != user.UserId)
            throw new ForbiddenException("Only the appointment's doctor can do this.");
        return a;
    }

    private async Task SaveAsync(Appointment a)
    {
        a.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Saves a new/moved appointment. If two people grab the same slot at the same moment, the database's
    /// unique index rejects the second one and we turn that into a friendly 400 instead of a 500.
    /// </summary>
    private async Task SaveBookingAsync(Appointment a)
    {
        try
        {
            await SaveAsync(a);
        }
        catch (DbUpdateException)
        {
            var taken = await db.Appointments.AsNoTracking().AnyAsync(x =>
                x.DoctorId == a.DoctorId && x.AppointmentDate == a.AppointmentDate &&
                x.StartTime == a.StartTime && x.AppointmentId != a.AppointmentId &&
                ActiveStatuses.Contains(x.Status));
            if (!taken) throw;

            if (db.Entry(a).State == EntityState.Added) db.Entry(a).State = EntityState.Detached;
            throw new BadRequestException("This time slot was just booked by someone else. Please choose another time.");
        }
    }

    private Task NotifyAsync(string userId, NotificationType type, string title, string message, Appointment a) =>
        notifications.SendAsync(userId, type, title, message, a.AppointmentId);

    private static IEnumerable<string> OtherParties(Appointment a, UserContext actor) =>
        new[] { a.Doctor.UserId, a.Patient.UserId }.Where(id => id != actor.UserId);

    private static bool IsParticipant(Appointment a, UserContext u) =>
        u.IsAdmin || (u.IsDoctor && a.Doctor.UserId == u.UserId) || (u.IsPatient && a.Patient.UserId == u.UserId);

    private static void RequireStatus(Appointment a, AppointmentStatus expected)
    {
        if (a.Status != expected)
            throw new BadRequestException($"The appointment must be {expected} (it is {a.Status}).");
    }

    private static void RequireDeadline(Appointment a, int hours, string action)
    {
        if (DateTime.Now.AddHours(hours) > a.AppointmentDate.ToDateTime(a.StartTime))
            throw new BadRequestException($"The appointment can only be {action} at least {hours} hours before it starts.");
    }

    private static string When(Appointment a) => $"{a.AppointmentDate:yyyy-MM-dd} at {a.StartTime:HH:mm}";

    private async Task<ClinicSetting> GetSettingsAsync() =>
        await db.ClinicSettings.AsNoTracking().FirstOrDefaultAsync() ?? new ClinicSetting();

    private async Task<Doctor> FindBookableDoctorAsync(int doctorId) =>
        await db.Doctors.Include(d => d.User)
            .FirstOrDefaultAsync(d => d.DoctorId == doctorId && d.IsActive && d.ApprovalStatus == DoctorApprovalStatus.Approved)
        ?? throw new NotFoundException("Doctor not found.");

    private async Task<List<TimeSlotDto>> ComputeSlotsAsync(Doctor doctor, DateOnly date, int? ignoreAppointmentId)
    {
        var settings = await GetSettingsAsync();
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        var slots = new List<TimeSlotDto>();
        if (date < today || date > today.AddDays(settings.MaxBookingDaysInAdvance)) return slots;

        var onVacation = await db.DoctorVacations.AnyAsync(v =>
            v.DoctorId == doctor.DoctorId && v.IsActive && v.StartDate <= date && v.EndDate >= date);
        if (onVacation) return slots;

        var dayOfWeek = date.DayOfWeek;
        var schedules = await db.DoctorSchedules.AsNoTracking()
            .Where(s => s.DoctorId == doctor.DoctorId && s.IsActive && s.DayOfWeek == dayOfWeek)
            .OrderBy(s => s.StartTime).ToListAsync();

        var booked = await db.Appointments.AsNoTracking()
            .Where(a => a.DoctorId == doctor.DoctorId && a.AppointmentDate == date &&
                        ActiveStatuses.Contains(a.Status) && a.AppointmentId != ignoreAppointmentId)
            .Select(a => new { a.StartTime, a.EndTime }).ToListAsync();

        var duration = Math.Max(doctor.AppointmentDuration, 5);
        foreach (var s in schedules)
        {
            for (var start = s.StartTime; ; )
            {
                var end = start.AddMinutes(duration);
                if (end <= start || end > s.EndTime) break; // passed the end of the working hours (or midnight)

                var inPast = date == today && start <= TimeOnly.FromDateTime(now);
                var taken = booked.Any(b => start < b.EndTime && end > b.StartTime);
                if (!inPast && !taken) slots.Add(new TimeSlotDto(start, end));

                start = end;
            }
        }
        return slots;
    }

    private static AppointmentDto Map(Appointment a) => new(
        a.AppointmentId, a.DoctorId, a.Doctor.User.FullName, a.Doctor.Specialization.Name,
        a.PatientId, a.Patient.User.FullName,
        a.AppointmentDate, a.StartTime, a.EndTime, a.ConsultationFee,
        a.Status, a.Type, a.Reason, a.CancellationReason, a.CreatedAt);
}
