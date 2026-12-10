using System.Security.Claims;
using MediCare.Services.Interfaces;
using MediCare.Services.DTOs.ClinicSettings;
using MediCare.Services.DTOs.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace MediCare.Web.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("admin/manage")]
public class AdminOperationsController(IClinicSettingService settings, IRevenueReportService reports) : Controller
{
    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet("settings")]
    public async Task<IActionResult> Settings()
    {
        if (UserId is not string id) return Unauthorized();
        var result = await settings.GetSettingsAsync(id);
        if (!result.IsSuccess || result.Data == null) return Forbid();
        var d = result.Data;
        return View(new UpdateClinicSettingDto { ClinicName = d.ClinicName, Email = d.Email, PhoneNumber = d.PhoneNumber, Address = d.Address, LogoUrl = d.LogoUrl, Currency = d.Currency, MaxBookingDaysInAdvance = d.MaxBookingDaysInAdvance, CancellationDeadlineHours = d.CancellationDeadlineHours, RescheduleDeadlineHours = d.RescheduleDeadlineHours, ReminderHoursBeforeAppointment = d.ReminderHoursBeforeAppointment, AllowOnlineAppointments = d.AllowOnlineAppointments, AllowPatientCancellation = d.AllowPatientCancellation, AllowPatientRescheduling = d.AllowPatientRescheduling, MaintenanceMode = d.MaintenanceMode });
    }

    [HttpPost("settings"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Settings(UpdateClinicSettingDto dto)
    {
        if (UserId is not string id) return Unauthorized();
        if (!ModelState.IsValid) return View(dto);
        var result = await settings.UpdateSettingsAsync(dto, id);
        if (!result.IsSuccess) { ModelState.AddModelError(string.Empty, result.Message); return View(dto); }
        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Settings));
    }

    [HttpGet("reports")]
    public async Task<IActionResult> Reports([FromQuery] RevenueFilterDto filter)
    {
        if (UserId is not string id) return Unauthorized();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo")));
        if (!Request.Query.ContainsKey("FromDate") && !Request.Query.ContainsKey("ToDate"))
        {
            filter.FromDate = new DateOnly(today.Year, today.Month, 1);
            filter.ToDate = today;
            ModelState.Remove(nameof(filter.FromDate));
            ModelState.Remove(nameof(filter.ToDate));
        }
        ViewBag.Filter = filter;
        if (!ModelState.IsValid) return View((RevenueReportDto?)null);
        var result = await reports.GetRevenueReportAsync(filter, id);
        if (!result.IsSuccess) { ModelState.AddModelError(string.Empty, result.Message); return View((RevenueReportDto?)null); }
        return View(result.Data);
    }
}