
using MediCare.Services.DTOs.ClinicSettings;
using MediCare.Services.DTOs.Common;

namespace MediCare.Services.Interfaces
{
    public interface IClinicSettingService
    {
        Task<ServiceResult<ClinicSettingDto>>
            GetSettingsAsync(string userId);

        Task<ServiceResult<ClinicSettingDto>>
            UpdateSettingsAsync(
                UpdateClinicSettingDto dto,
                string userId);
    }
}
