using System.Security.Claims;
using MediCare.Data.Entities;
using MediCare.Data.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Doctor")]
public class PrescriptionController : Controller
{
    private readonly IUnitOfWork _uow;
    public PrescriptionController(IUnitOfWork uow) => _uow = uow;

    [HttpGet]
    public async Task<IActionResult> Create(int appointmentId)
    {
        var vm = new PrescriptionViewModel { AppointmentId = appointmentId };
        var doctor = await FillHeader(vm);
        if (doctor == null) return NotFound();
        if (!IsOwner(doctor)) return Forbid();

        var record = await _uow.Repository<MedicalRecord>()
            .FirstOrDefaultAsync(r => r.AppointmentId == appointmentId);
        if (record == null) return View(vm);

        vm.Diagnosis = record.Diagnosis;
        vm.ClinicalNotes = record.Notes;

        var rx = await _uow.Repository<Prescription>().FirstOrDefaultAsync(
            p => p.MedicalRecordId == record.MedicalRecordId && p.DoctorId == doctor.DoctorId);
        if (rx == null) return View(vm);

        vm.PrescriptionId = rx.PrescriptionId;
        vm.IsIssued = rx.IsActive;
        vm.IssuedAt = rx.IssuedAt.ToLocalTime();
        var items = await _uow.Repository<PrescriptionItem>().FindAsync(i => i.PrescriptionId == rx.PrescriptionId);
        vm.Items = items.Select(i => new PrescriptionItemViewModel
        {
            MedicationName = i.MedicationName,
            Dosage = i.Dosage,
            Frequency = i.Frequency,
            Duration = i.Duration,
            Instructions = i.Instructions
        }).ToList();
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PrescriptionViewModel model, string submitAction)
    {
        var doctor = await FillHeader(model);
        if (doctor == null) return NotFound();
        if (!IsOwner(doctor)) return Forbid();

        model.Items = model.Items.Where(i => !string.IsNullOrWhiteSpace(i.MedicationName)).ToList();
        var send = submitAction == "send";
        if (send && model.Items.Count == 0)
            ModelState.AddModelError("", "Add at least one medicine before sending.");
        if (!ModelState.IsValid) return View(model);

        var records = _uow.Repository<MedicalRecord>();
        var record = await records.FirstOrDefaultAsync(r => r.AppointmentId == model.AppointmentId);
        if (record == null)
        {
            record = new MedicalRecord { AppointmentId = model.AppointmentId };
            await records.AddAsync(record);
        }
        record.Diagnosis = model.Diagnosis;
        record.Notes = model.ClinicalNotes;
        record.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync();

        var prescriptions = _uow.Repository<Prescription>();
        var rx = await prescriptions.FirstOrDefaultAsync(
            p => p.MedicalRecordId == record.MedicalRecordId && p.DoctorId == doctor.DoctorId);
        if (rx == null)
        {
            rx = new Prescription { MedicalRecordId = record.MedicalRecordId, DoctorId = doctor.DoctorId };
            await prescriptions.AddAsync(rx);
            await _uow.SaveChangesAsync();
        }
        rx.IsActive = send;
        rx.Notes = model.ClinicalNotes;
        rx.UpdatedAt = DateTime.UtcNow;
        if (send) rx.IssuedAt = DateTime.UtcNow;

        var itemsRepo = _uow.Repository<PrescriptionItem>();
        itemsRepo.RemoveRange(await itemsRepo.FindAsync(i => i.PrescriptionId == rx.PrescriptionId));
        await itemsRepo.AddRangeAsync(model.Items.Select(i => new PrescriptionItem
        {
            PrescriptionId = rx.PrescriptionId,
            MedicationName = i.MedicationName.Trim(),
            Dosage = i.Dosage.Trim(),
            Frequency = i.Frequency.Trim(),
            Duration = i.Duration.Trim(),
            Instructions = i.Instructions
        }));
        await _uow.SaveChangesAsync();

        TempData["Success"] = send ? "E-Prescription sent." : "Draft saved.";
        return RedirectToAction(nameof(Create), new { appointmentId = model.AppointmentId });
    }

    [HttpGet]
    public IActionResult Preview() => View("Create", new PrescriptionViewModel
    {
        DoctorName = "Dr. Ahmed Hassan",
        DoctorSpecialization = "Cardiology",
        PatientName = "Sara Mohamed",
        PatientAge = 30,
        BloodType = "O+",
        Allergies = "Penicillin",
        Items = new()
    {
        new PrescriptionItemViewModel { MedicationName = "Paracetamol", Dosage = "500 mg", Frequency = "3x daily", Duration = "5 days" }
    }
    });

    private async Task<Doctor?> FillHeader(PrescriptionViewModel vm)
    {
        var appt = await _uow.Repository<Appointment>().GetByIdAsync(vm.AppointmentId);
        if (appt == null) return null;
        var doctor = await _uow.Repository<Doctor>().GetByIdAsync(appt.DoctorId);
        var patient = await _uow.Repository<Patient>().GetByIdAsync(appt.PatientId);
        if (doctor == null || patient == null) return null;
        
        var users = _uow.Repository<ApplicationUser>();
        var dUser = await users.FirstOrDefaultAsync(u => u.Id == doctor.UserId);
        var pUser = await users.FirstOrDefaultAsync(u => u.Id == patient.UserId);
        var spec = await _uow.Repository<Specialization>().GetByIdAsync(doctor.SpecializationId);

        vm.DoctorName = dUser?.FullName ?? "Doctor";
        vm.DoctorSpecialization = spec?.Name;
        vm.PatientName = pUser?.FullName ?? "Patient";
        vm.BloodType = patient.BloodType;
        vm.Allergies = patient.Allergies;

        var today = DateOnly.FromDateTime(DateTime.Today);
        var age = today.Year - patient.DateOfBirth.Year;
        if (patient.DateOfBirth > today.AddYears(-age)) age--;
        vm.PatientAge = age;
        return doctor;
    }

    private bool IsOwner(Doctor doctor) =>
        User.Identity?.IsAuthenticated != true || doctor.UserId == User.FindFirstValue(ClaimTypes.NameIdentifier);
}