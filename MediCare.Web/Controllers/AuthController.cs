using MediCare.Data.Entities;
using MediCare.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using AuthDtos = MediCare.Services.DTOs.Auth;
using CoreAuth = MediCare.Services.Interfaces.IAuthService;

namespace MediCare.Web.Controllers;

// Same-origin JSON API using the SAME ASP.NET Identity cookie as AccountController.
// No second database, JWT or parallel authentication service.
[ApiController]
[Route("api/auth")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(CoreAuth auth, AccountEmailLinks links,
    UserManager<ApplicationUser> users) : ControllerBase
{
    [HttpPost("register/patient"), AllowAnonymous, EnableRateLimiting("account-mail")]
    public async Task<IActionResult> RegisterPatient(AuthDtos.RegisterPatientDto dto)
    {
        var result = await auth.RegisterPatientAsync(dto);
        if (!result.IsSuccess) return BadRequest(new { message = result.Message, errors = result.Errors });
        await links.SendConfirmationAsync(dto.Email);
        return Ok(new { message = result.Message });
    }
    [HttpPost("register/doctor"), AllowAnonymous, EnableRateLimiting("account-mail")]
    public async Task<IActionResult> RegisterDoctor(AuthDtos.RegisterDoctorDto dto)
    {
        var result = await auth.RegisterDoctorAsync(dto);
        if (!result.IsSuccess) return BadRequest(new { message = result.Message, errors = result.Errors });
        await links.SendConfirmationAsync(dto.Email);
        return Ok(new { message = result.Message });
    }
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("account-mail")]
    public async Task<IActionResult> Login(AuthDtos.LoginDto dto)
    {
        var result = await auth.LoginAsync(dto);
        return result.IsSuccess ? Ok(new { role = result.Data, message = result.Message }) :
            Unauthorized(new { message = "Login failed. Check your credentials or account status." });
    }
    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout() { await auth.LogoutAsync(); return NoContent(); }
    [HttpGet("me"), Authorize]
    public async Task<IActionResult> Me()
    {
        var user = await users.GetUserAsync(User);
        if (user == null || !user.IsActive) return Unauthorized();
        return Ok(new { userId = user.Id, user.FullName, user.Email, roles = await users.GetRolesAsync(user) });
    }
    [HttpPost("forgot-password"), AllowAnonymous, EnableRateLimiting("account-mail")]
    public async Task<IActionResult> ForgotPassword(AuthDtos.ForgotPasswordDto dto)
    {
        var result = await auth.GeneratePasswordResetTokenAsync(dto);
        if (result.IsSuccess) await links.SendPasswordResetAsync(dto.Email, result.Data);
        return Ok(new { message = "If eligible, a password reset email will be sent." });
    }
    [HttpPost("reset-password"), AllowAnonymous, EnableRateLimiting("account-mail")]
    public async Task<IActionResult> ResetPassword(AuthDtos.ResetPasswordDto dto)
    {
        var result = await auth.ResetPasswordAsync(dto);
        return result.IsSuccess ? Ok(new { message = result.Message }) : BadRequest(new { message = result.Message, errors = result.Errors });
    }
    public sealed record ConfirmEmailRequest(string UserId, string Token);
    [HttpPost("confirm-email"), AllowAnonymous, EnableRateLimiting("account-mail")]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest dto)
    {
        var result = await auth.ConfirmEmailAsync(dto.UserId, dto.Token);
        return result.IsSuccess ? Ok(new { message = result.Message }) : BadRequest(new { message = "Invalid or expired confirmation link." });
    }
    [HttpPost("resend-confirmation"), AllowAnonymous, EnableRateLimiting("account-mail")]
    public async Task<IActionResult> ResendConfirmation(AuthDtos.ForgotPasswordDto dto)
    {
        await links.SendConfirmationAsync(dto.Email);
        return Ok(new { message = "If eligible, a confirmation email will be sent." });
    }
}
