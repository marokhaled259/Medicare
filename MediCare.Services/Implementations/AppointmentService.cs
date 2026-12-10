using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Interfaces;
using MediCare.Services.DTOs.Appointments;
using MediCare.Services.DTOs.Common;
using MediCare.Services.Factories;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using System.Data;
using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    public class AppointmentService : MediCare.Services.Interfaces.IAppointmentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly global::MediCare.Services.INotificationService _notifications;
        private readonly ILogger<AppointmentService> _logger;

        public AppointmentService(
            IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager,
            global::MediCare.Services.INotificationService notifications,
            ILogger<AppointmentService> logger)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _notifications = notifications;
            _logger = logger;
        }


        public async Task<ServiceResult<AppointmentDto>> CreateAppointmentAsync(
            CreateAppointmentDto dto,
            string userId)
        {
            // 1. Validate Request
            if (dto == null || string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult<AppointmentDto>
                    .Failure("Invalid request.");
            }

            var validationResults = new List<ValidationResult>();

            bool isValid = Validator.TryValidateObject(
                dto,
                new ValidationContext(dto),
                validationResults,
                true);

            if (!isValid)
            {
                return ServiceResult<AppointmentDto>.Failure(
                    "Invalid appointment data.",
                    validationResults.Select(v =>
                        v.ErrorMessage ?? "Invalid value."));
            }

            if (!dto.AppointmentDate.HasValue ||
                !dto.StartTime.HasValue)
            {
                return ServiceResult<AppointmentDto>
                    .Failure("Appointment date and time are required.");
            }

            AppointmentDto appointmentDto;
            string doctorUserId;

            try
            {
                // 2. Begin Transaction
                await using var transaction = await _unitOfWork
                    .BeginTransactionAsync(IsolationLevel.Serializable);

                // 3. Validate User
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null || !user.IsActive)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("User account is not available.");
                }

                if (!await _userManager.IsInRoleAsync(user, "Patient"))
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Only patients can book appointments.");
                }

                // 4. Get Patient
                var patient = await _unitOfWork
                    .Repository<Patient>()
                    .FirstOrDefaultAsync(p => p.UserId == userId);

                if (patient == null)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Patient profile not found.");
                }

                // 5. Get Clinic Settings
                var settings = await _unitOfWork
                    .Repository<ClinicSetting>()
                    .GetByIdAsync(1);

                if (settings == null)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Clinic settings not found.");
                }

                if (settings.MaintenanceMode)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("The system is under maintenance.");
                }

                if (dto.Type == AppointmentType.Online &&
                    !settings.AllowOnlineAppointments)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Online appointments are not allowed.");
                }

                // 6. Check Available Slots
                var slotsResult = await GetAvailableSlotsAsync(
                    dto.DoctorId,
                    dto.AppointmentDate.Value);

                if (!slotsResult.IsSuccess ||
                    slotsResult.Data == null)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure(slotsResult.Message);
                }

                var selectedSlot = slotsResult.Data
                    .FirstOrDefault(s =>
                        s.StartTime == dto.StartTime.Value &&
                        s.IsAvailable);

                if (selectedSlot == null)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("The selected time slot is not available.");
                }

                // 7. Get Doctor
                var doctor = await _unitOfWork
                    .Repository<Doctor>()
                    .GetByIdAsync(dto.DoctorId);

                if (doctor == null)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Doctor not found.");
                }

                // 8. Check Patient Appointment Overlap
                bool patientHasOverlap = await _unitOfWork
                    .Repository<Appointment>()
                    .AnyAsync(a =>
                        a.PatientId == patient.PatientId &&
                        a.AppointmentDate == dto.AppointmentDate.Value &&
                        a.StartTime < selectedSlot.EndTime &&
                        a.EndTime > selectedSlot.StartTime &&
                        (a.Status == AppointmentStatus.Pending ||
                         a.Status == AppointmentStatus.Confirmed ||
                         a.Status == AppointmentStatus.InProgress));

                if (patientHasOverlap)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("You already have an appointment at this time.");
                }

                // 9. Get Doctor Information
                var doctorUser = await _userManager
                    .FindByIdAsync(doctor.UserId);

                var specialization = await _unitOfWork
                    .Repository<Specialization>()
                    .GetByIdAsync(doctor.SpecializationId);

                if (doctorUser == null || specialization == null)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Doctor information is incomplete.");
                }

                // 10. Create Appointment Using Factory
                var appointment = AppointmentFactory.Create(
                    dto,
                    doctor,
                    patient.PatientId);

                // 11. Save Appointment
                await _unitOfWork
                    .Repository<Appointment>()
                    .AddAsync(appointment);

                await _unitOfWork.SaveChangesAsync();

                // 12. Map Entity To DTO
                appointmentDto = new AppointmentDto
                {
                    AppointmentId = appointment.AppointmentId,
                    DoctorId = appointment.DoctorId,
                    DoctorName = doctorUser.FullName,
                    SpecializationName = specialization.Name,
                    PatientId = appointment.PatientId,
                    PatientName = user.FullName,
                    AppointmentDate = appointment.AppointmentDate,
                    StartTime = appointment.StartTime,
                    EndTime = appointment.EndTime,
                    ConsultationFee = appointment.ConsultationFee,
                    Status = appointment.Status,
                    Type = appointment.Type,
                    Reason = appointment.Reason,
                    CreatedAt = appointment.CreatedAt
                };

                // 13. Commit Transaction
                await transaction.CommitAsync();

                doctorUserId = doctor.UserId;
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                      sql.Number is 2601 or 2627 or 1205 or 1222)
            {
                return ServiceResult<AppointmentDto>.Failure(
                    "Booking conflict. Please refresh the available slots and try again.");
            }
            catch (SqlException ex)
                when (ex.Number is 2601 or 2627 or 1205 or 1222)
            {
                return ServiceResult<AppointmentDto>.Failure(
                    "Booking conflict. Please refresh the available slots and try again.");
            }

            catch (InvalidOperationException ex)
                when (ex.GetBaseException() is SqlException sql &&
                      sql.Number is 2601 or 2627 or 1205 or 1222)
            {
                return ServiceResult<AppointmentDto>.Failure(
                    "Booking conflict. Please refresh the available slots and try again.");
            }

            // The transaction has been disposed before notifications are sent.
            var bookedPatient = string.IsNullOrWhiteSpace(appointmentDto.PatientName) ? "A patient" : appointmentDto.PatientName;
            var visitKind = appointmentDto.Type == AppointmentType.Online ? "an online" : "an in-person";
            await NotifyAppointmentAsync(
                doctorUserId, NotificationType.AppointmentBooked,
                "New appointment request",
                $"{bookedPatient} booked {visitKind} appointment on {FormatSlot(appointmentDto.AppointmentDate, appointmentDto.StartTime)}.",
                appointmentDto.AppointmentId);

            return ServiceResult<AppointmentDto>.Success(
                appointmentDto, "Appointment booked successfully.");

        }



        public async Task<ServiceResult<AppointmentDto>> GetAppointmentByIdAsync(
            int appointmentId,
            string userId)
        {
            // 1. Validate Request
            if (appointmentId <= 0 ||
                string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult<AppointmentDto>
                    .Failure("Invalid request.");
            }

            // 2. Validate User
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null || !user.IsActive)
            {
                return ServiceResult<AppointmentDto>
                    .Failure("User account is not available.");
            }

            // 3. Get User Roles
            bool isAdmin = await _userManager
                .IsInRoleAsync(user, "Admin");

            bool isDoctor = await _userManager
                .IsInRoleAsync(user, "Doctor");

            bool isPatient = await _userManager
                .IsInRoleAsync(user, "Patient");

            // 4. Get Appointment
            var appointment = await _unitOfWork
                .Repository<Appointment>()
                .GetByIdAsync(appointmentId);

            if (appointment == null)
            {
                return ServiceResult<AppointmentDto>
                    .Failure("Appointment not found or access denied.");
            }

            // 5. Get Doctor and Patient
            var doctor = await _unitOfWork
                .Repository<Doctor>()
                .GetByIdAsync(appointment.DoctorId);

            var patient = await _unitOfWork
                .Repository<Patient>()
                .GetByIdAsync(appointment.PatientId);

            if (doctor == null || patient == null)
            {
                return ServiceResult<AppointmentDto>
                    .Failure("Appointment not found or access denied.");
            }

            // 6. Check Authorization
            bool isAssignedDoctor =
                isDoctor && doctor.UserId == userId;

            bool isOwnerPatient =
                isPatient && patient.UserId == userId;

            bool canAccess =
                isAdmin || isAssignedDoctor || isOwnerPatient;

            if (!canAccess)
            {
                return ServiceResult<AppointmentDto>
                    .Failure("Appointment not found or access denied.");
            }

            // 7. Get Related Information
            var doctorUser = await _userManager
                .FindByIdAsync(doctor.UserId);

            var patientUser = await _userManager
                .FindByIdAsync(patient.UserId);

            var specialization = await _unitOfWork
                .Repository<Specialization>()
                .GetByIdAsync(doctor.SpecializationId);

            if (doctorUser == null ||
                patientUser == null ||
                specialization == null)
            {
                return ServiceResult<AppointmentDto>
                    .Failure("Appointment information is incomplete.");
            }

            // 8. Protect Sensitive Information
            bool canViewSensitiveDetails =
                isAssignedDoctor || isOwnerPatient;

            // 9. Map Entity To DTO
            var appointmentDto = new AppointmentDto
            {
                AppointmentId = appointment.AppointmentId,
                DoctorId = appointment.DoctorId,
                DoctorName = doctorUser.FullName,
                SpecializationName = specialization.Name,
                PatientId = appointment.PatientId,
                PatientName = patientUser.FullName,
                AppointmentDate = appointment.AppointmentDate,
                StartTime = appointment.StartTime,
                EndTime = appointment.EndTime,
                ConsultationFee = appointment.ConsultationFee,
                Status = appointment.Status,
                Type = appointment.Type,

                Reason = canViewSensitiveDetails
                    ? appointment.Reason
                    : null,

                CancellationReason = canViewSensitiveDetails
                    ? appointment.CancellationReason
                    : null,

                CancelledAt = appointment.CancelledAt,
                CreatedAt = appointment.CreatedAt
            };

            // 10. Return Result
            return ServiceResult<AppointmentDto>.Success(
                appointmentDto,
                "Appointment retrieved successfully.");
        }



        public async Task<ServiceResult<PagedResultDto<AppointmentDto>>> GetAppointmentsAsync(
            AppointmentFilterDto filter,
            string userId)
        {
            // 1. Validate Request
            if (filter == null || string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult<PagedResultDto<AppointmentDto>>
                    .Failure("Invalid request.");
            }

            var validationResults = new List<ValidationResult>();

            if (!Validator.TryValidateObject(
                filter,
                new ValidationContext(filter),
                validationResults,
                true))
            {
                return ServiceResult<PagedResultDto<AppointmentDto>>
                    .Failure(
                        "Invalid filter data.",
                        validationResults.Select(v =>
                            v.ErrorMessage ?? "Invalid value."));
            }

            // 2. Validate Date Range
            if (filter.FromDate.HasValue &&
                filter.ToDate.HasValue &&
                filter.FromDate.Value > filter.ToDate.Value)
            {
                return ServiceResult<PagedResultDto<AppointmentDto>>
                    .Failure("Invalid date range.");
            }

            // 3. Validate Pagination
            long skip = ((long)filter.PageNumber - 1)
                * filter.PageSize;

            if (filter.PageNumber < 1 ||
                filter.PageSize < 1 ||
                filter.PageSize > 100 ||
                skip > int.MaxValue)
            {
                return ServiceResult<PagedResultDto<AppointmentDto>>
                    .Failure("Invalid pagination parameters.");
            }

            // 4. Validate User
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null || !user.IsActive)
            {
                return ServiceResult<PagedResultDto<AppointmentDto>>
                    .Failure("User account is not available.");
            }

            // 5. Check User Roles
            bool isAdmin = await _userManager
                .IsInRoleAsync(user, "Admin");

            bool isDoctor = await _userManager
                .IsInRoleAsync(user, "Doctor");

            bool isPatient = await _userManager
                .IsInRoleAsync(user, "Patient");

            if (!isAdmin && !isDoctor && !isPatient)
            {
                return ServiceResult<PagedResultDto<AppointmentDto>>
                    .Failure("Access denied.");
            }

            // 6. Create Query
            var query = _unitOfWork
                .Repository<Appointment>()
                .Query();

            // 7. Apply Authorization
            if (!isAdmin)
            {
                query = query.Where(a =>
                    (isDoctor && a.Doctor.UserId == userId) ||
                    (isPatient && a.Patient.UserId == userId));
            }

            // 8. Apply Filters
            if (filter.DoctorId.HasValue)
            {
                query = query.Where(a =>
                    a.DoctorId == filter.DoctorId.Value);
            }

            if (filter.PatientId.HasValue)
            {
                query = query.Where(a =>
                    a.PatientId == filter.PatientId.Value);
            }

            if (filter.Status.HasValue)
            {
                query = query.Where(a =>
                    a.Status == filter.Status.Value);
            }

            if (filter.Type.HasValue)
            {
                query = query.Where(a =>
                    a.Type == filter.Type.Value);
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(a =>
                    a.AppointmentDate >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(a =>
                    a.AppointmentDate <= filter.ToDate.Value);
            }

            // 9. Search By Name
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var searchTerm = filter.SearchTerm.Trim();

                query = query.Where(a =>
                    a.Doctor.User.FullName.Contains(searchTerm) ||
                    a.Patient.User.FullName.Contains(searchTerm));
            }

            // 10. Count Appointments
            int totalCount = await query.CountAsync();

            // 11. Sorting, Pagination And Mapping
            var appointments = await query
                .OrderByDescending(a => a.AppointmentDate)
                .ThenByDescending(a => a.StartTime)
                .ThenByDescending(a => a.AppointmentId)
                .Skip((int)skip)
                .Take(filter.PageSize)
                .Select(a => new AppointmentDto
                {
                    AppointmentId = a.AppointmentId,

                    DoctorId = a.DoctorId,
                    DoctorName = a.Doctor.User.FullName,
                    SpecializationName = a.Doctor.Specialization.Name,

                    PatientId = a.PatientId,
                    PatientName = a.Patient.User.FullName,

                    AppointmentDate = a.AppointmentDate,
                    StartTime = a.StartTime,
                    EndTime = a.EndTime,

                    ConsultationFee = a.ConsultationFee,
                    Status = a.Status,
                    Type = a.Type,

                    Reason =
                        (isDoctor && a.Doctor.UserId == userId) ||
                        (isPatient && a.Patient.UserId == userId)
                            ? a.Reason
                            : null,

                    CancellationReason =
                        (isDoctor && a.Doctor.UserId == userId) ||
                        (isPatient && a.Patient.UserId == userId)
                            ? a.CancellationReason
                            : null,

                    CancelledAt = a.CancelledAt,
                    CreatedAt = a.CreatedAt
                })
                .ToListAsync();

            // 12. Create Result
            var result = new PagedResultDto<AppointmentDto>
            {
                Items = appointments,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize,
                TotalCount = totalCount
            };

            return ServiceResult<PagedResultDto<AppointmentDto>>
                .Success(
                    result,
                    "Appointments retrieved successfully.");
        }



        public async Task<ServiceResult<bool>> CancelAppointmentAsync(
            CancelAppointmentDto dto,
            string userId)
        {
            // 1. Validate Request
            if (dto == null ||
                dto.AppointmentId <= 0 ||
                string.IsNullOrWhiteSpace(userId) ||
                string.IsNullOrWhiteSpace(dto.CancellationReason) ||
                dto.CancellationReason.Length > 500)
            {
                return ServiceResult<bool>
                    .Failure("Invalid cancellation request.");
            }

            string[] recipients;
            int notificationAppointmentId;
            DateOnly cancelledDate;
            TimeOnly cancelledTime;
            string cancelledByName;

            try
            {
                // 2. Begin Transaction
                await using var transaction = await _unitOfWork
                    .BeginTransactionAsync(IsolationLevel.Serializable);

                // 3. Validate User
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null || !user.IsActive)
                {
                    return ServiceResult<bool>
                        .Failure("User account is not available.");
                }

                // 4. Get Appointment
                var appointment = await _unitOfWork
                    .Repository<Appointment>()
                    .GetByIdAsync(dto.AppointmentId);

                if (appointment == null)
                {
                    return ServiceResult<bool>
                        .Failure("Appointment not found or access denied.");
                }

                // 5. Get Doctor And Patient
                var doctor = await _unitOfWork
                    .Repository<Doctor>()
                    .GetByIdAsync(appointment.DoctorId);

                var patient = await _unitOfWork
                    .Repository<Patient>()
                    .GetByIdAsync(appointment.PatientId);

                if (doctor == null || patient == null)
                {
                    return ServiceResult<bool>
                        .Failure("Appointment information is incomplete.");
                }

                // 6. Check Authorization
                bool isAdmin = await _userManager
                    .IsInRoleAsync(user, "Admin");

                bool isDoctor =
                    await _userManager.IsInRoleAsync(user, "Doctor") &&
                    doctor.UserId == userId;

                bool isPatient =
                    await _userManager.IsInRoleAsync(user, "Patient") &&
                    patient.UserId == userId;

                if (!isAdmin && !isDoctor && !isPatient)
                {
                    return ServiceResult<bool>
                        .Failure("Appointment not found or access denied.");
                }

                // 7. Validate Appointment Status
                if (appointment.Status != AppointmentStatus.Pending &&
                    appointment.Status != AppointmentStatus.Confirmed)
                {
                    return ServiceResult<bool>
                        .Failure("This appointment cannot be cancelled.");
                }

                // 8. Get Clinic Settings
                var settings = await _unitOfWork
                    .Repository<ClinicSetting>()
                    .GetByIdAsync(1);

                if (settings == null)
                {
                    return ServiceResult<bool>
                        .Failure("Clinic settings not found.");
                }

                // 9. Get Current Clinic Time
                var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
                    OperatingSystem.IsWindows()
                        ? "Egypt Standard Time"
                        : "Africa/Cairo");

                var utcNow = DateTime.UtcNow;

                var now = TimeZoneInfo.ConvertTimeFromUtc(
                    utcNow, timeZone);

                var appointmentDateTime =
                    appointment.AppointmentDate.ToDateTime(
                        appointment.StartTime);

                if (appointmentDateTime <= now)
                {
                    return ServiceResult<bool>
                        .Failure("Past appointments cannot be cancelled.");
                }

                // 10. Apply Patient Cancellation Policy
                if (isPatient && !isAdmin && !isDoctor)
                {
                    if (!settings.AllowPatientCancellation)
                    {
                        return ServiceResult<bool>
                            .Failure("Patient cancellation is disabled.");
                    }

                    var remainingHours =
                        (appointmentDateTime - now).TotalHours;

                    if (remainingHours <
                        settings.CancellationDeadlineHours)
                    {
                        return ServiceResult<bool>.Failure(
                            $"Appointments must be cancelled at least " +
                            $"{settings.CancellationDeadlineHours} " +
                            "hours in advance.");
                    }
                }

                // 11. Cancel Appointment
                appointment.Status = AppointmentStatus.Cancelled;

                appointment.CancellationReason =
                    dto.CancellationReason.Trim();

                appointment.CancelledAt = utcNow;
                appointment.UpdatedAt = utcNow;

                // 12. Save Changes
                await _unitOfWork.SaveChangesAsync();

                // 13. Commit Transaction
                await transaction.CommitAsync();

                recipients = new[] { doctor.UserId, patient.UserId }
                    .Where(id => id != userId).Distinct().ToArray();
                notificationAppointmentId = appointment.AppointmentId;
                cancelledDate = appointment.AppointmentDate;
                cancelledTime = appointment.StartTime;
                cancelledByName = string.IsNullOrWhiteSpace(user.FullName) ? "A user" : user.FullName;
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                      sql.Number is 1205 or 1222)
            {
                return ServiceResult<bool>.Failure(
                    "Appointment conflict. Please try again.");
            }
            catch (SqlException ex)
                when (ex.Number is 1205 or 1222)
            {
                return ServiceResult<bool>.Failure(
                    "Appointment conflict. Please try again.");
            }

            foreach (var recipient in recipients)
            {
                await NotifyAppointmentAsync(
                    recipient, NotificationType.AppointmentCancelled,
                    "Appointment cancelled",
                    $"{cancelledByName} cancelled the appointment on {FormatSlot(cancelledDate, cancelledTime)}.",
                    notificationAppointmentId);
            }

            return ServiceResult<bool>.Success(
                true, "Appointment cancelled successfully.");

        }



        public async Task<ServiceResult<AppointmentDto>> RescheduleAppointmentAsync(
            RescheduleAppointmentDto dto,
            string userId)
        {
            // 1. Validate Request
            if (dto == null ||
                dto.AppointmentId <= 0 ||
                !dto.NewAppointmentDate.HasValue ||
                !dto.NewStartTime.HasValue ||
                string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult<AppointmentDto>
                    .Failure("Invalid reschedule request.");
            }

            AppointmentDto appointmentDto;
            string[] recipients;
            string rescheduledByName;

            try
            {
                // 2. Begin Transaction
                await using var transaction = await _unitOfWork
                    .BeginTransactionAsync(IsolationLevel.Serializable);

                // 3. Validate User
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null || !user.IsActive)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("User account is not available.");
                }

                // 4. Get Appointment
                var appointment = await _unitOfWork
                    .Repository<Appointment>()
                    .GetByIdAsync(dto.AppointmentId);

                if (appointment == null)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Appointment not found or access denied.");
                }

                var doctor = await _unitOfWork
                    .Repository<Doctor>()
                    .GetByIdAsync(appointment.DoctorId);

                var patient = await _unitOfWork
                    .Repository<Patient>()
                    .GetByIdAsync(appointment.PatientId);

                if (doctor == null || patient == null)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Appointment information is incomplete.");
                }

                // 5. Check Authorization
                bool isAdmin = await _userManager
                    .IsInRoleAsync(user, "Admin");

                bool isDoctor =
                    await _userManager.IsInRoleAsync(user, "Doctor") &&
                    doctor.UserId == userId;

                bool isPatient =
                    await _userManager.IsInRoleAsync(user, "Patient") &&
                    patient.UserId == userId;

                if (!isAdmin && !isDoctor && !isPatient)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Appointment not found or access denied.");
                }

                // 6. Validate Appointment Status
                if (appointment.Status != AppointmentStatus.Pending &&
                    appointment.Status != AppointmentStatus.Confirmed)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("This appointment cannot be rescheduled.");
                }

                // 7. Get Clinic Settings
                var settings = await _unitOfWork
                    .Repository<ClinicSetting>()
                    .GetByIdAsync(1);

                if (settings == null)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Clinic settings not found.");
                }

                if (settings.MaintenanceMode)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("The system is under maintenance.");
                }

                if (appointment.Type == AppointmentType.Online &&
                    !settings.AllowOnlineAppointments)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Online appointments are not allowed.");
                }

                // 8. Get Current Clinic Time
                var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
                    OperatingSystem.IsWindows()
                        ? "Egypt Standard Time"
                        : "Africa/Cairo");

                var utcNow = DateTime.UtcNow;

                var now = TimeZoneInfo.ConvertTimeFromUtc(
                    utcNow, timeZone);

                var today = DateOnly.FromDateTime(now);

                var oldDateTime =
                    appointment.AppointmentDate.ToDateTime(
                        appointment.StartTime);

                if (oldDateTime <= now)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Past appointments cannot be rescheduled.");
                }

                // 9. Apply Reschedule Policy
                if (isPatient && !isAdmin && !isDoctor)
                {
                    if (!settings.AllowPatientRescheduling)
                    {
                        return ServiceResult<AppointmentDto>
                            .Failure("Patient rescheduling is disabled.");
                    }

                    if (timeZone.IsInvalidTime(oldDateTime) ||
                        timeZone.IsAmbiguousTime(oldDateTime))
                    {
                        return ServiceResult<AppointmentDto>
                            .Failure("Please contact the clinic.");
                    }

                    var oldUtc = TimeZoneInfo.ConvertTimeToUtc(
                        oldDateTime, timeZone);

                    var remainingHours =
                        (oldUtc - utcNow).TotalHours;

                    if (remainingHours <
                        settings.RescheduleDeadlineHours)
                    {
                        return ServiceResult<AppointmentDto>.Failure(
                            $"Appointments must be rescheduled at least " +
                            $"{settings.RescheduleDeadlineHours} hours in advance.");
                    }
                }

                // 10. Validate New Date And Time
                var newDate = dto.NewAppointmentDate.Value;
                var newStartTime = dto.NewStartTime.Value;

                var newDateTime = newDate.ToDateTime(newStartTime);

                if (newDateTime <= now ||
                    timeZone.IsInvalidTime(newDateTime) ||
                    timeZone.IsAmbiguousTime(newDateTime))
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Invalid new appointment time.");
                }

                if (newDate.DayNumber - today.DayNumber >
                    settings.MaxBookingDaysInAdvance)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Appointment date exceeds the booking limit.");
                }

                if (newDate == appointment.AppointmentDate &&
                    newStartTime == appointment.StartTime)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Please select a different appointment time.");
                }

                // 11. Validate Doctor
                var doctorUser = await _userManager
                    .FindByIdAsync(doctor.UserId);

                var patientUser = await _userManager
                    .FindByIdAsync(patient.UserId);

                if (!doctor.IsActive || !doctor.IsAvailable ||
                    doctor.ApprovalStatus != DoctorApprovalStatus.Approved ||
                    doctorUser == null ||
                    !doctorUser.IsActive ||
                    patientUser == null ||
                    !patientUser.IsActive ||
                    doctor.AppointmentDuration <= 0 ||
                    doctor.AppointmentDuration >= 1440)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Doctor or patient is not available.");
                }

                // 12. Calculate New End Time
                var newEndTime = newStartTime.AddMinutes(
                    doctor.AppointmentDuration,
                    out int wrappedDays);

                if (wrappedDays != 0)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Invalid appointment duration.");
                }

                // 13. Check Doctor Vacation
                bool isOnVacation = await _unitOfWork
                    .Repository<DoctorVacation>()
                    .AnyAsync(v =>
                        v.DoctorId == doctor.DoctorId &&
                        v.IsActive &&
                        newDate >= v.StartDate &&
                        newDate <= v.EndDate);

                if (isOnVacation)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Doctor is on vacation.");
                }

                // 14. Check Working Hours
                var schedules = await _unitOfWork
                    .Repository<DoctorSchedule>()
                    .FindAsync(s =>
                        s.DoctorId == doctor.DoctorId &&
                        s.DayOfWeek == newDate.DayOfWeek &&
                        s.IsActive);

                var durationTicks = TimeSpan
                    .FromMinutes(doctor.AppointmentDuration).Ticks;

                bool isWithinSchedule = schedules.Any(s =>
                    newStartTime >= s.StartTime &&
                    newEndTime <= s.EndTime &&
                    (newStartTime.Ticks - s.StartTime.Ticks)
                        % durationTicks == 0);

                if (!isWithinSchedule)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Selected time is not a valid working slot.");
                }

                // 15. Prevent Double Booking
                bool hasOverlap = await _unitOfWork
                    .Repository<Appointment>()
                    .AnyAsync(a =>
                        a.AppointmentId != appointment.AppointmentId &&
                        (a.DoctorId == appointment.DoctorId ||
                         a.PatientId == appointment.PatientId) &&
                        a.AppointmentDate == newDate &&
                        a.StartTime < newEndTime &&
                        a.EndTime > newStartTime &&
                        (a.Status == AppointmentStatus.Pending ||
                         a.Status == AppointmentStatus.Confirmed ||
                         a.Status == AppointmentStatus.InProgress));

                if (hasOverlap)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("The selected time slot is not available.");
                }

                // 16. Update Appointment
                appointment.AppointmentDate = newDate;
                appointment.StartTime = newStartTime;
                appointment.EndTime = newEndTime;

                appointment.Status = AppointmentStatus.Pending;
                appointment.UpdatedAt = DateTime.UtcNow;

                // 17. Save Changes
                await _unitOfWork.SaveChangesAsync();

                // 18. Get Updated Appointment DTO
                var result = await GetAppointmentByIdAsync(
                    appointment.AppointmentId,
                    userId);

                if (!result.IsSuccess || result.Data == null)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure(result.Message);
                }

                // 19. Commit Transaction
                await transaction.CommitAsync();

                appointmentDto = result.Data;
                recipients = new[] { doctor.UserId, patient.UserId }
                    .Where(id => id != userId).Distinct().ToArray();
                rescheduledByName = string.IsNullOrWhiteSpace(user.FullName) ? "A user" : user.FullName;
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                      sql.Number is 2601 or 2627 or 1205 or 1222)
            {
                return ServiceResult<AppointmentDto>
                    .Failure("Booking conflict. Please try again.");
            }
            catch (SqlException ex)
                when (ex.Number is 2601 or 2627 or 1205 or 1222)
            {
                return ServiceResult<AppointmentDto>
                    .Failure("Booking conflict. Please try again.");
            }

            foreach (var recipient in recipients)
            {
                await NotifyAppointmentAsync(
                    recipient, NotificationType.AppointmentRescheduled,
                    "Appointment rescheduled",
                    $"{rescheduledByName} rescheduled the appointment to {FormatSlot(appointmentDto.AppointmentDate, appointmentDto.StartTime)}.",
                    appointmentDto.AppointmentId);
            }

            return ServiceResult<AppointmentDto>.Success(
                appointmentDto, "Appointment rescheduled successfully.");

        }



        public async Task<ServiceResult<AppointmentDto>> UpdateAppointmentStatusAsync(
            UpdateAppointmentStatusDto dto,
            string userId)
        {
            // 1. Validate Request
            if (dto == null ||
                dto.AppointmentId <= 0 ||
                !dto.Status.HasValue ||
                !Enum.IsDefined(typeof(AppointmentStatus), dto.Status.Value) ||
                string.IsNullOrWhiteSpace(userId) ||
                (dto.Notes != null && dto.Notes.Length > 2000))
            {
                return ServiceResult<AppointmentDto>
                    .Failure("Invalid appointment status request.");
            }

            AppointmentDto appointmentDto;
            NotificationType? notificationType;
            string? patientUserId;

            try
            {
                // 2. Begin Transaction
                await using var transaction = await _unitOfWork
                    .BeginTransactionAsync(IsolationLevel.Serializable);

                // 3. Validate User
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null || !user.IsActive)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("User account is not available.");
                }

                // 4. Check Doctor Role
                if (!await _userManager.IsInRoleAsync(user, "Doctor"))
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Only doctors can update appointment status.");
                }

                // 5. Get Doctor
                var doctor = await _unitOfWork
                    .Repository<Doctor>()
                    .FirstOrDefaultAsync(d => d.UserId == userId);

                if (doctor == null ||
                    !doctor.IsActive ||
                    doctor.ApprovalStatus != DoctorApprovalStatus.Approved)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Doctor account is not available.");
                }

                // 6. Get Appointment
                var appointment = await _unitOfWork
                    .Repository<Appointment>()
                    .GetByIdAsync(dto.AppointmentId);

                if (appointment == null ||
                    appointment.DoctorId != doctor.DoctorId)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Appointment not found or access denied.");
                }

                // 7. Get Current Clinic Time
                var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
                    OperatingSystem.IsWindows()
                        ? "Egypt Standard Time"
                        : "Africa/Cairo");

                var utcNow = DateTime.UtcNow;

                var startDateTime = appointment.AppointmentDate
                    .ToDateTime(appointment.StartTime);

                var endDateTime = appointment.AppointmentDate
                    .ToDateTime(appointment.EndTime);

                if (timeZone.IsInvalidTime(startDateTime) ||
                    timeZone.IsAmbiguousTime(startDateTime) ||
                    timeZone.IsInvalidTime(endDateTime) ||
                    timeZone.IsAmbiguousTime(endDateTime))
                {
                    return ServiceResult<AppointmentDto>
                        .Failure("Invalid appointment time.");
                }

                var startUtc = TimeZoneInfo.ConvertTimeToUtc(
                    startDateTime, timeZone);

                var endUtc = TimeZoneInfo.ConvertTimeToUtc(
                    endDateTime, timeZone);

                // 8. Get Current And New Status
                var currentStatus = appointment.Status;
                var newStatus = dto.Status.Value;

                // 9. Validate Status Transition
                bool isValidTransition = currentStatus switch
                {
                    AppointmentStatus.Pending =>
                        (newStatus == AppointmentStatus.Confirmed ||
                         newStatus == AppointmentStatus.Rejected)
                        && utcNow < startUtc,

                    AppointmentStatus.Confirmed =>
                        (newStatus == AppointmentStatus.InProgress &&
                         utcNow >= startUtc &&
                         utcNow < endUtc)
                        ||
                        (newStatus == AppointmentStatus.NoShow &&
                         utcNow >= endUtc),

                    AppointmentStatus.InProgress =>
                        newStatus == AppointmentStatus.Completed,

                    _ => false
                };

                if (!isValidTransition)
                {
                    return ServiceResult<AppointmentDto>.Failure(
                        $"Cannot change appointment status from " +
                        $"{currentStatus} to {newStatus} at this time.");
                }

                // 10. Update Appointment Status
                appointment.Status = newStatus;

                if (dto.Notes != null)
                {
                    appointment.Notes = dto.Notes.Trim();
                }

                appointment.UpdatedAt = DateTime.UtcNow;

                // 11. Save Changes
                await _unitOfWork.SaveChangesAsync();

                // 12. Get Updated Appointment DTO
                var result = await GetAppointmentByIdAsync(
                    appointment.AppointmentId,
                    userId);

                if (!result.IsSuccess || result.Data == null)
                {
                    return ServiceResult<AppointmentDto>
                        .Failure(result.Message);
                }

                notificationType = newStatus switch
                {
                    AppointmentStatus.Confirmed => NotificationType.AppointmentConfirmed,
                    AppointmentStatus.Rejected => NotificationType.AppointmentRejected,
                    _ => (NotificationType?)null
                };
                patientUserId = null;
                if (notificationType.HasValue)
                {
                    var patient = await _unitOfWork.Repository<Patient>()
                        .GetByIdAsync(appointment.PatientId);
                    if (patient == null)
                    {
                        return ServiceResult<AppointmentDto>.Failure(
                            "Appointment information is incomplete.");
                    }
                    patientUserId = patient.UserId;
                }
                appointmentDto = result.Data;

                // 13. Commit Transaction
                await transaction.CommitAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                      sql.Number is 1205 or 1222)
            {
                return ServiceResult<AppointmentDto>
                    .Failure("Appointment conflict. Please try again.");
            }
            catch (SqlException ex)
                when (ex.Number is 1205 or 1222)
            {
                return ServiceResult<AppointmentDto>
                    .Failure("Appointment conflict. Please try again.");
            }

            if (notificationType.HasValue && patientUserId != null)
            {
                bool confirmed = notificationType.Value == NotificationType.AppointmentConfirmed;
                var docName = string.IsNullOrWhiteSpace(appointmentDto.DoctorName) ? "Your doctor" : appointmentDto.DoctorName;
                var slot = FormatSlot(appointmentDto.AppointmentDate, appointmentDto.StartTime);
                await NotifyAppointmentAsync(
                    patientUserId, notificationType.Value,
                    confirmed ? "Appointment confirmed" : "Appointment rejected",
                    confirmed
                        ? $"{docName} confirmed your appointment on {slot}."
                        : $"{docName} declined your appointment request for {slot}.",
                    appointmentDto.AppointmentId);
            }

            return ServiceResult<AppointmentDto>.Success(
                appointmentDto, "Appointment status updated successfully.");

        }



        private static string FormatSlot(DateOnly date, TimeOnly start) =>
            $"{date.ToString("ddd, dd MMM", System.Globalization.CultureInfo.InvariantCulture)} at {start.ToString("hh:mm tt", System.Globalization.CultureInfo.InvariantCulture)}";

        // Notification delivery is best-effort: a committed appointment remains successful
        // even if a notification provider fails. Durable outbox delivery can be added later.
        private async Task NotifyAppointmentAsync(
            string recipientUserId,
            NotificationType type,
            string title,
            string message,
            int appointmentId)
        {
            try
            {
                await _notifications.SendAsync(
                    recipientUserId, type, title, message, appointmentId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    "Appointment notification failed for appointment {AppointmentId}; error type: {ErrorType}.",
                    appointmentId, ex.GetType().Name);
            }
        }

        public async Task<ServiceResult<List<AvailableSlotDto>>> GetAvailableSlotsAsync(
            int doctorId,
            DateOnly date)
        {
            // 1. Validate Doctor ID
            if (doctorId <= 0)
            {
                return ServiceResult<List<AvailableSlotDto>>
                    .Failure("Invalid doctor ID.");
            }

            // 2. Get Clinic Settings
            var settings = await _unitOfWork
                .Repository<ClinicSetting>()
                .GetByIdAsync(1);

            if (settings == null)
            {
                return ServiceResult<List<AvailableSlotDto>>
                    .Failure("Clinic settings not found.");
            }

            if (settings.MaintenanceMode)
            {
                return ServiceResult<List<AvailableSlotDto>>
                    .Failure("The system is under maintenance.");
            }

            // 3. Get Current Clinic Time
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
                OperatingSystem.IsWindows()
                    ? "Egypt Standard Time"
                    : "Africa/Cairo");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var today = DateOnly.FromDateTime(now);
            var currentTime = TimeOnly.FromDateTime(now);

            // 4. Validate Appointment Date
            if (date < today)
            {
                return ServiceResult<List<AvailableSlotDto>>
                    .Failure("Cannot book appointments in the past.");
            }

            if (date.DayNumber - today.DayNumber >
                settings.MaxBookingDaysInAdvance)
            {
                return ServiceResult<List<AvailableSlotDto>>
                    .Failure("Appointment date exceeds the booking limit.");
            }

            // 5. Get Doctor
            var doctor = await _unitOfWork
                .Repository<Doctor>()
                .GetByIdAsync(doctorId);

            if (doctor == null ||
                !doctor.IsActive || !doctor.IsAvailable ||
                doctor.ApprovalStatus != DoctorApprovalStatus.Approved)
            {
                return ServiceResult<List<AvailableSlotDto>>
                    .Failure("Doctor is not available.");
            }

            var doctorUser = await _userManager
                .FindByIdAsync(doctor.UserId);

            if (doctorUser == null || !doctorUser.IsActive)
            {
                return ServiceResult<List<AvailableSlotDto>>
                    .Failure("Doctor is not available.");
            }

            if (doctor.AppointmentDuration <= 0 ||
                doctor.AppointmentDuration >= 1440)
            {
                return ServiceResult<List<AvailableSlotDto>>
                    .Failure("Invalid appointment duration.");
            }

            // 6. Check Doctor Vacation
            var isOnVacation = await _unitOfWork
                .Repository<DoctorVacation>()
                .AnyAsync(v =>
                    v.DoctorId == doctorId &&
                    v.IsActive &&
                    date >= v.StartDate &&
                    date <= v.EndDate);

            if (isOnVacation)
            {
                return ServiceResult<List<AvailableSlotDto>>
                    .Success(new List<AvailableSlotDto>(),
                        "Doctor is on vacation.");
            }

            // 7. Get Doctor Working Hours
            var schedules = await _unitOfWork
                .Repository<DoctorSchedule>()
                .FindAsync(s =>
                    s.DoctorId == doctorId &&
                    s.DayOfWeek == date.DayOfWeek &&
                    s.IsActive);

            // 8. Get Existing Appointments
            var appointments = await _unitOfWork
                .Repository<Appointment>()
                .FindAsync(a =>
                    a.DoctorId == doctorId &&
                    a.AppointmentDate == date &&
                    (a.Status == AppointmentStatus.Pending ||
                     a.Status == AppointmentStatus.Confirmed ||
                     a.Status == AppointmentStatus.InProgress));

            var bookedAppointments = appointments.ToList();

            var slots = new List<AvailableSlotDto>();

            // 9. Generate Time Slots
            foreach (var schedule in schedules.OrderBy(s => s.StartTime))
            {
                var startTime = schedule.StartTime;

                while (startTime < schedule.EndTime)
                {
                    var endTime = startTime.AddMinutes(
                        doctor.AppointmentDuration,
                        out int wrappedDays);

                    if (wrappedDays != 0 ||
                        endTime > schedule.EndTime)
                    {
                        break;
                    }

                    // 10. Check Appointment Overlap
                    bool isBooked = bookedAppointments.Any(a =>
                        startTime < a.EndTime &&
                        endTime > a.StartTime);

                    // 11. Check Past Time Slots
                    bool isPast = date == today &&
                                  startTime <= currentTime;

                    // 12. Add Slot
                    slots.Add(new AvailableSlotDto
                    {
                        DoctorId = doctorId,
                        AppointmentDate = date,
                        StartTime = startTime,
                        EndTime = endTime,
                        IsAvailable = !isBooked && !isPast
                    });

                    startTime = endTime;
                }
            }

            // 13. Return Results
            return ServiceResult<List<AvailableSlotDto>>
                .Success(slots
                    .DistinctBy(s => s.StartTime)
                    .OrderBy(s => s.StartTime)
                    .ToList());
        }
    }
}
