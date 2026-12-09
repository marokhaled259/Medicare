using System.Security.Claims;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Doctor")]
public class DoctorController : Controller
{
    private readonly IUnitOfWork _uow;
    public DoctorController(IUnitOfWork uow) => _uow = uow;

    private Task<Doctor?> CurrentDoctor()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return _uow.Repository<Doctor>().FirstOrDefaultAsync(d => d.UserId == userId);
    }

    public async Task<IActionResult> Dashboard()
    {
        var vm = new DoctorDashboardViewModel();
        var doctor = await CurrentDoctor();
        if (doctor == null) return View(vm);

        var users = _uow.Repository<ApplicationUser>();
        var dUser = await users.FirstOrDefaultAsync(u => u.Id == doctor.UserId);
        var spec = await _uow.Repository<Specialization>().GetByIdAsync(doctor.SpecializationId);
        vm.DoctorName = dUser?.FullName ?? "Doctor";
        vm.Specialty = spec?.Name ?? "";
        vm.AvgMinutes = doctor.AppointmentDuration;
        vm.IsAvailable = doctor.IsAvailable;

        var today = DateOnly.FromDateTime(DateTime.Today);
        var from = today.AddDays(-7);
        var appts = (await _uow.Repository<Appointment>()
                .FindAsync(a => a.DoctorId == doctor.DoctorId && a.AppointmentDate >= from))
            .Where(a => a.AppointmentDate == today
                ? a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed
                    || a.Status == AppointmentStatus.InProgress || a.Status == AppointmentStatus.Completed
                : a.AppointmentDate > today
                    ? a.Status == AppointmentStatus.Pending
                    : a.Status == AppointmentStatus.Completed)
            .OrderBy(a => a.AppointmentDate < today ? 1 : 0).ThenBy(a => a.AppointmentDate).ThenBy(a => a.StartTime)
            .ToList();

        var patIds = appts.Select(a => a.PatientId).Distinct().ToList();
        var patients = (await _uow.Repository<Patient>().FindAsync(p => patIds.Contains(p.PatientId)))
            .ToDictionary(p => p.PatientId);
        var uids = patients.Values.Select(p => p.UserId).ToList();
        var pUsers = (await users.FindAsync(u => uids.Contains(u.Id))).ToDictionary(u => u.Id);

        foreach (var a in appts)
        {
            if (!patients.TryGetValue(a.PatientId, out var patient)) continue;
            pUsers.TryGetValue(patient.UserId, out var pUser);

            var age = today.Year - patient.DateOfBirth.Year;
            if (patient.DateOfBirth > today.AddYears(-age)) age--;

            var status = a.Status switch
            {
                AppointmentStatus.Pending => "Pending",
                AppointmentStatus.Confirmed => "Waiting",
                AppointmentStatus.InProgress => "In Consultation",
                _ => "Completed"
            };
            var isToday = a.AppointmentDate == today;
            var when = isToday
                ? a.StartTime.ToString("HH:mm")
                : a.AppointmentDate.ToString("dd MMM") + " · " + a.StartTime.ToString("HH:mm");
            var allergies = string.IsNullOrWhiteSpace(patient.Allergies) ? null : patient.Allergies;

            vm.Patients.Add(new PatientVisit(a.AppointmentId, when, isToday, pUser?.FullName ?? "Patient", age,
                allergies, a.Reason ?? "", status, a.Type == AppointmentType.Online ? "Online" : "In-person"));
        }
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, string op)
    {
        var doctor = await CurrentDoctor();
        var repo = _uow.Repository<Appointment>();
        var a = await repo.GetByIdAsync(id);
        if (doctor == null || a == null || a.DoctorId != doctor.DoctorId) return NotFound();

        AppointmentStatus? next = (op, a.Status) switch
        {
            ("confirm", AppointmentStatus.Pending) => AppointmentStatus.Confirmed,
            ("reject", AppointmentStatus.Pending) => AppointmentStatus.Rejected,
            ("start", AppointmentStatus.Confirmed) => AppointmentStatus.InProgress,
            ("complete", AppointmentStatus.InProgress) => AppointmentStatus.Completed,
            _ => null
        };
        if (next == null) return RedirectToAction(nameof(Dashboard));

        a.Status = next.Value;
        a.UpdatedAt = DateTime.UtcNow;
        repo.Update(a);
        await _uow.SaveChangesAsync();

        return op == "start"
            ? RedirectToAction("Create", "Prescription", new { appointmentId = a.AppointmentId })
            : RedirectToAction(nameof(Dashboard));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAvailability(bool available)
    {
        var doctor = await CurrentDoctor();
        if (doctor == null) return NotFound();
        doctor.IsAvailable = available;
        doctor.UpdatedAt = DateTime.UtcNow;
        _uow.Repository<Doctor>().Update(doctor);
        await _uow.SaveChangesAsync();
        return Ok();
    }
}
