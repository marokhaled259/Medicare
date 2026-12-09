using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.DTOs;
using MediCare.Services.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

public interface IDoctorService
{
    Task<List<SpecializationDto>> GetSpecializationsAsync();
    Task<List<DoctorDto>> SearchAsync(int? specializationId, string? city);
    Task<DoctorDto> GetByIdAsync(int doctorId);
    Task<DoctorDto> GetMyProfileAsync(UserContext user);
    Task<DoctorDto> UpdateMyProfileAsync(UpdateDoctorProfileDto dto, UserContext user);

    // Admin approval
    Task<List<DoctorDto>> GetPendingAsync();
    Task<DoctorDto> ApproveAsync(int doctorId, UserContext admin);
    Task<DoctorDto> RejectAsync(int doctorId, string reason, UserContext admin);

    // Schedules & vacations
    Task<List<ScheduleDto>> GetMySchedulesAsync(UserContext user);
    Task<ScheduleDto> AddScheduleAsync(ScheduleInputDto dto, UserContext user);
    Task DeleteScheduleAsync(int scheduleId, UserContext user);
    Task<List<VacationDto>> GetMyVacationsAsync(UserContext user);
    Task<VacationDto> AddVacationAsync(VacationInputDto dto, UserContext user);
    Task DeleteVacationAsync(int vacationId, UserContext user);

    // Certificates
    Task<CertificateDto> UploadCertificateAsync(UploadCertificateDto dto, UserContext user);
    Task<List<CertificateDto>> GetCertificatesAsync(int doctorId, UserContext user);
    Task<CertificateDto> VerifyCertificateAsync(int certificateId, UserContext admin);
    Task<(Stream Content, string ContentType, string FileName)> DownloadCertificateAsync(int certificateId, UserContext user);
}

public class DoctorService(MediCareDbContext db, IFileService files, INotificationService notifications) : IDoctorService
{
    // ---------- Browse ----------

