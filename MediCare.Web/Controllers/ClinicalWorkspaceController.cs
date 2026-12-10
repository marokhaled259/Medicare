using System.Security.Claims;
using MediCare.Data.Enums;
using MediCare.Services;
using MediCare.Services.DTOs;
using MediCare.Services.Interfaces;
using MediCare.Services.Exceptions;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Doctor,Patient")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ClinicalWorkspaceController(IMedicalRecordService records, IPrescriptionService prescriptions, IAppointmentService appointments) : Controller
{
    [HttpGet, Authorize(Roles = "Patient")]
    public async Task<IActionResult> History() => View(await records.GetMyHistoryAsync(User.ToContext()));

    [HttpGet, Authorize(Roles = "Doctor")]
    public async Task<IActionResult> Visit(int appointmentId)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == null) return Unauthorized();
        var result = await appointments.GetAppointmentByIdAsync(appointmentId, id);
        if (!result.IsSuccess || result.Data == null) return NotFound();
        var a = result.Data;
        if (a.Status is not (AppointmentStatus.InProgress or AppointmentStatus.Completed)) return BadRequest("Start the appointment first.");
        var existing = (await records.GetPatientHistoryAsync(a.PatientId, User.ToContext())).FirstOrDefault(x => x.AppointmentId == appointmentId);
        if (existing != null) return RedirectToAction(nameof(Details), new { id = existing.MedicalRecordId });
        ViewBag.PatientName = a.PatientName;
        return View(new CreateMedicalRecordDto { AppointmentId = appointmentId });
    }

    [HttpPost, Authorize(Roles = "Doctor")]
    public async Task<IActionResult> Create(CreateMedicalRecordDto dto)
    {
        if (!ModelState.IsValid || (dto.RequiresFollowUp && (!dto.FollowUpDate.HasValue || dto.FollowUpDate.Value < MediCare.Services.Security.ClinicClock.Today))) { TempData["Error"] = "Enter a valid diagnosis and, if required, a follow-up date that is today or later."; return RedirectToAction(nameof(Visit), new { appointmentId = dto.AppointmentId }); }
        try
        {
            var r = await records.CreateAsync(dto, User.ToContext());
            return RedirectToAction(nameof(Details), new { id = r.MedicalRecordId });
        }
        catch (BadRequestException) { TempData["Error"] = "Record could not be created. Check the appointment and follow-up fields."; return RedirectToAction(nameof(Visit), new { appointmentId = dto.AppointmentId }); }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var record = await records.GetByIdAsync(id, User.ToContext());
        var rx = await prescriptions.GetByRecordAsync(id, User.ToContext());
        return View(new ClinicalRecordViewModel(record, rx));
    }

    [HttpPost, Authorize(Roles = "Doctor")]
    public async Task<IActionResult> Edit(int id, UpdateMedicalRecordDto dto)
    {
        if (!ModelState.IsValid) TempData["Error"] = "Invalid record fields.";
        else { await records.UpdateAsync(id, dto, User.ToContext()); TempData["Success"] = "Record updated."; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, Authorize(Roles = "Doctor")]
    public async Task<IActionResult> FollowUp(int id, FollowUpDto dto)
    {
        if (!ModelState.IsValid || (dto.RequiresFollowUp && (!dto.FollowUpDate.HasValue || dto.FollowUpDate.Value < MediCare.Services.Security.ClinicClock.Today)))
            TempData["Error"] = "Select a follow-up date that is today or later (Egypt time).";
        else
        {
            try
            {
                await records.SetFollowUpAsync(id, dto, User.ToContext());
                TempData["Success"] = "Follow-up updated.";
            }
            catch (BadRequestException)
            {
                TempData["Error"] = "Invalid follow-up date. Please check the selected date.";
            }
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> Upload(int id, UploadMedicalDocumentDto dto)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(dto.DocumentType)) TempData["Error"] = "Select a valid document and title.";
        else { await records.UploadDocumentAsync(id, dto, User.ToContext()); TempData["Success"] = "Document uploaded."; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, Authorize(Roles = "Doctor")]
    public async Task<IActionResult> Issue(CreatePrescriptionDto dto)
    {
        if (!ModelState.IsValid || dto.Items == null || dto.Items.Count < 1 || dto.Items.Count > 30)
        {
            TempData["Error"] = "Enter valid prescription items.";
            return RedirectToAction(nameof(Details), new { id = dto.MedicalRecordId });
        }
        await prescriptions.CreateAsync(dto, User.ToContext());
        TempData["Success"] = "Prescription issued.";
        return RedirectToAction(nameof(Details), new { id = dto.MedicalRecordId });
    }

    [HttpPost, Authorize(Roles = "Doctor")]
    public async Task<IActionResult> Deactivate(int id, int prescriptionId)
    {
        var p = await prescriptions.GetByIdAsync(prescriptionId, User.ToContext());
        if (p.MedicalRecordId != id) return BadRequest();
        await prescriptions.DeactivateAsync(prescriptionId, User.ToContext());
        return RedirectToAction(nameof(Details), new { id });
    }
}