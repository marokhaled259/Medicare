using MediCare.Services;
using MediCare.Services.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ApiController]
[Authorize]
[Route("api/medical-records")]
public class MedicalRecordController(IMedicalRecordService service) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> Create(CreateMedicalRecordDto dto)
    {
        var record = await service.CreateAsync(dto, User.ToContext());
        return CreatedAtAction(nameof(GetById), new { id = record.MedicalRecordId }, record);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> Update(int id, UpdateMedicalRecordDto dto) =>
        Ok(await service.UpdateAsync(id, dto, User.ToContext()));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id) =>
        Ok(await service.GetByIdAsync(id, User.ToContext()));

    // ---- Patient medical history ----

    [HttpGet("my-history")]
    [Authorize(Roles = Roles.Patient)]
    public async Task<IActionResult> MyHistory() =>
        Ok(await service.GetMyHistoryAsync(User.ToContext()));

    [HttpGet("patient/{patientId:int}/history")]
    public async Task<IActionResult> PatientHistory(int patientId) =>
        Ok(await service.GetPatientHistoryAsync(patientId, User.ToContext()));

    // ---- Follow-up management ----

    [HttpPut("{id:int}/follow-up")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> SetFollowUp(int id, FollowUpDto dto) =>
        Ok(await service.SetFollowUpAsync(id, dto, User.ToContext()));

    [HttpGet("follow-ups")]
    public async Task<IActionResult> UpcomingFollowUps() =>
        Ok(await service.GetUpcomingFollowUpsAsync(User.ToContext()));

    // ---- Documents ----

    [HttpPost("{id:int}/documents")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> UploadDocument(int id, [FromForm] UploadMedicalDocumentDto dto) =>
        Ok(await service.UploadDocumentAsync(id, dto, User.ToContext()));

    [HttpGet("documents/{documentId:int}/download")]
    public async Task<IActionResult> DownloadDocument(int documentId)
    {
        var (content, contentType, fileName) = await service.DownloadDocumentAsync(documentId, User.ToContext());
        return File(content, contentType, fileName);
    }
}

