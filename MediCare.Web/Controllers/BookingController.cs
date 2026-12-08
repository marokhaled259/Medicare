using System.Globalization;
using System.Security.Claims;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

public class BookingController : Controller
{
    private readonly IUnitOfWork _uow;
    public BookingController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index(int? doctorId)
    {
        var vm = new BookingViewModel
        {
            DoctorId = doctorId,
            Days = Enumerable.Range(0, 7).Select(i => DateTime.Today.AddDays(i)).ToList()
        };

        var users = _uow.Repository<ApplicationUser>();
        var specs = await _uow.Repository<Specialization>().GetAllAsync();
        var doctors = await _uow.Repository<Doctor>().FindAsync(d => d.IsActive);
        foreach (var d in doctors)
        {
            var u = await users.FirstOrDefaultAsync(x => x.Id == d.UserId);
            var s = specs.FirstOrDefault(x => x.SpecializationId == d.SpecializationId);
            vm.Doctors.Add(new DoctorOption(d.DoctorId, u?.FullName ?? "Doctor", s?.Name ?? ""));
        }
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Slots(int doctorId, string date)
    {
        var doctor = await _uow.Repository<Doctor>().GetByIdAsync(doctorId);
        if (doctor == null || !DateOnly.TryParse(date, CultureInfo.InvariantCulture, out var day)) return NotFound();

        var taken = (await _uow.Repository<Appointment>().FindAsync(a =>
            a.DoctorId == doctorId && a.AppointmentDate == day &&
            a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.Rejected))
            .Select(a => a.StartTime).ToHashSet();

        var step = TimeSpan.FromMinutes(doctor.AppointmentDuration > 0 ? doctor.AppointmentDuration : 30);
        var now = TimeOnly.FromDateTime(DateTime.Now);
        var isToday = day == DateOnly.FromDateTime(DateTime.Today);
        var slots = new List<object>();
        for (var t = new TimeOnly(8, 0); t < new TimeOnly(16, 0); t = t.Add(step))
        {
            var ok = !taken.Contains(t) && !(isToday && t <= now);
            slots.Add(new { value = t.ToString("HH:mm"), label = t.ToString("hh:mm tt", CultureInfo.InvariantCulture), morning = t.Hour < 12, available = ok });
        }
        return Json(slots);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm([FromBody] BookingRequest req)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized(new { message = "Please sign in to book." });

        var patient = await _uow.Repository<Patient>().FirstOrDefaultAsync(p => p.UserId == userId);
        var doctor = await _uow.Repository<Doctor>().GetByIdAsync(req.DoctorId);
        if (patient == null || doctor == null) return BadRequest(new { message = "Invalid patient or doctor." });
        if (!DateOnly.TryParse(req.Date, CultureInfo.InvariantCulture, out var day) ||
            !TimeOnly.TryParse(req.Time, CultureInfo.InvariantCulture, out var start))
            return BadRequest(new { message = "Invalid date or time." });

        var busy = await _uow.Repository<Appointment>().AnyAsync(a =>
            a.DoctorId == doctor.DoctorId && a.AppointmentDate == day && a.StartTime == start &&
            a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.Rejected);
        if (busy) return Conflict(new { message = "This time was just taken." });

        await _uow.Repository<Appointment>().AddAsync(new Appointment
        {
            DoctorId = doctor.DoctorId,
            PatientId = patient.PatientId,
            AppointmentDate = day,
            StartTime = start,
            EndTime = start.AddMinutes(doctor.AppointmentDuration > 0 ? doctor.AppointmentDuration : 30),
            ConsultationFee = doctor.ConsultationFee,
            Status = AppointmentStatus.Pending,
            Type = req.Telehealth ? AppointmentType.Online : AppointmentType.InPerson,
            Reason = req.Reason
        });
        await _uow.SaveChangesAsync();
        return Ok(new { message = "Appointment requested. Waiting for the doctor's confirmation." });
    }
}