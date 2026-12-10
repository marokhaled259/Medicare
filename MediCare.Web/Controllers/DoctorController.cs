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
            ViewBag.DoctorInfo = doctor;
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
                ViewBag.DoctorInfo = doctor;
                return View(dto);
            }

            var result = await _doctorService.UpdateProfileAsync(dto, _env.WebRootPath);
            if (!result.IsSuccess)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                await LoadActiveSpecializationsAsync();
                ViewBag.ProfileImageUrl = doctor.ProfileImageUrl;
                ViewBag.DoctorInfo = doctor;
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

        [HttpGet]
        [Authorize(Roles = "Doctor")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Dashboard(int page = 1)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null || !doctor.IsActive || doctor.ApprovalStatus != MediCare.Data.Enums.DoctorApprovalStatus.Approved) return Forbid();
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();
            if (page < 1 || page > 100000) return BadRequest();
            var service = HttpContext.RequestServices.GetRequiredService<IAppointmentService>();
            var result = await service.GetAppointmentsAsync(new MediCare.Services.DTOs.Appointments.AppointmentFilterDto { DoctorId = doctor.DoctorId, PageNumber = page, PageSize = 50 }, userId);
            if (!result.IsSuccess || result.Data == null) return BadRequest(result.Message);
            return View(new MediCare.Web.ViewModels.DoctorWorkspaceModel(doctor, result.Data));
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> SetStatus(MediCare.Services.DTOs.Appointments.UpdateAppointmentStatusDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();
            if (!ModelState.IsValid) { TempData["Error"] = "Invalid appointment status."; return RedirectToAction(nameof(Dashboard)); }
            var service = HttpContext.RequestServices.GetRequiredService<IAppointmentService>();
            var result = await service.UpdateAppointmentStatusAsync(dto, userId);
            TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> SetAvailability(bool available)
        {
            if (!ModelState.IsValid) return BadRequest();
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();
            var db = HttpContext.RequestServices.GetRequiredService<MediCare.Data.Context.ApplicationDbContext>();
            var doctor = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.SingleOrDefaultAsync(db.Doctors, d => d.UserId == userId && d.IsActive && d.ApprovalStatus == MediCare.Data.Enums.DoctorApprovalStatus.Approved);
            if (doctor == null) return Forbid();
            doctor.IsAvailable = available;
            doctor.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            TempData["Success"] = available ? "New bookings enabled." : "New bookings and rescheduling paused.";
            return RedirectToAction(nameof(Dashboard));
        }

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
