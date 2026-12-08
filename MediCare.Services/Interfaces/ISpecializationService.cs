using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Specializations;

namespace MediCare.Services.Interfaces
{
    public interface ISpecializationService
    {
        Task<ServiceResult<IEnumerable<SpecializationDto>>> GetAllAsync(bool activeOnly = false);
        Task<ServiceResult<SpecializationDto>> GetByIdAsync(int id);
        Task<ServiceResult<SpecializationDto>> CreateAsync(CreateSpecializationDto dto);
        Task<ServiceResult<SpecializationDto>> UpdateAsync(UpdateSpecializationDto dto);
        Task<ServiceResult<bool>> DeleteAsync(int id);
    }
}