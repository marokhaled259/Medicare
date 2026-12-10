using System.ComponentModel.DataAnnotations;
using MediCare.Data.Entities;
using MediCare.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MediCare.Web.Controllers;

[ApiController, Route("api/security")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SecurityController(IAntiforgery antiforgery, UserManager<ApplicationUser> users,
    ISmsService sms) : ControllerBase
{
    [HttpGet("csrf"), AllowAnonymous]
    public IActionResult Csrf() => Ok(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken,
        headerName = "RequestVerificationToken" });

    [HttpPost("phone/send"), Authorize, EnableRateLimiting("phone-verification")]
    public async Task<IActionResult> SendPhoneCode()
    {
        var user = await users.GetUserAsync(User);
        if (user == null || !user.IsActive) return Unauthorized();
        if (string.IsNullOrWhiteSpace(user.PhoneNumber) || !System.Text.RegularExpressions.Regex.IsMatch(user.PhoneNumber, @"^\+[1-9]\d{7,14}$"))
            return BadRequest(new { message = "Use an international phone number (E.164), e.g. +20 followed by your number without the initial zero." });
        if (user.PhoneNumberConfirmed) return Ok(new { message = "Phone number already verified." });
        var token = await users.GenerateChangePhoneNumberTokenAsync(user, user.PhoneNumber);
        var result = await sms.SendAsync(user.PhoneNumber, $"MediCare verification code: {token}. Do not share it.");
        if (!result.Success) return StatusCode(503, new { message = "SMS service unavailable." });
        return Ok(new { message = "Verification code sent." });
    }
    public sealed class PhoneCodeDto { [Required, RegularExpression(@"^[0-9]{6}$")] public string Code { get; set; } = string.Empty; }
    [HttpPost("phone/verify"), Authorize, EnableRateLimiting("phone-verification")]
    public async Task<IActionResult> VerifyPhone(PhoneCodeDto dto)
    {
        var user = await users.GetUserAsync(User);
        if (user == null || !user.IsActive) return Unauthorized();
        if (string.IsNullOrWhiteSpace(user.PhoneNumber)) return BadRequest(new { message = "Set your phone number first." });
        if (user.PhoneNumberConfirmed) return Ok(new { message = "Phone already verified." });
        var result = await users.ChangePhoneNumberAsync(user, user.PhoneNumber, dto.Code);
        return result.Succeeded ? Ok(new { message = "Phone verified." }) : BadRequest(new { message = "Invalid or expired code." });
    }
}
