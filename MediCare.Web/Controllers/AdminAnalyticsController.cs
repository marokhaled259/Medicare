using System.Security.Claims;
using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Dashboard;
using MediCare.Services.Implementations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Admin")]
[Route("admin/dashboard")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminAnalyticsController(AdminAnalyticsService analytics) : Controller
{
    [HttpGet("popular-doctors")]
    public Task<IActionResult> PopularDoctors() => Run(analytics.GetPopularDoctorsAsync);

    [HttpGet("patient-gender")]
    public Task<IActionResult> PatientGender() => Run(analytics.GetPatientGenderAsync);

    [HttpGet("patient-age-groups")]
    public Task<IActionResult> PatientAgeGroups() => Run(analytics.GetPatientAgeGroupsAsync);

    [HttpGet("monthly-new-patients")]
    public Task<IActionResult> MonthlyNewPatients() => Run(analytics.GetMonthlyNewPatientsAsync);

    private async Task<IActionResult> Run(Func<string, Task<ServiceResult<DashboardChartDto>>> action)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        var result = await action(userId);
        if (!result.IsSuccess)
        {
            if (result.Message == "Access denied.") return Forbid();
            return BadRequest(result);
        }
        return Ok(result);
    }
}
