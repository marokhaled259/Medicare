
using System.Security.Claims;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("admin/dashboard")]
    [ResponseCache(NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class AdminDashboardController : Controller
    {
        private readonly IAdminDashboardService _dashboardService;

        public AdminDashboardController(
            IAdminDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        // ========================
        // General Statistics
        // ========================

        [HttpGet("statistics")]
        public async Task<IActionResult> GetStatistics()
        {
            var userId = GetCurrentUserId();

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var result = await _dashboardService
                .GetStatisticsAsync(userId);

            if (!result.IsSuccess)
            {
                if (result.Message == "Access denied.")
                    return Forbid();

                return BadRequest(result);
            }

            return Ok(result);
        }

        // ========================
        // Monthly Appointments
        // ========================

        [HttpGet("monthly-appointments")]
        public async Task<IActionResult> GetMonthlyAppointments()
        {
            var userId = GetCurrentUserId();

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var result = await _dashboardService
                .GetMonthlyAppointmentsAsync(userId);

            if (!result.IsSuccess)
            {
                if (result.Message == "Access denied.")
                    return Forbid();

                return BadRequest(result);
            }

            return Ok(result);
        }

        // ========================
        // Monthly Revenue
        // ========================

        [HttpGet("monthly-revenue")]
        public async Task<IActionResult> GetMonthlyRevenue()
        {
            var userId = GetCurrentUserId();

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var result = await _dashboardService
                .GetMonthlyRevenueAsync(userId);

            if (!result.IsSuccess)
            {
                if (result.Message == "Access denied.")
                    return Forbid();

                return BadRequest(result);
            }

            return Ok(result);
        }

        // ========================
        // Appointments By Status
        // ========================

        [HttpGet("appointments-by-status")]
        public async Task<IActionResult> GetAppointmentsByStatus()
        {
            var userId = GetCurrentUserId();

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var result = await _dashboardService
                .GetAppointmentsByStatusAsync(userId);

            if (!result.IsSuccess)
            {
                if (result.Message == "Access denied.")
                    return Forbid();

                return BadRequest(result);
            }

            return Ok(result);
        }

        // ========================
        // Appointments By Specialization
        // ========================

        [HttpGet("appointments-by-specialization")]
        public async Task<IActionResult>
            GetAppointmentsBySpecialization()
        {
            var userId = GetCurrentUserId();

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var result = await _dashboardService
                .GetAppointmentsBySpecializationAsync(userId);

            if (!result.IsSuccess)
            {
                if (result.Message == "Access denied.")
                    return Forbid();

                return BadRequest(result);
            }

            return Ok(result);
        }

        // ========================
        // Helper
        // ========================

        private string? GetCurrentUserId()
        {
            return User.FindFirstValue(
                ClaimTypes.NameIdentifier);
        }
    }
}
