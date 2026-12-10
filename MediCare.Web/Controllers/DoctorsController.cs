using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.Interfaces;
using MediCare.Services.DTOs.Doctors;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

public class DoctorsController(IDoctorService doctors, ISpecializationService specs, UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index(string? q, string? specialty, int page = 1)
    {
        if (page < 1 || page > 10000) return BadRequest();
        int? specId = null;
        if (!string.IsNullOrWhiteSpace(specialty))
        {
            var s = await specs.GetAllAsync(activeOnly: true);
            specId = s.Data?.FirstOrDefault(x => string.Equals(x.Name, specialty.Trim(), StringComparison.OrdinalIgnoreCase))?.SpecializationId;
            if (!specId.HasValue) return View(new DoctorListViewModel { Query = q, Specialty = specialty });
        }
        var result = await doctors.SearchAsync(new DoctorSearchFilterDto { SearchTerm = q, SpecializationId = specId, PageNumber = page, PageSize = 24 });
        return View(new DoctorListViewModel { Query = q, Specialty = specialty, PageNumber = page, HasNextPage = result.Data?.HasNextPage == true, Doctors = result.Data?.Items.Select(Card).ToList() ?? new() });
    }
    public async Task<IActionResult> Details(int id)
    {
        var result = await doctors.GetByIdAsync(id);
        var d = result.Data;
        if (!result.IsSuccess || d == null || !d.IsActive || d.ApprovalStatus != DoctorApprovalStatus.Approved || (await users.FindByIdAsync(d.UserId))?.IsActive != true) return NotFound();
        return View(new DoctorDetailsViewModel { Id = d.DoctorId, FullName = d.FullName, Specialization = d.SpecializationName, City = d.City, ClinicAddress = d.ClinicAddress });
    }
    internal static DoctorCardViewModel Card(DoctorDto d) => new() { Id = d.DoctorId, FullName = d.FullName, Specialization = d.SpecializationName, City = d.City };
}