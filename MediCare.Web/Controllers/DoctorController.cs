using System.Security.Claims;
using MediCare.Services.DTOs.Doctors;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    public class DoctorController : Controller
    {
        private readonly IDoctorService _doctorService;
        private readonly IDoctorScheduleService _scheduleService;
        private readonly IDoctorVacationService _vacationService;
        private readonly ISpecializationService _specializationService;
        private readonly IWebHostEnvironment _env;

        public DoctorController(
            IDoctorService doctorService,
            IDoctorScheduleService scheduleService,
            IDoctorVacationService vacationService,
            ISpecializationService specializationService,
            IWebHostEnvironment env)
        {
            _doctorService = doctorService;
            _scheduleService = scheduleService;
            _vacationService = vacationService;
            _specializationService = specializationService;
            _env = env;
        }

        // ========================
        // Public: Search & Details
        // ========================

        // GET: /Doctor
        [AllowAnonymous]
        public async Task<IActionResult> Index([FromQuery] DoctorSearchFilterDto filter)
        {
            await LoadActiveSpecializationsAsync();
            ViewBag.Filter = filter;

            var result = await _doctorService.SearchAsync(filter);
            return View(result.Data);
        }

        // GET: /Doctor/Details/5
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var doctorResult = await _doctorService.GetByIdAsync(id);
            if (!doctorResult.IsSuccess || doctorResult.Data == null)
                return NotFound();

            var schedulesResult = await _scheduleService.GetByDoctorIdAsync(id);
            ViewBag.Schedules = schedulesResult.Data;

            return View(doctorResult.Data);
        }

        // ========================
        // Doctor Profile Management
        // ========================

        // GET: /Doctor/Profile
        [HttpGet]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Profile()
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null)
                return NotFound();

            await LoadActiveSpecializationsAsync();

            var updateDto = new UpdateDoctorProfileDto
            {
                DoctorId = doctor.DoctorId,
                FullName = doctor.FullName,
                PhoneNumber = doctor.PhoneNumber ?? string.Empty,
                SpecializationId = doctor.SpecializationId,
                Bio = doctor.Bio,
                ConsultationFee = doctor.ConsultationFee,
                YearsOfExperience = doctor.YearsOfExperience,
                ClinicAddress = doctor.ClinicAddress,
                City = doctor.City,
                AppointmentDuration = doctor.AppointmentDuration
            };

            ViewBag.ProfileImageUrl = doctor.ProfileImageUrl;
            return View(updateDto);
        }

        // POST: /Doctor/Profile
        [HttpPost]
        [Authorize(Roles = "Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(UpdateDoctorProfileDto dto)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null)
                return NotFound();

            dto.DoctorId = doctor.DoctorId;

            if (!ModelState.IsValid)
            {
                await LoadActiveSpecializationsAsync();
                ViewBag.ProfileImageUrl = doctor.ProfileImageUrl;
                return View(dto);
            }

            var result = await _doctorService.UpdateProfileAsync(dto, _env.WebRootPath);
            if (!result.IsSuccess)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                await LoadActiveSpecializationsAsync();
                ViewBag.ProfileImageUrl = doctor.ProfileImageUrl;
                return View(dto);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Profile));
        }

        // ========================
        // Certificates Management
        // ========================

        // GET: /Doctor/Certificates
        [HttpGet]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Certificates()
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null)
                return NotFound();

            return View(doctor.Certificates);
        }

        // POST: /Doctor/UploadCertificate
        [HttpPost]
        [Authorize(Roles = "Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadCertificate(UploadCertificateDto dto)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null)
                return NotFound();

            dto.DoctorId = doctor.DoctorId;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please fill in all required certificate fields.";
                return RedirectToAction(nameof(Certificates));
            }

            var result = await _doctorService.UploadCertificateAsync(dto, _env.WebRootPath);
            TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Certificates));
        }

        // POST: /Doctor/DeleteCertificate/5
        [HttpPost]
        [Authorize(Roles = "Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCertificate(int id)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null)
                return NotFound();

            var result = await _doctorService.DeleteCertificateAsync(id, doctor.DoctorId);
            TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Certificates));
        }

        // ========================
        // Schedules Management
        // ========================

        // GET: /Doctor/Schedules
        [HttpGet]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Schedules()
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null)
                return NotFound();

            var result = await _scheduleService.GetByDoctorIdAsync(doctor.DoctorId);
            return View(result.Data);
        }

        // POST: /Doctor/AddSchedule
        [HttpPost]
        [Authorize(Roles = "Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSchedule(CreateDoctorScheduleDto dto)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null)
                return NotFound();

            dto.DoctorId = doctor.DoctorId;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Invalid schedule data.";
                return RedirectToAction(nameof(Schedules));
            }

            var result = await _scheduleService.CreateAsync(dto);
            TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Schedules));
        }

        // POST: /Doctor/UpdateSchedule
        [HttpPost]
        [Authorize(Roles = "Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSchedule(UpdateDoctorScheduleDto dto)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null)
                return NotFound();

            dto.DoctorId = doctor.DoctorId;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Invalid schedule data.";
                return RedirectToAction(nameof(Schedules));
            }

            var result = await _scheduleService.UpdateAsync(dto);
            TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Schedules));
        }

        // POST: /Doctor/DeleteSchedule/5
        [HttpPost]
        [Authorize(Roles = "Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSchedule(int id)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null)
                return NotFound();

            var result = await _scheduleService.DeleteAsync(id, doctor.DoctorId);
            TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Schedules));
        }

        // ========================
        // Vacations Management
        // ========================

        // GET: /Doctor/Vacations
        [HttpGet]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Vacations()
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null)
                return NotFound();

            var result = await _vacationService.GetByDoctorIdAsync(doctor.DoctorId);
            return View(result.Data);
        }

        // POST: /Doctor/AddVacation
        [HttpPost]
        [Authorize(Roles = "Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVacation(CreateDoctorVacationDto dto)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null)
                return NotFound();

            dto.DoctorId = doctor.DoctorId;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Invalid vacation dates.";
                return RedirectToAction(nameof(Vacations));
            }

            var result = await _vacationService.CreateAsync(dto);
            TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Vacations));
        }

        // POST: /Doctor/DeleteVacation/5
        [HttpPost]
        [Authorize(Roles = "Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVacation(int id)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null)
                return NotFound();

            var result = await _vacationService.DeleteAsync(id, doctor.DoctorId);
            TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Vacations));
        }

        // ========================
        // Helpers
        // ========================

        private async Task<DoctorDto?> GetCurrentDoctorAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return null;

            var result = await _doctorService.GetByUserIdAsync(userId);
            return result.IsSuccess ? result.Data : null;
        }

        private async Task LoadActiveSpecializationsAsync()
        {
            var result = await _specializationService.GetAllAsync(activeOnly: true);
            ViewBag.Specializations = result.Data;
        }
    }
}