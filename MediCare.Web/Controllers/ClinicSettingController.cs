using MediCare.Services;
using MediCare.Services.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/clinic-settings")]
public class ClinicSettingController(IClinicSettingService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await service.GetAsync());

    [HttpPut]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Update(ClinicSettingDto dto) => Ok(await service.UpdateAsync(dto, User.ToContext()));
}