    public async Task<List<SpecializationDto>> GetSpecializationsAsync() =>
        await db.Specializations.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.Name)
            .Select(s => new SpecializationDto(s.SpecializationId, s.Name, s.Description)).ToListAsync();

    public async Task<List<DoctorDto>> SearchAsync(int? specializationId, string? city)
    {
        var query = DoctorQuery().AsNoTracking().Where(d => d.IsActive && d.ApprovalStatus == DoctorApprovalStatus.Approved);
        if (specializationId != null) query = query.Where(d => d.SpecializationId == specializationId);
        if (!string.IsNullOrWhiteSpace(city)) query = query.Where(d => d.City == city);
        return (await query.OrderBy(d => d.User.FullName).ToListAsync()).Select(Map).ToList();
    }

    public async Task<DoctorDto> GetByIdAsync(int doctorId)
    {
        var d = await DoctorQuery().AsNoTracking().FirstOrDefaultAsync(x => x.DoctorId == doctorId && x.IsActive)
            ?? throw new NotFoundException("Doctor not found.");
        return Map(d);
    }

    public async Task<DoctorDto> GetMyProfileAsync(UserContext user) => Map(await GetMyDoctorAsync(user));

    public async Task<DoctorDto> UpdateMyProfileAsync(UpdateDoctorProfileDto dto, UserContext user)
    {
        var d = await GetMyDoctorAsync(user);
        d.Bio = dto.Bio;
        d.ConsultationFee = dto.ConsultationFee;
        d.YearsOfExperience = dto.YearsOfExperience;
        d.ClinicAddress = dto.ClinicAddress;
        d.City = dto.City;
        d.AppointmentDuration = dto.AppointmentDuration;
        d.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Map(d);
    }

    // ---------- Admin approval ----------

    public async Task<List<DoctorDto>> GetPendingAsync() =>
        (await DoctorQuery().AsNoTracking().Where(d => d.ApprovalStatus == DoctorApprovalStatus.Pending)
            .OrderBy(d => d.CreatedAt).ToListAsync()).Select(Map).ToList();

    public async Task<DoctorDto> ApproveAsync(int doctorId, UserContext admin)
    {
        var d = await FindAsync(doctorId);
        d.ApprovalStatus = DoctorApprovalStatus.Approved;
        d.IsActive = true;
        d.ApprovedBy = admin.UserId;
        d.ApprovedAt = DateTime.UtcNow;
        d.RejectionReason = null;
        d.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await notifications.SendAsync(d.UserId, NotificationType.DoctorApproved, "Account approved",
            "Your doctor account was approved. You can now log in and receive appointments.");
        return Map(d);
    }

    public async Task<DoctorDto> RejectAsync(int doctorId, string reason, UserContext admin)
    {
        var d = await FindAsync(doctorId);
        d.ApprovalStatus = DoctorApprovalStatus.Rejected;
        d.IsActive = false;
        d.RejectionReason = reason;
        d.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await notifications.SendAsync(d.UserId, NotificationType.DoctorRejected, "Registration rejected",
            $"Your doctor registration was rejected. Reason: {reason}");
        return Map(d);
    }

    // ---------- Schedules ----------

    public async Task<List<ScheduleDto>> GetMySchedulesAsync(UserContext user)
    {
        var d = await GetMyDoctorAsync(user);
        return await db.DoctorSchedules.AsNoTracking().Where(s => s.DoctorId == d.DoctorId)
            .OrderBy(s => s.DayOfWeek).ThenBy(s => s.StartTime)
            .Select(s => new ScheduleDto(s.DoctorScheduleId, s.DayOfWeek, s.StartTime, s.EndTime, s.IsActive))
            .ToListAsync();
    }

    public async Task<ScheduleDto> AddScheduleAsync(ScheduleInputDto dto, UserContext user)
    {
        var d = await GetMyDoctorAsync(user);
        if (dto.StartTime >= dto.EndTime) throw new BadRequestException("Start time must be before end time.");

        var overlaps = await db.DoctorSchedules.AnyAsync(s =>
            s.DoctorId == d.DoctorId && s.IsActive && s.DayOfWeek == dto.DayOfWeek &&
            dto.StartTime < s.EndTime && dto.EndTime > s.StartTime);
        if (overlaps) throw new BadRequestException("This overlaps with an existing schedule on the same day.");

        var s = new DoctorSchedule
        {
            DoctorId = d.DoctorId, DayOfWeek = dto.DayOfWeek,
            StartTime = dto.StartTime, EndTime = dto.EndTime, CreatedAt = DateTime.UtcNow
        };
        db.DoctorSchedules.Add(s);
        await db.SaveChangesAsync();
        return new ScheduleDto(s.DoctorScheduleId, s.DayOfWeek, s.StartTime, s.EndTime, s.IsActive);
    }

    public async Task DeleteScheduleAsync(int scheduleId, UserContext user)
    {
        var d = await GetMyDoctorAsync(user);
        var s = await db.DoctorSchedules.FirstOrDefaultAsync(x => x.DoctorScheduleId == scheduleId && x.DoctorId == d.DoctorId)
            ?? throw new NotFoundException("Schedule not found.");
        db.DoctorSchedules.Remove(s);
        await db.SaveChangesAsync();
    }

    // ---------- Vacations ----------

    public async Task<List<VacationDto>> GetMyVacationsAsync(UserContext user)
    {
        var d = await GetMyDoctorAsync(user);
        return await db.DoctorVacations.AsNoTracking().Where(v => v.DoctorId == d.DoctorId && v.IsActive)
            .OrderBy(v => v.StartDate)
            .Select(v => new VacationDto(v.DoctorVacationId, v.StartDate, v.EndDate, v.Reason)).ToListAsync();
    }

    public async Task<VacationDto> AddVacationAsync(VacationInputDto dto, UserContext user)
    {
        var d = await GetMyDoctorAsync(user);
        if (dto.EndDate < dto.StartDate) throw new BadRequestException("End date cannot be before start date.");
        if (dto.EndDate < DateOnly.FromDateTime(DateTime.Now)) throw new BadRequestException("Vacation cannot be in the past.");

        var v = new DoctorVacation
        {
            DoctorId = d.DoctorId, StartDate = dto.StartDate, EndDate = dto.EndDate,
            Reason = dto.Reason, CreatedAt = DateTime.UtcNow
        };
        db.DoctorVacations.Add(v);
        await db.SaveChangesAsync();
        return new VacationDto(v.DoctorVacationId, v.StartDate, v.EndDate, v.Reason);
    }

    public async Task DeleteVacationAsync(int vacationId, UserContext user)
    {
        var d = await GetMyDoctorAsync(user);
        var v = await db.DoctorVacations.FirstOrDefaultAsync(x => x.DoctorVacationId == vacationId && x.DoctorId == d.DoctorId)
            ?? throw new NotFoundException("Vacation not found.");
        db.DoctorVacations.Remove(v);
        await db.SaveChangesAsync();
    }

    // ---------- Certificates ----------

    public async Task<CertificateDto> UploadCertificateAsync(UploadCertificateDto dto, UserContext user)
    {
        var d = await GetMyDoctorAsync(user);
        var stored = await files.SaveAsync(dto.File, $"certificates/{d.DoctorId}");

        var c = new DoctorCertificate
        {
            DoctorId = d.DoctorId, CertificateName = dto.CertificateName,
            IssuingOrganization = dto.IssuingOrganization, FilePath = stored.RelativePath,
            IssueDate = dto.IssueDate, ExpiryDate = dto.ExpiryDate, UploadedAt = DateTime.UtcNow
        };
        db.DoctorCertificates.Add(c);
        await db.SaveChangesAsync();
        return MapCertificate(c);
    }

    public async Task<List<CertificateDto>> GetCertificatesAsync(int doctorId, UserContext user)
    {
        await EnsureOwnerOrAdminAsync(doctorId, user);
        return (await db.DoctorCertificates.AsNoTracking().Where(c => c.DoctorId == doctorId)
            .OrderByDescending(c => c.UploadedAt).ToListAsync()).Select(MapCertificate).ToList();
    }

    public async Task<CertificateDto> VerifyCertificateAsync(int certificateId, UserContext admin)
    {
        var c = await db.DoctorCertificates.FirstOrDefaultAsync(x => x.CertificateId == certificateId)
            ?? throw new NotFoundException("Certificate not found.");
        c.IsVerified = true;
        c.VerifiedBy = admin.UserId;
        c.VerifiedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return MapCertificate(c);
    }

    public async Task<(Stream Content, string ContentType, string FileName)> DownloadCertificateAsync(int certificateId, UserContext user)
    {
        var c = await db.DoctorCertificates.AsNoTracking().FirstOrDefaultAsync(x => x.CertificateId == certificateId)
            ?? throw new NotFoundException("Certificate not found.");
        await EnsureOwnerOrAdminAsync(c.DoctorId, user);

        var ext = Path.GetExtension(c.FilePath).ToLowerInvariant();
        var contentType = ext switch { ".pdf" => "application/pdf", ".png" => "image/png", _ => "image/jpeg" };
        return (files.OpenRead(c.FilePath), contentType, $"{c.CertificateName}{ext}");
    }

    // ---------- Helpers ----------

    private IQueryable<Doctor> DoctorQuery() => db.Doctors.Include(d => d.User).Include(d => d.Specialization);

    private async Task<Doctor> FindAsync(int doctorId) =>
        await DoctorQuery().FirstOrDefaultAsync(d => d.DoctorId == doctorId)
        ?? throw new NotFoundException("Doctor not found.");

    private async Task<Doctor> GetMyDoctorAsync(UserContext user)
    {
        if (!user.IsDoctor) throw new ForbiddenException("Only doctors can do this.");
        return await DoctorQuery().FirstOrDefaultAsync(d => d.UserId == user.UserId)
            ?? throw new NotFoundException("Doctor profile not found.");
    }

    private async Task EnsureOwnerOrAdminAsync(int doctorId, UserContext user)
    {
        if (user.IsAdmin) return;
        var owns = user.IsDoctor && await db.Doctors.AnyAsync(d => d.DoctorId == doctorId && d.UserId == user.UserId);
        if (!owns) throw new ForbiddenException();
    }

    private static DoctorDto Map(Doctor d) => new(
        d.DoctorId, d.User.FullName, d.Specialization.Name, d.Bio, d.ConsultationFee,
        d.YearsOfExperience, d.ClinicAddress, d.City, d.AppointmentDuration,
        d.ApprovalStatus.ToString(), d.IsActive, d.RejectionReason);

    private static CertificateDto MapCertificate(DoctorCertificate c) => new(
        c.CertificateId, c.CertificateName, c.IssuingOrganization,
        c.IssueDate, c.ExpiryDate, c.IsVerified, c.VerifiedAt);
}
