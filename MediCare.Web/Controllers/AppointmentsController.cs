using System.Security.Claims;
using MediCare.Data.Enums;
using MediCare.Services.Interfaces;
using MediCare.Services.DTOs.Appointments;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Patient")]
[Route("my-appointments")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AppointmentsController(IAppointmentService appointments) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == null) return Unauthorized();
        if (page < 1 || page > 100000) return BadRequest();
        var result = await appointments.GetAppointmentsAsync(new AppointmentFilterDto { PageNumber = page, PageSize = 50 }, id);
        if (!result.IsSuccess || result.Data == null) return BadRequest(result.Message);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo")));
        var rows = result.Data.Items.Select(a => new AppointmentRow(a.AppointmentId, a.DoctorName, a.SpecializationName, a.AppointmentDate, a.StartTime, a.EndTime, a.Status, a.Type, a.Reason)).ToList();
        bool Open(AppointmentRow r) => r.Date >= today && r.Status is (AppointmentStatus.Pending or AppointmentStatus.Confirmed or AppointmentStatus.InProgress);
        return View(new MyAppointmentsViewModel
        {
            PageNumber = page, HasNextPage = result.Data.HasNextPage,
            Upcoming = rows.Where(Open).OrderBy(r => r.Date).ThenBy(r => r.Start).ToList(),
            Past = rows.Where(r => !Open(r)).OrderByDescending(r => r.Date).ThenByDescending(r => r.Start).ToList()
        });
    }

    [HttpPost("cancel"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(CancelAppointmentDto dto)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == null) return Unauthorized();
        if (!ModelState.IsValid) { TempData["Error"] = "Enter a valid cancellation reason."; return RedirectToAction(nameof(Index)); }
        var result = await appointments.CancelAppointmentAsync(dto, id);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("reschedule"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(RescheduleAppointmentDto dto)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == null) return Unauthorized();
        if (!ModelState.IsValid) { TempData["Error"] = "Enter a valid date and time."; return RedirectToAction(nameof(Index)); }
        var result = await appointments.RescheduleAppointmentAsync(dto, id);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}