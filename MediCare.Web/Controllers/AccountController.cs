using System.Security.Claims;
using MediCare.Data.Entities;
using MediCare.Data.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.Controllers;

public class AccountController : Controller
{
    public const string FullNameClaim = "FullName";
    private const bool RequireDoctorApproval = true;
    private const string AdminRole = "Admin";

    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly IUnitOfWork _uow;

    public AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, IUnitOfWork uow)
        => (_users, _signIn, _uow) = (users, signIn, uow);

    private IActionResult RedirectByRole(bool isAdmin, bool isDoctor) =>
        isAdmin ? RedirectToAction("Index", "Admin")
        : isDoctor ? RedirectToAction("Dashboard", "Doctor")
        : RedirectToAction("Index", "Home");

    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectByRole(User.IsInRole(AdminRole), User.IsInRole(RegisterViewModel.DoctorRole));
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = await _users.FindByEmailAsync(vm.Email);
        var check = user is null ? null : await _signIn.CheckPasswordSignInAsync(user, vm.Password, lockoutOnFailure: true);
        if (user is null || check is null || !check.Succeeded)
        {
            ModelState.AddModelError("", check?.IsLockedOut == true
                ? "Too many failed attempts. Try again in a few minutes."
                : "Incorrect email or password.");
            return View(vm);
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError("", "Your account has been deactivated. Please contact the clinic.");
            return View(vm);
        }

        var isAdmin = await _users.IsInRoleAsync(user, AdminRole);
        var isDoctor = await _users.IsInRoleAsync(user, RegisterViewModel.DoctorRole);
        if (isDoctor && RequireDoctorApproval)
        {
            var doctor = await _uow.Repository<Doctor>().FirstOrDefaultAsync(d => d.UserId == user.Id);
            if (doctor is null || !doctor.IsActive)
            {
                var msg = doctor is null ? "Your doctor account is waiting for admin approval."
                    : !string.IsNullOrWhiteSpace(doctor.RejectionReason) ? "Your doctor application was rejected: " + doctor.RejectionReason
                    : doctor.ApprovedAt != null ? "Your doctor account is suspended. Please contact the clinic."
                    : "Your doctor account is waiting for admin approval.";
                ModelState.AddModelError("", msg);
                return View(vm);
            }
        }

        await EnsureFullNameClaim(user);
        await _signIn.SignInAsync(user, vm.RememberMe);

        if (isAdmin) return RedirectToAction("Index", "Admin");

        var hasReturn = !string.IsNullOrEmpty(vm.ReturnUrl) && vm.ReturnUrl != "/" && Url.IsLocalUrl(vm.ReturnUrl);
        if (hasReturn) return LocalRedirect(vm.ReturnUrl!);

        return RedirectByRole(isAdmin, isDoctor);
    }

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Register(string? role = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectByRole(User.IsInRole(AdminRole), User.IsInRole(RegisterViewModel.DoctorRole));
        var vm = new RegisterViewModel { Role = role == RegisterViewModel.DoctorRole ? RegisterViewModel.DoctorRole : RegisterViewModel.PatientRole };
        await FillSpecializations(vm);
        return View(vm);
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel vm)
    {
        if (ModelState.IsValid && vm.Role == RegisterViewModel.DoctorRole)
        {
            var spec = await _uow.Repository<Specialization>().FirstOrDefaultAsync(s => s.SpecializationId == vm.SpecializationId && s.IsActive);
            if (spec is null) ModelState.AddModelError(nameof(vm.SpecializationId), "Choose a specialty from the list.");
        }
        if (!ModelState.IsValid) { await FillSpecializations(vm); return View(vm); }

        var user = new ApplicationUser { UserName = vm.Email, Email = vm.Email, FullName = vm.FullName.Trim(), IsActive = true };
        if (!string.IsNullOrWhiteSpace(vm.LicenseNumber) &&
    await _uow.Repository<Doctor>().AnyAsync(d => d.LicenseNumber == vm.LicenseNumber.Trim()))
        {
            ModelState.AddModelError(nameof(vm.LicenseNumber), "This license number is already registered.");
            await FillSpecializations(vm);
            return View(vm);
        }
        var created = await _users.CreateAsync(user, vm.Password);
        if (!created.Succeeded)
        {
            foreach (var e in created.Errors) ModelState.AddModelError("", e.Description);
            await FillSpecializations(vm);
            return View(vm);
        }

        try
        {
            await _users.AddToRoleAsync(user, vm.Role);
            await _users.AddClaimAsync(user, new Claim(FullNameClaim, user.FullName));

            if (vm.Role == RegisterViewModel.PatientRole)
            {
                await _uow.Repository<Patient>().AddAsync(new Patient
                {
                    UserId = user.Id,
                    DateOfBirth = DateOnly.FromDateTime(vm.DateOfBirth!.Value),
                });
            }
            else
            {
                await _uow.Repository<Doctor>().AddAsync(new Doctor
                {
                    UserId = user.Id,
                    SpecializationId = vm.SpecializationId!.Value,
                    LicenseNumber = vm.LicenseNumber!.Trim(),
                    City = vm.City?.Trim() ?? "",
                    IsActive = !RequireDoctorApproval,
                });
            }
            await _uow.SaveChangesAsync();
        }

        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("REGISTER ERROR: " + (ex.InnerException?.Message ?? ex.Message));
            await _users.DeleteAsync(user);
            ModelState.AddModelError("", "We couldn’t create your account. Please try again.");
            await FillSpecializations(vm);
            return View(vm);
        }

        TempData["Info"] = vm.Role == RegisterViewModel.DoctorRole
            ? "Account created. You can sign in once an admin approves your doctor account."
            : "Account created. Please sign in.";
        return RedirectToAction(nameof(Login));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private async Task FillSpecializations(RegisterViewModel vm)
    {
        var specs = await _uow.Repository<Specialization>().FindAsync(s => s.IsActive);
        vm.Specializations = specs.OrderBy(s => s.Name).Select(s => new SelectListItem(s.Name, s.SpecializationId.ToString(), s.SpecializationId == vm.SpecializationId));
    }

    private async Task EnsureFullNameClaim(ApplicationUser user)
    {
        var claims = await _users.GetClaimsAsync(user);
        if (!claims.Any(c => c.Type == FullNameClaim))
            await _users.AddClaimAsync(user, new Claim(FullNameClaim, user.FullName ?? user.UserName ?? ""));
    }
}