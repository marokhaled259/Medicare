using System.Globalization;
using System.Security.Claims;
using MediCare.Data.Enums;
using MediCare.Services.Interfaces;
using MediCare.Services.DTOs.Appointments;
using MediCare.Services.DTOs.Doctors;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Patient")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class BookingController(IAppointmentService appointments, IDoctorService doctors) : Controller
{
    public async Task<IActionResult> Index(int? doctorId)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone).Date;
        var result = await doctors.SearchAsync(new DoctorSearchFilterDto { PageSize = 100 });
        var options = result.Data?.Items.Select(d => new DoctorOption(d.DoctorId, d.FullName, d.SpecializationName)).ToList() ?? new();
        if (doctorId is int id && !options.Any(d => d.DoctorId == id))
        {
            var d = (await doctors.GetByIdAsync(id)).Data;
            if (d is { IsActive: true, ApprovalStatus: DoctorApprovalStatus.Approved })
                options.Add(new DoctorOption(d.DoctorId, d.FullName, d.SpecializationName));
        }
        return View(new BookingViewModel { DoctorId = doctorId, Days = Enumerable.Range(0, 7).Select(i => today.AddDays(i)).ToList(), Doctors = options });
    }
    [HttpGet]
    public async Task<IActionResult> Slots(int doctorId, string date)
    {
        if (doctorId <= 0 || !DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)) return BadRequest(new { message = "Invalid doctor or date." });
        var result = await appointments.GetAvailableSlotsAsync(doctorId, day);
        if (!result.IsSuccess || result.Data == null) return BadRequest(new { message = result.Message });
        return Json(result.Data.Select(s => new { value = s.StartTime.ToString("HH:mm"), label = s.StartTime.ToString("hh:mm tt", CultureInfo.InvariantCulture), morning = s.StartTime.Hour < 12, available = s.IsAvailable }));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm([FromBody] BookingRequest? req)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        if (req == null || req.DoctorId <= 0 || req.Reason?.Length > 500 ||
            !DateOnly.TryParseExact(req.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ||
            !TimeOnly.TryParseExact(req.Time, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
            return BadRequest(new { message = "Invalid appointment details." });
        var result = await appointments.CreateAppointmentAsync(new CreateAppointmentDto { DoctorId = req.DoctorId, AppointmentDate = day, StartTime = start, Type = req.Telehealth ? AppointmentType.Online : AppointmentType.InPerson, Reason = req.Reason }, userId);
        if (!result.IsSuccess) return BadRequest(new { message = result.Message });
        return Ok(new { message = result.Message });
    }
}