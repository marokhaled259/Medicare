using MediCare.Services;
using MediCare.Services.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[ApiController]
[Authorize(Roles = Roles.Patient)]
[Route("api/patients")]
public class PatientController(IPatientService service) : ControllerBase
{
    [HttpGet("me")]
    public async Task<IActionResult> MyProfile() => Ok(await service.GetMyProfileAsync(User.ToContext()));

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMyProfile(PatientProfileDto dto) =>
        Ok(await service.UpdateMyProfileAsync(dto, User.ToContext()));
}
