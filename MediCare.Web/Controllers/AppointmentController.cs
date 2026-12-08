using MediCare.Data.Enums;
using MediCare.Services;
using MediCare.Services.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/appointments")]
public class AppointmentController(IAppointmentService service) : ControllerBase
{
    [HttpGet("slots")]
    public async Task<IActionResult> Slots([FromQuery] int doctorId, [FromQuery] DateOnly date) =>
        Ok(await service.GetAvailableSlotsAsync(doctorId, date));

    [HttpPost]
    [Authorize(Roles = Roles.Patient)]
    public async Task<IActionResult> Book(BookAppointmentDto dto)
    {
        var appointment = await service.BookAsync(dto, User.ToContext());
        return CreatedAtAction(nameof(GetById), new { id = appointment.AppointmentId }, appointment);
    }

    [HttpGet]
    public async Task<IActionResult> Mine([FromQuery] AppointmentStatus? status) =>
        Ok(await service.GetMineAsync(status, User.ToContext()));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id) => Ok(await service.GetByIdAsync(id, User.ToContext()));

    [HttpPut("{id:int}/confirm")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> Confirm(int id) => Ok(await service.ConfirmAsync(id, User.ToContext()));

    [HttpPut("{id:int}/reject")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> Reject(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ReasonDto? dto) =>
        Ok(await service.RejectAsync(id, dto?.Reason, User.ToContext()));

    [HttpPut("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ReasonDto? dto) =>
        Ok(await service.CancelAsync(id, dto?.Reason, User.ToContext()));

    [HttpPut("{id:int}/reschedule")]
    public async Task<IActionResult> Reschedule(int id, RescheduleAppointmentDto dto) =>
        Ok(await service.RescheduleAsync(id, dto, User.ToContext()));

    [HttpPut("{id:int}/start")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> Start(int id) => Ok(await service.StartAsync(id, User.ToContext()));

    [HttpPut("{id:int}/complete")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> Complete(int id) => Ok(await service.CompleteAsync(id, User.ToContext()));

    [HttpPut("{id:int}/no-show")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> NoShow(int id) => Ok(await service.MarkNoShowAsync(id, User.ToContext()));
}
