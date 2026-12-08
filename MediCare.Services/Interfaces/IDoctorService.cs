using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Doctors;

namespace MediCare.Services.Interfaces
{
    public interface IDoctorService
    {
        Task<ServiceResult<DoctorDto>> GetByIdAsync(int doctorId);
        Task<ServiceResult<DoctorDto>> GetByUserIdAsync(string userId);
        Task<ServiceResult<PagedResultDto<DoctorDto>>> SearchAsync(DoctorSearchFilterDto filter);
        Task<ServiceResult<DoctorDto>> UpdateProfileAsync(UpdateDoctorProfileDto dto, string webRootPath);
        Task<ServiceResult<DoctorCertificateDto>> UploadCertificateAsync(UploadCertificateDto dto, string webRootPath);
        Task<ServiceResult<bool>> DeleteCertificateAsync(int certificateId, int doctorId);
    }
}