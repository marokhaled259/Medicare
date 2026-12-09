using MediCare.Services;
using MediCare.Services.DTOs;
using MediCare.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[NonController]
[Route("api/auth")]
[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService auth, IJwtTokenService jwt) : ControllerBase
{
    [HttpPost("register/patient")]
    [AllowAnonymous]
    public async Task<IActionResult> RegisterPatient(RegisterPatientDto dto) =>
        Ok(await auth.RegisterPatientAsync(dto));

    /// <summary>Doctors cannot log in until an admin approves the registration.</summary>
    [HttpPost("register/doctor")]
    [AllowAnonymous]
    public async Task<IActionResult> RegisterDoctor(RegisterDoctorDto dto) =>
        Ok(await auth.RegisterDoctorAsync(dto));

    /// <summary>
    /// Returns the user and a JWT. Send the token as "Authorization: Bearer ..." from any domain;
    /// the auth cookie is also set, which is what Swagger / same-site pages use.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginDto dto) => Ok(jwt.Create(await auth.LoginAsync(dto)));

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await auth.LogoutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me() => Ok(await auth.GetCurrentAsync(User.GetUserId()));
}
