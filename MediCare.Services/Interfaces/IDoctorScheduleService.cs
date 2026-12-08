using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Doctors;

namespace MediCare.Services.Interfaces
{
    public interface IDoctorScheduleService
    {
        Task<ServiceResult<IEnumerable<DoctorScheduleDto>>> GetByDoctorIdAsync(int doctorId);
        Task<ServiceResult<DoctorScheduleDto>> CreateAsync(CreateDoctorScheduleDto dto);
        Task<ServiceResult<DoctorScheduleDto>> UpdateAsync(UpdateDoctorScheduleDto dto);
        Task<ServiceResult<bool>> DeleteAsync(int scheduleId, int doctorId);
    }
}