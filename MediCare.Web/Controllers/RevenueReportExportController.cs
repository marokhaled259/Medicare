using System.Security.Claims;
using MediCare.Services.DTOs.Reports;
using MediCare.Services.Interfaces;
using MediCare.Services.Implementations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Admin")]
[Route("admin/revenue-reports")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RevenueReportExportController(IRevenueReportService reports) : Controller
{
    [HttpGet("export/pdf")]
    public Task<IActionResult> Pdf([FromQuery] RevenueFilterDto filter) => Export(filter, false);

    [HttpGet("export/excel")]
    public Task<IActionResult> Excel([FromQuery] RevenueFilterDto filter) => Export(filter, true);

    private async Task<IActionResult> Export(RevenueFilterDto filter, bool excel)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await reports.GetRevenueReportAsync(filter, userId);
        if (!result.IsSuccess || result.Data == null)
        {
            if (result.Message == "Access denied.") return Forbid();
            return BadRequest(result);
        }
        var report = result.Data;
        var name = $"RevenueReport_{report.FromDate:yyyy-MM-dd}_{report.ToDate:yyyy-MM-dd}";
        return excel
            ? File(RevenueReportExports.Excel(report), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name + ".xlsx")
            : File(RevenueReportExports.Pdf(report), "application/pdf", name + ".pdf");
    }
}
