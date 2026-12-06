using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Doctors;
using MediCare.Services.DTOs.Users;

namespace MediCare.Services.Interfaces
{
    public interface IUserManagementService
    {
        Task<ServiceResult<IEnumerable<UserSummaryDto>>> GetAllUsersAsync(string? role = null);
        Task<ServiceResult<bool>> ToggleUserActiveStatusAsync(string userId);
        Task<ServiceResult<IEnumerable<DoctorDto>>> GetPendingDoctorsAsync();
        Task<ServiceResult<bool>> ApproveDoctorAsync(int doctorId, string adminUserId);
        Task<ServiceResult<bool>> RejectDoctorAsync(RejectDoctorDto dto, string adminUserId);
        Task<ServiceResult<bool>> VerifyCertificateAsync(int certificateId, string adminUserId);
        Task<ServiceResult<string>> InviteDoctorAsync(InviteDoctorDto dto, string adminUserId);
    }
}