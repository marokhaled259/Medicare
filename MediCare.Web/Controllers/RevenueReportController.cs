
using System.Security.Claims;
using MediCare.Services.DTOs.Reports;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("admin/revenue-reports")]
    [ResponseCache(NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class RevenueReportController : Controller
    {
        private readonly IRevenueReportService _revenueService;

        public RevenueReportController(
            IRevenueReportService revenueService)
        {
            _revenueService = revenueService;
        }

        // ========================
        // Get Revenue Report
        // ========================

        [HttpGet]
        public async Task<IActionResult> GetRevenueReport(
            [FromQuery] RevenueFilterDto filter)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _revenueService
                .GetRevenueReportAsync(filter, userId);

            if (!result.IsSuccess)
            {
                if (result.Message == "Access denied.")
                    return Forbid();

                return BadRequest(result);
            }

            return Ok(result);
        }

        // ========================
        // Export Revenue Report
        // ========================

        [HttpGet("export")]
        public async Task<IActionResult> ExportRevenueReport(
            [FromQuery] RevenueFilterDto filter)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _revenueService
                .ExportRevenueReportCsvAsync(filter, userId);

            if (!result.IsSuccess || result.Data == null)
            {
                if (result.Message == "Access denied.")
                    return Forbid();

                return BadRequest(result);
            }

            var fileName =
                $"RevenueReport_{filter.FromDate:yyyy-MM-dd}_{filter.ToDate:yyyy-MM-dd}.csv";

            return File(
                result.Data,
                "text/csv; charset=utf-8",
                fileName);
        }
    }
}
