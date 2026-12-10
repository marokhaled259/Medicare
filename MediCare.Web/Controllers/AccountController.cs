using MediCare.Services.DTOs.Auth;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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