using System.Security.Claims;
using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.DTOs.Auth;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;
        private readonly ISpecializationService _specializationService;

        public AccountController(
            IAuthService authService,
            ISpecializationService specializationService)
        {
            _authService = authService;
            _specializationService = specializationService;
        }

        // ========================
        // Register Patient
        // ========================

        [HttpGet]
        public IActionResult RegisterPatient()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("account-mail")]        public async Task<IActionResult> RegisterPatient(RegisterPatientDto dto)
        {
            if (!ModelState.IsValid)
                return View(dto);

            var result = await _authService.RegisterPatientAsync(dto);
            if (!result.IsSuccess)
            {
                AddErrorsToModelState(result.Message, result.Errors);
                return View(dto);
            }

            await HttpContext.RequestServices.GetRequiredService<MediCare.Web.Security.AccountEmailLinks>().SendConfirmationAsync(dto.Email);
            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Login));
        }

        // ========================
        // Register Doctor
        // ========================

        [HttpGet]
        public async Task<IActionResult> RegisterDoctor()
        {
            await LoadActiveSpecializationsAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("account-mail")]        public async Task<IActionResult> RegisterDoctor(RegisterDoctorDto dto)
        {
            if (!ModelState.IsValid)
            {
                await LoadActiveSpecializationsAsync();
                return View(dto);
            }

            var result = await _authService.RegisterDoctorAsync(dto);
            if (!result.IsSuccess)
            {
                AddErrorsToModelState(result.Message, result.Errors);
                await LoadActiveSpecializationsAsync();
                return View(dto);
            }

            await HttpContext.RequestServices.GetRequiredService<MediCare.Web.Security.AccountEmailLinks>().SendConfirmationAsync(dto.Email);
            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Login));
        }

        // ========================
        // Login & Logout
        // ========================

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("account-mail")]        public async Task<IActionResult> Login(LoginDto dto, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid)
                return View(dto);

            var result = await _authService.LoginAsync(dto);
            if (!result.IsSuccess)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(dto);
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);


            if (result.Data == "Admin") return RedirectToAction("Index", "Admin");
            if (result.Data == "Doctor") return RedirectToAction("Dashboard", "Doctor");
            return RedirectToAction("Index", "Home");
        }

        // ========================
        // External Login (Google)
        // ========================

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExternalLogin(string provider, string? returnUrl = null)
        {
            if (!string.Equals(provider, "Google", StringComparison.Ordinal))
            {
                TempData["Error"] = "Unsupported sign-in provider.";
                return RedirectToAction(nameof(Login), new { returnUrl });
            }

            var schemes = HttpContext.RequestServices.GetRequiredService<IAuthenticationSchemeProvider>();
            if (await schemes.GetSchemeAsync(provider) == null)
            {
                TempData["Error"] = "Google sign-in is not configured.";
                return RedirectToAction(nameof(Login), new { returnUrl });
            }

            var signInManager = HttpContext.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>();
            var redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Account", new { returnUrl });
            var properties = signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
            return Challenge(properties, provider);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
        {
            if (!string.IsNullOrEmpty(remoteError))
            {
                TempData["Error"] = "Google sign-in was cancelled or failed.";
                return RedirectToAction(nameof(Login), new { returnUrl });
            }

            var signInManager = HttpContext.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>();
            var userManager = HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
            var db = HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();

            var info = await signInManager.GetExternalLoginInfoAsync();
            if (info == null)
            {
                TempData["Error"] = "Could not retrieve Google account information. Please try again.";
                return RedirectToAction(nameof(Login), new { returnUrl });
            }

            var email = info.Principal.FindFirstValue(ClaimTypes.Email)?.Trim();
            var fullName = info.Principal.FindFirstValue(ClaimTypes.Name)?.Trim();
            var isNewPatient = false;

            var user = await userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
            if (user == null)
            {
                if (string.IsNullOrWhiteSpace(email))
                {
                    await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
                    TempData["Error"] = "Your Google account did not share an email address.";
                    return RedirectToAction(nameof(Login), new { returnUrl });
                }

                user = await userManager.FindByEmailAsync(email);
                if (user != null)
                {
                    if (!user.IsActive)
                    {
                        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
                        TempData["Error"] = "Your account is inactive or pending approval.";
                        return RedirectToAction(nameof(Login), new { returnUrl });
                    }

                    if (await userManager.IsInRoleAsync(user, "Doctor"))
                    {
                        var docActive = await db.Doctors.AsNoTracking()
                            .AnyAsync(d => d.UserId == user.Id && d.IsActive && d.ApprovalStatus == DoctorApprovalStatus.Approved);
                        if (!docActive)
                        {
                            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
                            TempData["Error"] = "Your doctor account is pending approval.";
                            return RedirectToAction(nameof(Login), new { returnUrl });
                        }
                    }

                    var linkResult = await userManager.AddLoginAsync(user, info);
                    if (!linkResult.Succeeded)
                    {
                        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
                        TempData["Error"] = "Could not link your Google account. Please sign in with email and password.";
                        return RedirectToAction(nameof(Login), new { returnUrl });
                    }

                    if (!user.EmailConfirmed)
                    {
                        user.EmailConfirmed = true;
                        await userManager.UpdateAsync(user);
                    }
                }
                else
                {
                    var safeName = string.IsNullOrWhiteSpace(fullName) ? email.Split('@')[0] : fullName;
                    if (safeName.Length > 100) safeName = safeName[..100];

                    user = new ApplicationUser
                    {
                        UserName = email,
                        Email = email,
                        FullName = safeName,
                        EmailConfirmed = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow,
                        NotificationPreference = new NotificationPreference
                        {
                            EnableInApp = true,
                            EnableEmail = true,
                            EnableSMS = false
                        }
                    };

                    var createResult = await userManager.CreateAsync(user);
                    if (!createResult.Succeeded)
                    {
                        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
                        TempData["Error"] = "Could not create your account with Google.";
                        return RedirectToAction(nameof(Login), new { returnUrl });
                    }

                    await userManager.AddToRoleAsync(user, "Patient");
                    await userManager.AddLoginAsync(user, info);

                    db.Patients.Add(new Patient
                    {
                        UserId = user.Id,
                        DateOfBirth = new DateOnly(2000, 1, 1),
                        Gender = "Not specified",
                        CreatedAt = DateTime.UtcNow
                    });
                    await db.SaveChangesAsync();
                    isNewPatient = true;
                }
            }
            else
            {
                if (!user.IsActive)
                {
                    await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
                    TempData["Error"] = "Your account is inactive or pending approval.";
                    return RedirectToAction(nameof(Login), new { returnUrl });
                }

                if (await userManager.IsInRoleAsync(user, "Doctor"))
                {
                    var docActive = await db.Doctors.AsNoTracking()
                        .AnyAsync(d => d.UserId == user.Id && d.IsActive && d.ApprovalStatus == DoctorApprovalStatus.Approved);
                    if (!docActive)
                    {
                        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
                        TempData["Error"] = "Your doctor account is pending approval.";
                        return RedirectToAction(nameof(Login), new { returnUrl });
                    }
                }
            }

            await signInManager.SignInAsync(user, isPersistent: false);
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            if (isNewPatient)
            {
                TempData["Success"] = "Welcome to MediCare! Please complete your phone number, date of birth, and gender.";
                return RedirectToAction("Profile", "Patient");
            }

            var roles = await userManager.GetRolesAsync(user);
            if (roles.Contains("Admin")) return RedirectToAction("Index", "Admin");
            if (roles.Contains("Doctor")) return RedirectToAction("Dashboard", "Doctor");
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _authService.LogoutAsync();
            return RedirectToAction("Index", "Home");
        }

        // ========================
        // Email Confirmation
        // ========================

        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
                return RedirectToAction("Index", "Home");

            var result = await _authService.ConfirmEmailAsync(userId, token);
            TempData[result.IsSuccess ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Login));
        }

        // ========================
        // Forgot & Reset Password
        // ========================

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("account-mail")]        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
        {
            if (!ModelState.IsValid)
                return View(dto);

            var result = await _authService.GeneratePasswordResetTokenAsync(dto);

            if (result.IsSuccess) await HttpContext.RequestServices.GetRequiredService<MediCare.Web.Security.AccountEmailLinks>().SendPasswordResetAsync(dto.Email, result.Data);
            TempData["Success"] = "If your email is registered, a password reset link has been sent.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult ResetPassword(string email, string token)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
                return RedirectToAction(nameof(Login));

            var dto = new ResetPasswordDto { Email = email, Token = token };
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("account-mail")]        public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
        {
            if (!ModelState.IsValid)
                return View(dto);

            var result = await _authService.ResetPasswordAsync(dto);
            if (!result.IsSuccess)
            {
                AddErrorsToModelState(result.Message, result.Errors);
                return View(dto);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Login));
        }

        // ========================
        // Access Denied
        // ========================

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // ========================
        // Helpers
        // ========================

        private async Task LoadActiveSpecializationsAsync()
        {
            var result = await _specializationService.GetAllAsync(activeOnly: true);
            ViewBag.Specializations = result.Data;
        }

        private void AddErrorsToModelState(string message, IReadOnlyList<string> errors)
        {
            if (errors.Any())
            {
                foreach (var error in errors)
                    ModelState.AddModelError(string.Empty, error);
            }
            else
            {
                ModelState.AddModelError(string.Empty, message);
            }
        }
    }
}