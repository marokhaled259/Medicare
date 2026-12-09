using System.Security.Claims;
using MediCare.Data.Entities;
using MediCare.Data.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize]
public class MyPrescriptionsController : Controller
{
    private readonly IUnitOfWork _uow;
    public MyPrescriptionsController(IUnitOfWork uow) => _uow = uow;

    private async Task<Patient?> GetPatient()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return await _uow.Repository<Patient>().FirstOrDefaultAsync(p => p.UserId == userId);
    }

    public async Task<IActionResult> Index()
    {
        var vm = new MyPrescriptionsViewModel();
        var patient = await GetPatient();
        if (patient == null) return View(vm);

        var appts = (await _uow.Repository<Appointment>()
            .FindAsync(a => a.PatientId == patient.PatientId)).ToList();
        var apptIds = appts.Select(a => a.AppointmentId).ToList();

        var records = (await _uow.Repository<MedicalRecord>()
            .FindAsync(r => apptIds.Contains(r.AppointmentId))).ToList();
        var recIds = records.Select(r => r.MedicalRecordId).ToList();

        var rxs = (await _uow.Repository<Prescription>()
            .FindAsync(p => recIds.Contains(p.MedicalRecordId) && p.IsActive)).ToList();
        var rxIds = rxs.Select(p => p.PrescriptionId).ToList();
        var items = (await _uow.Repository<PrescriptionItem>()
            .FindAsync(i => rxIds.Contains(i.PrescriptionId))).ToList();

        var doctors = (await _uow.Repository<Doctor>().GetAllAsync()).ToDictionary(d => d.DoctorId);
        var users = (await _uow.Repository<ApplicationUser>().GetAllAsync()).ToDictionary(u => u.Id);
        var specs = (await _uow.Repository<Specialization>().GetAllAsync()).ToDictionary(s => s.SpecializationId);

        vm.Items = rxs.OrderByDescending(p => p.IssuedAt).Select(p =>
        {
            doctors.TryGetValue(p.DoctorId, out var d);
            var name = d != null && users.TryGetValue(d.UserId, out var u) ? u.FullName : "Doctor";
            var sp = d != null && specs.TryGetValue(d.SpecializationId, out var s) ? s.Name : "";
            var rec = records.First(r => r.MedicalRecordId == p.MedicalRecordId);
            return new RxRow(p.PrescriptionId, name, sp, p.IssuedAt.ToLocalTime(),
                             rec.Diagnosis, items.Count(i => i.PrescriptionId == p.PrescriptionId));
        }).ToList();
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var patient = await GetPatient();
        if (patient == null) return Forbid();

        var rx = await _uow.Repository<Prescription>().GetByIdAsync(id);
        if (rx == null || !rx.IsActive) return NotFound();

        var record = await _uow.Repository<MedicalRecord>().GetByIdAsync(rx.MedicalRecordId);
        var appt = record == null ? null : await _uow.Repository<Appointment>().GetByIdAsync(record.AppointmentId);
        if (appt == null) return NotFound();
        if (appt.PatientId != patient.PatientId) return Forbid(); // مريض تاني

        var doctor = await _uow.Repository<Doctor>().GetByIdAsync(rx.DoctorId);
        var dUser = doctor == null ? null
            : await _uow.Repository<ApplicationUser>().FirstOrDefaultAsync(u => u.Id == doctor.UserId);
        var spec = doctor == null ? null
            : await _uow.Repository<Specialization>().GetByIdAsync(doctor.SpecializationId);
        var pUser = await _uow.Repository<ApplicationUser>().FirstOrDefaultAsync(u => u.Id == patient.UserId);
        var items = await _uow.Repository<PrescriptionItem>().FindAsync(i => i.PrescriptionId == rx.PrescriptionId);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var age = today.Year - patient.DateOfBirth.Year;
        if (patient.DateOfBirth > today.AddYears(-age)) age--;

        var vm = new PrescriptionViewModel
        {
            AppointmentId = appt.AppointmentId,
            PrescriptionId = rx.PrescriptionId,
            DoctorName = dUser?.FullName ?? "Doctor",
            DoctorSpecialization = spec?.Name,
            PatientName = pUser?.FullName ?? "Patient",
            PatientAge = age,
            BloodType = patient.BloodType,
            Allergies = patient.Allergies,
            Diagnosis = record!.Diagnosis,
            ClinicalNotes = record.Notes,
            IsIssued = true,
            IssuedAt = rx.IssuedAt.ToLocalTime(),
            Items = items.Select(i => new PrescriptionItemViewModel
            {
                MedicationName = i.MedicationName,
                Dosage = i.Dosage,
                Frequency = i.Frequency,
                Duration = i.Duration,
                Instructions = i.Instructions
            }).ToList()
        };
        return View(vm);
    }
}