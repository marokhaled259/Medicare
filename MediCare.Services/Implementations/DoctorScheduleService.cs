using MediCare.Data.Entities;
using MediCare.Data.Interfaces;
using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Doctors;
using MediCare.Services.Interfaces;

namespace MediCare.Services.Implementations
{
    public class DoctorScheduleService : IDoctorScheduleService
    {
        private readonly IUnitOfWork _unitOfWork;

        public DoctorScheduleService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<IEnumerable<DoctorScheduleDto>>> GetByDoctorIdAsync(int doctorId)
        {
            var schedules = await _unitOfWork.Repository<DoctorSchedule>()
                .FindAsync(s => s.DoctorId == doctorId);

            var dtos = schedules
                .OrderBy(s => s.DayOfWeek)
                .ThenBy(s => s.StartTime)
                .Select(MapToDto);

            return ServiceResult<IEnumerable<DoctorScheduleDto>>.Success(dtos);
        }

        public async Task<ServiceResult<DoctorScheduleDto>> CreateAsync(CreateDoctorScheduleDto dto)
        {
            if (dto.StartTime >= dto.EndTime)
                return ServiceResult<DoctorScheduleDto>.Failure("Start time must be earlier than end time.");

            var repo = _unitOfWork.Repository<DoctorSchedule>();

            var hasOverlap = await repo.AnyAsync(s =>
                s.DoctorId == dto.DoctorId &&
                s.DayOfWeek == dto.DayOfWeek &&
                s.IsActive &&
                dto.StartTime < s.EndTime &&
                dto.EndTime > s.StartTime);

            if (hasOverlap)
                return ServiceResult<DoctorScheduleDto>.Failure("This schedule overlaps with an existing working shift on the same day.");

            var schedule = new DoctorSchedule
            {
                DoctorId = dto.DoctorId,
                DayOfWeek = dto.DayOfWeek,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await repo.AddAsync(schedule);
            await _unitOfWork.SaveChangesAsync();

            return ServiceResult<DoctorScheduleDto>.Success(MapToDto(schedule), "Schedule added successfully.");
        }

        public async Task<ServiceResult<DoctorScheduleDto>> UpdateAsync(UpdateDoctorScheduleDto dto)
        {
            if (dto.StartTime >= dto.EndTime)
                return ServiceResult<DoctorScheduleDto>.Failure("Start time must be earlier than end time.");

            var repo = _unitOfWork.Repository<DoctorSchedule>();
            var schedule = await repo.FirstOrDefaultAsync(
                s => s.DoctorScheduleId == dto.DoctorScheduleId && s.DoctorId == dto.DoctorId);

            if (schedule == null)
                return ServiceResult<DoctorScheduleDto>.Failure("Schedule not found.");

            var hasOverlap = await repo.AnyAsync(s =>
                s.DoctorId == dto.DoctorId &&
                s.DoctorScheduleId != dto.DoctorScheduleId &&
                s.DayOfWeek == dto.DayOfWeek &&
                s.IsActive &&
                dto.StartTime < s.EndTime &&
                dto.EndTime > s.StartTime);

            if (hasOverlap)
                return ServiceResult<DoctorScheduleDto>.Failure("This schedule overlaps with an existing working shift.");

            schedule.DayOfWeek = dto.DayOfWeek;
            schedule.StartTime = dto.StartTime;
            schedule.EndTime = dto.EndTime;
            schedule.IsActive = dto.IsActive;
            schedule.UpdatedAt = DateTime.UtcNow;

            repo.Update(schedule);
            await _unitOfWork.SaveChangesAsync();

            return ServiceResult<DoctorScheduleDto>.Success(MapToDto(schedule), "Schedule updated successfully.");
        }

        public async Task<ServiceResult<bool>> DeleteAsync(int scheduleId, int doctorId)
        {
            var repo = _unitOfWork.Repository<DoctorSchedule>();
            var schedule = await repo.FirstOrDefaultAsync(
                s => s.DoctorScheduleId == scheduleId && s.DoctorId == doctorId);

            if (schedule == null)
                return ServiceResult<bool>.Failure("Schedule not found.");

            repo.Remove(schedule);
            await _unitOfWork.SaveChangesAsync();

            return ServiceResult<bool>.Success(true, "Schedule deleted successfully.");
        }

        private static DoctorScheduleDto MapToDto(DoctorSchedule s) => new()
        {
            DoctorScheduleId = s.DoctorScheduleId,
            DoctorId = s.DoctorId,
            DayOfWeek = s.DayOfWeek,
            StartTime = s.StartTime,
            EndTime = s.EndTime,
            IsActive = s.IsActive
        };
    }
}