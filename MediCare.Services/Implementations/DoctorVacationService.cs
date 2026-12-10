using MediCare.Data.Entities;
using MediCare.Data.Interfaces;
using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Doctors;
using MediCare.Services.Interfaces;

namespace MediCare.Services.Implementations
{
    public class DoctorVacationService : IDoctorVacationService
    {
        private readonly IUnitOfWork _unitOfWork;

        public DoctorVacationService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<IEnumerable<DoctorVacationDto>>> GetByDoctorIdAsync(int doctorId)
        {
            var vacations = await _unitOfWork.Repository<DoctorVacation>()
                .FindAsync(v => v.DoctorId == doctorId && v.IsActive);

            var dtos = vacations
                .OrderByDescending(v => v.StartDate)
                .Select(MapToDto);

            return ServiceResult<IEnumerable<DoctorVacationDto>>.Success(dtos);
        }

        public async Task<ServiceResult<DoctorVacationDto>> CreateAsync(CreateDoctorVacationDto dto)
        {
            if (dto.EndDate < dto.StartDate)
                return ServiceResult<DoctorVacationDto>.Failure("End date cannot be earlier than start date.");

            if (dto.StartDate < DateOnly.FromDateTime(DateTime.UtcNow))
                return ServiceResult<DoctorVacationDto>.Failure("Vacation start date cannot be in the past.");

            var repo = _unitOfWork.Repository<DoctorVacation>();

            var hasOverlap = await repo.AnyAsync(v =>
                v.DoctorId == dto.DoctorId &&
                v.IsActive &&
                dto.StartDate <= v.EndDate &&
                dto.EndDate >= v.StartDate);

            if (hasOverlap)
                return ServiceResult<DoctorVacationDto>.Failure("This vacation overlaps with an existing vacation.");

            var vacation = new DoctorVacation
            {
                DoctorId = dto.DoctorId,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                Reason = dto.Reason?.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await repo.AddAsync(vacation);
            await _unitOfWork.SaveChangesAsync();

            return ServiceResult<DoctorVacationDto>.Success(MapToDto(vacation), "Vacation added successfully.");
        }

        public async Task<ServiceResult<bool>> DeleteAsync(int vacationId, int doctorId)
        {
            var repo = _unitOfWork.Repository<DoctorVacation>();
            var vacation = await repo.FirstOrDefaultAsync(
                v => v.DoctorVacationId == vacationId && v.DoctorId == doctorId);

            if (vacation == null)
                return ServiceResult<bool>.Failure("Vacation not found.");

            repo.Remove(vacation);
            await _unitOfWork.SaveChangesAsync();

            return ServiceResult<bool>.Success(true, "Vacation deleted successfully.");
        }

        private static DoctorVacationDto MapToDto(DoctorVacation v) => new()
        {
            DoctorVacationId = v.DoctorVacationId,
            DoctorId = v.DoctorId,
            StartDate = v.StartDate,
            EndDate = v.EndDate,
            Reason = v.Reason,
            IsActive = v.IsActive
        };
    }
}