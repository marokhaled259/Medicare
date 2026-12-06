using System.Security.Claims;
using MediCare.Services.DTOs.Patients;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    public class PatientController : Controller
    {
        private readonly IPatientService _patientService;
        private readonly IWebHostEnvironment _env;

        public PatientController(
            IPatientService patientService,
            IWebHostEnvironment env)
        {
            _patientService = patientService;
            _env = env;
        }

        // GET: /Patient/Profile
        [HttpGet]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Profile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var result = await _patientService.GetByUserIdAsync(userId);
            if (!result.IsSuccess || result.Data == null)
                return NotFound();

            var p = result.Data;
            var updateDto = new UpdatePatientProfileDto
            {
                PatientId = p.PatientId,
                FullName = p.FullName,
                PhoneNumber = p.PhoneNumber ?? string.Empty,
                DateOfBirth = p.DateOfBirth,
                Gender = p.Gender,
                Address = p.Address,
                City = p.City,
                BloodType = p.BloodType,
                Allergies = p.Allergies,
                ChronicDiseases = p.ChronicDiseases,
                MedicalHistory = p.MedicalHistory,
                EmergencyContactName = p.EmergencyContactName,
                EmergencyContactPhone = p.EmergencyContactPhone
            };

            ViewBag.ProfileImageUrl = p.ProfileImageUrl;
            return View(updateDto);
        }

        // POST: /Patient/Profile
        [HttpPost]
        [Authorize(Roles = "Patient")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(UpdatePatientProfileDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var currentPatient = await _patientService.GetByUserIdAsync(userId);
            if (!currentPatient.IsSuccess || currentPatient.Data == null)
                return NotFound();

            dto.PatientId = currentPatient.Data.PatientId;

            if (!ModelState.IsValid)
            {
                ViewBag.ProfileImageUrl = currentPatient.Data.ProfileImageUrl;
                return View(dto);
            }

            var result = await _patientService.UpdateProfileAsync(dto, _env.WebRootPath);
            if (!result.IsSuccess)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                ViewBag.ProfileImageUrl = currentPatient.Data.ProfileImageUrl;
                return View(dto);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Profile));
        }

        // GET: /Patient/Details/5 
        [HttpGet]
        [Authorize(Roles = "Admin,Doctor")]
        public async Task<IActionResult> Details(int id)
        {
            var result = await _patientService.GetByIdAsync(id);
            if (!result.IsSuccess || result.Data == null)
                return NotFound();

            return View(result.Data);
        }
    }
}