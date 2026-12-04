using MediCare.Data.Entities;
using MediCare.Data.Interfaces;
using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Specializations;
using MediCare.Services.Interfaces;

namespace MediCare.Services.Implementations
{
    public class SpecializationService : ISpecializationService
    {
        private readonly IUnitOfWork _unitOfWork;

        public SpecializationService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<IEnumerable<SpecializationDto>>> GetAllAsync(bool activeOnly = false)
        {
            var repo = _unitOfWork.Repository<Specialization>();

            var specializations = activeOnly
                ? await repo.FindAsync(s => s.IsActive)
                : await repo.GetAllAsync();

            var dtos = specializations.Select(MapToDto);
            return ServiceResult<IEnumerable<SpecializationDto>>.Success(dtos);
        }

        public async Task<ServiceResult<SpecializationDto>> GetByIdAsync(int id)
        {
            var specialization = await _unitOfWork.Repository<Specialization>().GetByIdAsync(id);
            if (specialization == null)
                return ServiceResult<SpecializationDto>.Failure("Specialization not found.");

            return ServiceResult<SpecializationDto>.Success(MapToDto(specialization));
        }

        public async Task<ServiceResult<SpecializationDto>> CreateAsync(CreateSpecializationDto dto)
        {
            var repo = _unitOfWork.Repository<Specialization>();

            var exists = await repo.AnyAsync(s => s.Name.ToLower() == dto.Name.Trim().ToLower());
            if (exists)
                return ServiceResult<SpecializationDto>.Failure("A specialization with this name already exists.");

            var specialization = new Specialization
            {
                Name = dto.Name.Trim(),
                Description = dto.Description?.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await repo.AddAsync(specialization);
            await _unitOfWork.SaveChangesAsync();

            return ServiceResult<SpecializationDto>.Success(
                MapToDto(specialization),
                "Specialization created successfully.");
        }

        public async Task<ServiceResult<SpecializationDto>> UpdateAsync(UpdateSpecializationDto dto)
        {
            var repo = _unitOfWork.Repository<Specialization>();

            var specialization = await repo.GetByIdAsync(dto.SpecializationId);
            if (specialization == null)
                return ServiceResult<SpecializationDto>.Failure("Specialization not found.");

            var duplicate = await repo.AnyAsync(s =>
                s.Name.ToLower() == dto.Name.Trim().ToLower() &&
                s.SpecializationId != dto.SpecializationId);

            if (duplicate)
                return ServiceResult<SpecializationDto>.Failure("Another specialization with this name already exists.");

            specialization.Name = dto.Name.Trim();
            specialization.Description = dto.Description?.Trim();
            specialization.IsActive = dto.IsActive;

            repo.Update(specialization);
            await _unitOfWork.SaveChangesAsync();

            return ServiceResult<SpecializationDto>.Success(
                MapToDto(specialization),
                "Specialization updated successfully.");
        }

        public async Task<ServiceResult<bool>> DeleteAsync(int id)
        {
            var repo = _unitOfWork.Repository<Specialization>();

            var specialization = await repo.GetByIdAsync(id);
            if (specialization == null)
                return ServiceResult<bool>.Failure("Specialization not found.");

            repo.Remove(specialization);
            await _unitOfWork.SaveChangesAsync();

            return ServiceResult<bool>.Success(true, "Specialization deleted successfully.");
        }

        private static SpecializationDto MapToDto(Specialization s) => new()
        {
            SpecializationId = s.SpecializationId,
            Name = s.Name,
            Description = s.Description,
            IsActive = s.IsActive,
            CreatedAt = s.CreatedAt
        };
    }
}