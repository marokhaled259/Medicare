using MediCare.Services;
using MediCare.Services.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/doctors")]
public class DoctorController(IDoctorService service) : ControllerBase
{
    // ---- Browse ----

    /// <summary>Public: needed by the doctor registration form.</summary>
    [HttpGet("specializations")]
    [AllowAnonymous]
    public async Task<IActionResult> Specializations() => Ok(await service.GetSpecializationsAsync());

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] int? specializationId, [FromQuery] string? city) =>
        Ok(await service.SearchAsync(specializationId, city));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id) => Ok(await service.GetByIdAsync(id));

    // ---- My profile ----

    [HttpGet("me")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> MyProfile() => Ok(await service.GetMyProfileAsync(User.ToContext()));

    [HttpPut("me")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> UpdateMyProfile(UpdateDoctorProfileDto dto) =>
        Ok(await service.UpdateMyProfileAsync(dto, User.ToContext()));

    // ---- Admin approval ----

    [HttpGet("pending")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Pending() => Ok(await service.GetPendingAsync());

    [HttpPut("{id:int}/approve")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Approve(int id) => Ok(await service.ApproveAsync(id, User.ToContext()));

    [HttpPut("{id:int}/reject")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Reject(int id, RejectDoctorDto dto) =>
        Ok(await service.RejectAsync(id, dto.Reason, User.ToContext()));

    // ---- Schedules ----

    [HttpGet("me/schedules")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> MySchedules() => Ok(await service.GetMySchedulesAsync(User.ToContext()));

    [HttpPost("me/schedules")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> AddSchedule(ScheduleInputDto dto) =>
        Ok(await service.AddScheduleAsync(dto, User.ToContext()));

    [HttpDelete("me/schedules/{scheduleId:int}")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> DeleteSchedule(int scheduleId)
    {
        await service.DeleteScheduleAsync(scheduleId, User.ToContext());
        return NoContent();
    }

    // ---- Vacations ----

    [HttpGet("me/vacations")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> MyVacations() => Ok(await service.GetMyVacationsAsync(User.ToContext()));

    [HttpPost("me/vacations")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> AddVacation(VacationInputDto dto) =>
        Ok(await service.AddVacationAsync(dto, User.ToContext()));

    [HttpDelete("me/vacations/{vacationId:int}")]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<IActionResult> DeleteVacation(int vacationId)
    {
        await service.DeleteVacationAsync(vacationId, User.ToContext());
        return NoContent();
    }

    // ---- Certificates ----

    [HttpPost("me/certificates")]
    [Authorize(Roles = Roles.Doctor)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> UploadCertificate([FromForm] UploadCertificateDto dto) =>
        Ok(await service.UploadCertificateAsync(dto, User.ToContext()));

    [HttpGet("{id:int}/certificates")]
    public async Task<IActionResult> Certificates(int id) =>
        Ok(await service.GetCertificatesAsync(id, User.ToContext()));

    [HttpPut("certificates/{certificateId:int}/verify")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> VerifyCertificate(int certificateId) =>
        Ok(await service.VerifyCertificateAsync(certificateId, User.ToContext()));

    [HttpGet("certificates/{certificateId:int}/download")]
    public async Task<IActionResult> DownloadCertificate(int certificateId)
    {
        var (content, contentType, fileName) = await service.DownloadCertificateAsync(certificateId, User.ToContext());
        return File(content, contentType, fileName);
    }
}
