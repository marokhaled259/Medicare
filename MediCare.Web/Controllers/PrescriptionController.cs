using MediCare.Services;
using MediCare.Services.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ApiController]
[Authorize]
[Route("api/prescriptions")]
public class PrescriptionController(IPrescriptionService service) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> Create(CreatePrescriptionDto dto)
    {
        var prescription = await service.CreateAsync(dto, User.ToContext());
        return CreatedAtAction(nameof(GetById), new { id = prescription.PrescriptionId }, prescription);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id) =>
        Ok(await service.GetByIdAsync(id, User.ToContext()));

    [HttpGet("record/{medicalRecordId:int}")]
    public async Task<IActionResult> GetByRecord(int medicalRecordId) =>
        Ok(await service.GetByRecordAsync(medicalRecordId, User.ToContext()));

    // ---- Prescription history ----

    [HttpGet("my-history")]
    [Authorize(Roles = Roles.Patient)]
    public async Task<IActionResult> MyHistory() =>
        Ok(await service.GetMyHistoryAsync(User.ToContext()));

    [HttpGet("patient/{patientId:int}/history")]
    public async Task<IActionResult> PatientHistory(int patientId) =>
        Ok(await service.GetPatientHistoryAsync(patientId, User.ToContext()));

    // ---- Manage items ----

    [HttpPost("{id:int}/items")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> AddItem(int id, PrescriptionItemInputDto dto) =>
        Ok(await service.AddItemAsync(id, dto, User.ToContext()));

    [HttpPut("{id:int}/items/{itemId:int}")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> UpdateItem(int id, int itemId, PrescriptionItemInputDto dto) =>
        Ok(await service.UpdateItemAsync(id, itemId, dto, User.ToContext()));

    [HttpDelete("{id:int}/items/{itemId:int}")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> RemoveItem(int id, int itemId) =>
        Ok(await service.RemoveItemAsync(id, itemId, User.ToContext()));

    // ---- Deactivate / PDF ----

    [HttpPut("{id:int}/deactivate")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> Deactivate(int id)
    {
        await service.DeactivateAsync(id, User.ToContext());
        return NoContent();
    }

    [HttpGet("{id:int}/pdf")]
    public async Task<IActionResult> ExportPdf(int id)
    {
        var (content, fileName) = await service.ExportPdfAsync(id, User.ToContext());
        return File(content, "application/pdf", fileName);
    }
}

