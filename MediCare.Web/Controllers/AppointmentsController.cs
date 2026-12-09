using System.Security.Claims;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly IUnitOfWork _uow;
    public AppointmentsController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index()
    {
        var vm = new MyAppointmentsViewModel();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var patient = await _uow.Repository<Patient>().FirstOrDefaultAsync(p => p.UserId == userId);
        if (patient == null) return View(vm);

        var list = await _uow.Repository<Appointment>().FindAsync(a => a.PatientId == patient.PatientId);
        var doctors = (await _uow.Repository<Doctor>().GetAllAsync()).ToDictionary(d => d.DoctorId);
        var users = (await _uow.Repository<ApplicationUser>().GetAllAsync()).ToDictionary(u => u.Id);
        var specs = (await _uow.Repository<Specialization>().GetAllAsync()).ToDictionary(s => s.SpecializationId);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var rows = list.Select(a =>
        {
            doctors.TryGetValue(a.DoctorId, out var d);
            var name = d != null && users.TryGetValue(d.UserId, out var u) ? u.FullName : "Doctor";
            var sp = d != null && specs.TryGetValue(d.SpecializationId, out var s) ? s.Name : "";
            return new AppointmentRow(a.AppointmentId, name, sp, a.AppointmentDate, a.StartTime, a.EndTime, a.Status, a.Type, a.Reason);
        }).ToList();

        bool open(AppointmentRow r) => r.Date >= today && r.Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed or AppointmentStatus.InProgress;
        vm.Upcoming = rows.Where(open).OrderBy(r => r.Date).ThenBy(r => r.Start).ToList();
        vm.Past = rows.Where(r => !open(r)).OrderByDescending(r => r.Date).ThenByDescending(r => r.Start).ToList();
        return View(vm);
    }
}