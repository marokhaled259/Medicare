
using System.Security.Claims;
using MediCare.Services.DTOs.Appointments;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    [Authorize(Roles = "Admin,Doctor,Patient")]
    [Route("appointments")]
    [ResponseCache(NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class AppointmentController : Controller
    {
        private readonly IAppointmentService _appointmentService;

        public AppointmentController(
            IAppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        // 1. Get All Appointments
        [HttpGet]
        public async Task<IActionResult> GetAppointments(
            [FromQuery] AppointmentFilterDto filter)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _appointmentService
                .GetAppointmentsAsync(filter, userId);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        // 2. Get Appointment By ID
        [HttpGet("{appointmentId:int}")]
        public async Task<IActionResult> GetAppointmentById(
            int appointmentId)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            var result = await _appointmentService
                .GetAppointmentByIdAsync(
                    appointmentId, userId);

            if (!result.IsSuccess)
                return NotFound();

            return Ok(result);
        }

        // 3. Get Available Slots
        [HttpGet("available-slots")]
        public async Task<IActionResult> GetAvailableSlots(
            [FromQuery] int doctorId,
            [FromQuery] DateOnly? date)
        {
            if (!ModelState.IsValid ||
                doctorId <= 0 ||
                !date.HasValue)
            {
                return BadRequest("Invalid doctor or date.");
            }

            var result = await _appointmentService
                .GetAvailableSlotsAsync(
                    doctorId, date.Value);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        // 4. Create Appointment
        [HttpPost("create")]
        [Authorize(Roles = "Patient")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAppointment(
            [FromBody] CreateAppointmentDto dto)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            if (dto == null || !ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _appointmentService
                .CreateAppointmentAsync(dto, userId);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        // 5. Cancel Appointment
        [HttpPost("cancel")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelAppointment(
            [FromBody] CancelAppointmentDto dto)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            if (dto == null || !ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _appointmentService
                .CancelAppointmentAsync(dto, userId);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        // 6. Reschedule Appointment
        [HttpPost("reschedule")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RescheduleAppointment(
            [FromBody] RescheduleAppointmentDto dto)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            if (dto == null || !ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _appointmentService
                .RescheduleAppointmentAsync(dto, userId);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        // 7. Update Appointment Status
        [HttpPost("update-status")]
        [Authorize(Roles = "Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAppointmentStatus(
            [FromBody] UpdateAppointmentStatusDto dto)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            if (dto == null || !ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _appointmentService
                .UpdateAppointmentStatusAsync(dto, userId);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

    }
}
