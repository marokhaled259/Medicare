using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Patients;

namespace MediCare.Services.Interfaces
{
    public interface IPatientService
    {
        Task<ServiceResult<PatientDto>> GetByIdAsync(int patientId);
        Task<ServiceResult<PatientDto>> GetByUserIdAsync(string userId);
        Task<ServiceResult<PatientDto>> UpdateProfileAsync(UpdatePatientProfileDto dto, string webRootPath);
    }
}