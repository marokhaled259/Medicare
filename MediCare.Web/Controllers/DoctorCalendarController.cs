using System.Globalization;
using System.Security.Claims;
using MediCare.Services.Interfaces;
using MediCare.Services.DTOs.Appointments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Doctor")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DoctorCalendarController(IAppointmentService appointments, IDoctorService doctors) : Controller
{
    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> Events(string start, string end)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        if (start == null || end == null || start.Length < 10 || end.Length < 10 ||
            !DateOnly.TryParseExact(start[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var from) ||
            !DateOnly.TryParseExact(end[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var exclusiveEnd) ||
            exclusiveEnd <= from || exclusiveEnd.DayNumber - from.DayNumber > 62)
            return BadRequest();
        var doctor = await doctors.GetByUserIdAsync(userId);
        if (!doctor.IsSuccess || doctor.Data == null || !doctor.Data.IsActive || doctor.Data.ApprovalStatus != MediCare.Data.Enums.DoctorApprovalStatus.Approved) return Forbid();
        var list = new List<object>();
        for (var page = 1; page <= 100; page++)
        {
            var r = await appointments.GetAppointmentsAsync(new AppointmentFilterDto { DoctorId = doctor.Data.DoctorId, FromDate = from, ToDate = exclusiveEnd.AddDays(-1), PageNumber = page, PageSize = 100 }, userId);
            if (!r.IsSuccess || r.Data == null) return BadRequest();
            foreach(var a in r.Data.Items)
            {
                list.Add(new { id = a.AppointmentId, title = $"Visit #{a.AppointmentId} · {a.Status}", start = $"{a.AppointmentDate:yyyy-MM-dd}T{a.StartTime:HH:mm:ss}", end = $"{a.AppointmentDate:yyyy-MM-dd}T{a.EndTime:HH:mm:ss}", color = a.Status.ToString() switch { "Pending" => "#b45309", "Confirmed" => "#2563eb", "Completed" => "#15803d", "InProgress" => "#7c3aed", _ => "#64748b" } });
            }
            if (!r.Data.HasNextPage) return Json(list);
        }
        return BadRequest("Select a smaller date range.");
    }
}