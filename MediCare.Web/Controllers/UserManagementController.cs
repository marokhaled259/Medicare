using System.Security.Claims;
using MediCare.Services.DTOs.Users;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UserManagementController : Controller
    {
        private readonly IUserManagementService _userManagementService;
        private readonly ISpecializationService _specializationService;

        public UserManagementController(
            IUserManagementService userManagementService,
            ISpecializationService specializationService)
        {
            _userManagementService = userManagementService;
            _specializationService = specializationService;
        }

        // GET: /UserManagement
        public async Task<IActionResult> Index(string? role = null)
        {
            ViewBag.SelectedRole = role;
            var result = await _userManagementService.GetAllUsersAsync(role);
            return View(result.Data);
        }

        // POST: /UserManagement/ToggleStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(string userId)
        {
            var result = await _userManagementService.ToggleUserActiveStatusAsync(userId);
            TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }

        // GET: /UserManagement/PendingDoctors
        public async Task<IActionResult> PendingDoctors()
        {
            var result = await _userManagementService.GetPendingDoctorsAsync();
            return View(result.Data);
        }

        // POST: /UserManagement/ApproveDoctor/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveDoctor(int id)
        {
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var result = await _userManagementService.ApproveDoctorAsync(id, adminId);

            TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(PendingDoctors));
        }

        // POST: /UserManagement/RejectDoctor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectDoctor(RejectDoctorDto dto)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Rejection reason is required.";
                return RedirectToAction(nameof(PendingDoctors));
            }

            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var result = await _userManagementService.RejectDoctorAsync(dto, adminId);

            TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(PendingDoctors));
        }

        // POST: /UserManagement/VerifyCertificate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyCertificate(int id)
        {
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var result = await _userManagementService.VerifyCertificateAsync(id, adminId);

            TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(PendingDoctors));
        }

        // GET: /UserManagement/InviteDoctor
        [HttpGet]
        public async Task<IActionResult> InviteDoctor()
        {
            await LoadActiveSpecializationsAsync();
            return View();
        }

        // POST: /UserManagement/InviteDoctor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InviteDoctor(InviteDoctorDto dto)
        {
            if (!ModelState.IsValid)
            {
                await LoadActiveSpecializationsAsync();
                return View(dto);
            }

            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var result = await _userManagementService.InviteDoctorAsync(dto, adminId);

            if (!result.IsSuccess)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                await LoadActiveSpecializationsAsync();
                return View(dto);
            }

            // TODO:Sending an email to the doctor
            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index), new { role = "Doctor" });
        }

        private async Task LoadActiveSpecializationsAsync()
        {
            var result = await _specializationService.GetAllAsync(activeOnly: true);
            ViewBag.Specializations = result.Data;
        }
    }
}