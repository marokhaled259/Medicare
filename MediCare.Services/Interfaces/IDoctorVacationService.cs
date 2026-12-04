using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Doctors;

namespace MediCare.Services.Interfaces
{
    public interface IDoctorVacationService
    {
        Task<ServiceResult<IEnumerable<DoctorVacationDto>>> GetByDoctorIdAsync(int doctorId);
        Task<ServiceResult<DoctorVacationDto>> CreateAsync(CreateDoctorVacationDto dto);
        Task<ServiceResult<bool>> DeleteAsync(int vacationId, int doctorId);
    }
}