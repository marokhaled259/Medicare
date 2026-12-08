
using System.Security.Claims;
using MediCare.Services.DTOs.ClinicSettings;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("admin/clinic-settings")]
    [ResponseCache(NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class ClinicSettingController : Controller
    {
        private readonly IClinicSettingService _clinicSettingService;

        public ClinicSettingController(
            IClinicSettingService clinicSettingService)
        {
            _clinicSettingService = clinicSettingService;
        }

        // ========================
        // Get Clinic Settings
        // ========================

        [HttpGet]
        public async Task<IActionResult> GetSettings()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var result = await _clinicSettingService
                .GetSettingsAsync(userId);

            if (!result.IsSuccess)
            {
                if (result.Message == "Access denied.")
                    return Forbid();

                return NotFound(result);
            }

            return Ok(result);
        }

        // ========================
        // Update Clinic Settings
        // ========================

        [HttpPost("update")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSettings(
            [FromBody] UpdateClinicSettingDto dto)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            if (dto == null || !ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _clinicSettingService
                .UpdateSettingsAsync(dto, userId);

            if (!result.IsSuccess)
            {
                if (result.Message == "Access denied.")
                    return Forbid();

                return BadRequest(result);
            }

            return Ok(result);
        }
    }
}
