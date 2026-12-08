using System.Security.Claims;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

public class DoctorController : Controller
{
    private readonly IUnitOfWork _uow;
    public DoctorController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Dashboard()
    {
        var vm = new DoctorDashboardViewModel();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return View(vm);

        var doctor = await _uow.Repository<Doctor>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (doctor == null) return View(vm);

        var users = _uow.Repository<ApplicationUser>();
        var dUser = await users.FirstOrDefaultAsync(u => u.Id == doctor.UserId);
        var spec = await _uow.Repository<Specialization>().GetByIdAsync(doctor.SpecializationId);
        vm.DoctorName = dUser?.FullName ?? "Doctor";
        vm.Specialty = spec?.Name ?? "";
        vm.AvgMinutes = doctor.AppointmentDuration;

        var today = DateOnly.FromDateTime(DateTime.Today);
        var appts = await _uow.Repository<Appointment>().FindAsync(a =>
            a.DoctorId == doctor.DoctorId && a.AppointmentDate == today &&
            (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed ||
             a.Status == AppointmentStatus.InProgress || a.Status == AppointmentStatus.Completed));

        foreach (var a in appts.OrderBy(a => a.StartTime))
        {
            var patient = await _uow.Repository<Patient>().GetByIdAsync(a.PatientId);
            if (patient == null) continue;
            var pUser = await users.FirstOrDefaultAsync(u => u.Id == patient.UserId);
            var age = today.Year - patient.DateOfBirth.Year;
            if (patient.DateOfBirth > today.AddYears(-age)) age--;
            var status = a.Status == AppointmentStatus.Completed ? "Completed"
                : a.Status == AppointmentStatus.InProgress ? "In Consultation" : "Waiting";
            var allergies = string.IsNullOrWhiteSpace(patient.Allergies) ? null : patient.Allergies;

            vm.Patients.Add(new PatientVisit(a.AppointmentId, a.StartTime.ToString("HH:mm"),
                pUser?.FullName ?? "Patient", age, Array.Empty<string>(), allergies, a.Reason ?? "", status));
        }
        return View(vm);
    }
}