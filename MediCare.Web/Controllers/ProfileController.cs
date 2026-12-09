using System.Security.Claims;
using MediCare.Data.Entities;
using MediCare.Data.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly IUnitOfWork _uow;
    public ProfileController(IUnitOfWork uow) => _uow = uow;

    private async Task<(ApplicationUser? User, Patient? Patient)> Load()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = await _uow.Repository<ApplicationUser>().FirstOrDefaultAsync(u => u.Id == userId);
        var patient = await _uow.Repository<Patient>().FirstOrDefaultAsync(p => p.UserId == userId);
        return (user, patient);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var (user, patient) = await Load();
        if (user == null || patient == null) return NotFound();

        return View(new ProfileViewModel
        {
            FullName = user.FullName,
            Email = user.Email ?? "",
            PhoneNumber = user.PhoneNumber,
            DateOfBirth = patient.DateOfBirth,
            Gender = patient.Gender,
            Address = patient.Address,
            City = patient.City,
            BloodType = patient.BloodType,
            Allergies = patient.Allergies,
            ChronicDiseases = patient.ChronicDiseases,
            MedicalHistory = patient.MedicalHistory,
            EmergencyContactName = patient.EmergencyContactName,
            EmergencyContactPhone = patient.EmergencyContactPhone
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ProfileViewModel model)
    {
        var (user, patient) = await Load();
        if (user == null || patient == null) return NotFound();

        model.Email = user.Email ?? "";
        if (!ModelState.IsValid) return View(model);

        user.FullName = model.FullName.Trim();
        user.PhoneNumber = model.PhoneNumber;

        patient.DateOfBirth = model.DateOfBirth;
        patient.Gender = model.Gender;
        patient.Address = model.Address;
        patient.City = model.City;
        patient.BloodType = model.BloodType;
        patient.Allergies = model.Allergies;
        patient.ChronicDiseases = model.ChronicDiseases;
        patient.MedicalHistory = model.MedicalHistory;
        patient.EmergencyContactName = model.EmergencyContactName;
        patient.EmergencyContactPhone = model.EmergencyContactPhone;
        patient.UpdatedAt = DateTime.UtcNow;

        await _uow.SaveChangesAsync();
        TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Index));
    }
}