
using System.ComponentModel.DataAnnotations;
using MediCare.Data.Entities;
using MediCare.Data.Interfaces;
using MediCare.Services.DTOs.ClinicSettings;
using MediCare.Services.DTOs.Common;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Services.Implementations
{
    public class ClinicSettingService : MediCare.Services.Interfaces.IClinicSettingService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;

        public ClinicSettingService(
            IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
        }

        // ========================
        // Get Clinic Settings
        // ========================

        public async Task<ServiceResult<ClinicSettingDto>>
            GetSettingsAsync(string userId)
        {
            if (!await IsAuthorizedAdminAsync(userId))
                return ServiceResult<ClinicSettingDto>
                    .Failure("Access denied.");

            var settings = await _unitOfWork
                .Repository<ClinicSetting>()
                .GetByIdAsync(1);

            if (settings == null)
                return ServiceResult<ClinicSettingDto>
                    .Failure("Clinic settings not found.");

            return ServiceResult<ClinicSettingDto>
                .Success(MapToDto(settings));
        }

        // ========================
        // Update Clinic Settings
        // ========================

        public async Task<ServiceResult<ClinicSettingDto>>
            UpdateSettingsAsync(
                UpdateClinicSettingDto dto,
                string userId)
        {
            if (!await IsAuthorizedAdminAsync(userId))
                return ServiceResult<ClinicSettingDto>
                    .Failure("Access denied.");

            var validationResults =
                new List<ValidationResult>();

            var isValid = Validator.TryValidateObject(
                dto,
                new ValidationContext(dto),
                validationResults,
                true);

            if (!isValid)
            {
                return ServiceResult<ClinicSettingDto>
                    .Failure(
                        "Invalid clinic settings.",
                        validationResults.Select(v =>
                            v.ErrorMessage ?? "Invalid value."));
            }

            await using var transaction =
                await _unitOfWork.BeginTransactionAsync();

            var settings = await _unitOfWork
                .Repository<ClinicSetting>()
                .GetByIdAsync(1);

            if (settings == null)
                return ServiceResult<ClinicSettingDto>
                    .Failure("Clinic settings not found.");

            // General Information

            settings.ClinicName = dto.ClinicName.Trim();
            settings.Email = dto.Email?.Trim();
            settings.PhoneNumber = dto.PhoneNumber?.Trim();
            settings.Address = dto.Address?.Trim();
            settings.LogoUrl = dto.LogoUrl?.Trim();
            settings.Currency = dto.Currency.Trim();

            // Booking Policies

            settings.MaxBookingDaysInAdvance =
                dto.MaxBookingDaysInAdvance!.Value;

            settings.CancellationDeadlineHours =
                dto.CancellationDeadlineHours!.Value;

            settings.RescheduleDeadlineHours =
                dto.RescheduleDeadlineHours!.Value;

            settings.ReminderHoursBeforeAppointment =
                dto.ReminderHoursBeforeAppointment!.Value;

            // System Settings

            settings.AllowOnlineAppointments =
                dto.AllowOnlineAppointments!.Value;

            settings.AllowPatientCancellation =
                dto.AllowPatientCancellation!.Value;

            settings.AllowPatientRescheduling =
                dto.AllowPatientRescheduling!.Value;

            settings.MaintenanceMode =
                dto.MaintenanceMode!.Value;

            // Audit Information

            settings.UpdatedAt = DateTime.UtcNow;
            settings.UpdatedBy = userId;

            _unitOfWork.Repository<ClinicSetting>()
                .Update(settings);

            await _unitOfWork.SaveChangesAsync();

            await transaction.CommitAsync();

            return ServiceResult<ClinicSettingDto>.Success(
                MapToDto(settings),
                "Clinic settings updated successfully.");
        }

        // ========================
        // Authorization Helper
        // ========================

        private async Task<bool> IsAuthorizedAdminAsync(
            string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return false;

            var user = await _userManager
                .FindByIdAsync(userId);

            if (user == null || !user.IsActive)
                return false;

            return await _userManager
                .IsInRoleAsync(user, "Admin");
        }

        // ========================
        // Mapping Helper
        // ========================

        private static ClinicSettingDto MapToDto(
            ClinicSetting settings)
        {
            return new ClinicSettingDto
            {
                ClinicSettingId = settings.ClinicSettingId,
                ClinicName = settings.ClinicName,
                Email = settings.Email,
                PhoneNumber = settings.PhoneNumber,
                Address = settings.Address,
                LogoUrl = settings.LogoUrl,
                Currency = settings.Currency,

                MaxBookingDaysInAdvance =
                    settings.MaxBookingDaysInAdvance,

                CancellationDeadlineHours =
                    settings.CancellationDeadlineHours,

                RescheduleDeadlineHours =
                    settings.RescheduleDeadlineHours,

                ReminderHoursBeforeAppointment =
                    settings.ReminderHoursBeforeAppointment,

                AllowOnlineAppointments =
                    settings.AllowOnlineAppointments,

                AllowPatientCancellation =
                    settings.AllowPatientCancellation,

                AllowPatientRescheduling =
                    settings.AllowPatientRescheduling,

                MaintenanceMode = settings.MaintenanceMode,

                CreatedAt = settings.CreatedAt,
                UpdatedAt = settings.UpdatedAt,
                UpdatedBy = settings.UpdatedBy
            };
        }
    }
}
