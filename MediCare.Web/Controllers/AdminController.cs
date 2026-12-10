using System.Security.Claims;
using MediCare.Services.Interfaces;
using MediCare.Services.DTOs.Appointments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace MediCare.Web.Controllers;
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AdminController(IAdminDashboardService dashboard, IAppointmentService appointments, ISpecializationService specs) : Controller
{
    public async Task<IActionResult> Index()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == null) return Unauthorized();
        var result = await dashboard.GetStatisticsAsync(id);
        if (!result.IsSuccess || result.Data == null) return Forbid();
        return View(result.Data);
    }
    public IActionResult Doctors() => RedirectToAction("Index", "UserManagement", new { role = "Doctor" });
    public IActionResult Patients() => RedirectToAction("Index", "UserManagement", new { role = "Patient" });
    public async Task<IActionResult> Appointments(int page = 1)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == null) return Unauthorized();
        if (page < 1 || page > 100000) return BadRequest();
        var result = await appointments.GetAppointmentsAsync(new AppointmentFilterDto { PageNumber = page, PageSize = 50 }, id);
        if (!result.IsSuccess || result.Data == null) return BadRequest(result.Message);
        return View(result.Data);
    }
    public async Task<IActionResult> Specializations()
    {
        var result = await specs.GetAllAsync();
        if (!result.IsSuccess || result.Data == null) return BadRequest(result.Message);
        return View(result.Data);
    }
}