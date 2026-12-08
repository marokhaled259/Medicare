using MediCare.Services.DTOs.Auth;
using MediCare.Services.DTOs.Common;

namespace MediCare.Services.Interfaces
{
    public interface IAuthService
    {
        Task<ServiceResult<string>> RegisterPatientAsync(RegisterPatientDto dto);
        Task<ServiceResult<string>> RegisterDoctorAsync(RegisterDoctorDto dto);
        Task<ServiceResult<string>> LoginAsync(LoginDto dto);
        Task LogoutAsync();
        Task<ServiceResult<bool>> ConfirmEmailAsync(string userId, string token);
        Task<ServiceResult<string>> GeneratePasswordResetTokenAsync(ForgotPasswordDto dto);
        Task<ServiceResult<bool>> ResetPasswordAsync(ResetPasswordDto dto);
    }
}