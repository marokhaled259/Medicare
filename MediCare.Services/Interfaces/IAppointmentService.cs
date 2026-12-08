
using MediCare.Services.DTOs.Appointments;
using MediCare.Services.DTOs.Common;

namespace MediCare.Services.Interfaces
{
    public interface IAppointmentService
    {
        // Create Appointment
        Task<ServiceResult<AppointmentDto>> CreateAppointmentAsync(
            CreateAppointmentDto dto,
            string userId);

        // Get Appointment By ID
        Task<ServiceResult<AppointmentDto>> GetAppointmentByIdAsync(
            int appointmentId,
            string userId);

        // Get Appointments With Filtering
        Task<ServiceResult<PagedResultDto<AppointmentDto>>> GetAppointmentsAsync(
            AppointmentFilterDto filter,
            string userId);

        // Cancel Appointment
        Task<ServiceResult<bool>> CancelAppointmentAsync(
            CancelAppointmentDto dto,
            string userId);

        // Reschedule Appointment
        Task<ServiceResult<AppointmentDto>> RescheduleAppointmentAsync(
            RescheduleAppointmentDto dto,
            string userId);

        // Update Appointment Status
        Task<ServiceResult<AppointmentDto>> UpdateAppointmentStatusAsync(
            UpdateAppointmentStatusDto dto,
            string userId);

        // Get Available Time Slots
        Task<ServiceResult<List<AvailableSlotDto>>> GetAvailableSlotsAsync(
            int doctorId,
            DateOnly date);
    }
}
