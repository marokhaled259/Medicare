using System.Diagnostics;
using MediCare.Data.Context;
using MediCare.Services.DTOs.Doctors;
using MediCare.Services.Interfaces;
using MediCare.Web.Models;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Controllers;

public class HomeController(
    IDoctorService doctors,
    ISpecializationService specs,
    ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var s = await specs.GetAllAsync(activeOnly: true);
        var d = await doctors.SearchAsync(new DoctorSearchFilterDto { PageSize = 6 });
        var clinic = await db.ClinicSettings.AsNoTracking()
            .Select(c => new { c.Currency, c.AllowOnlineAppointments })
            .FirstOrDefaultAsync();
        var branchCount = await db.Branches.AsNoTracking().CountAsync(b => b.IsActive);
        var currency = string.IsNullOrWhiteSpace(clinic?.Currency) ? "EGP" : clinic.Currency;

        var specChips = s.Data?
            .Select(x => new SpecializationChipViewModel { Id = x.SpecializationId, Name = x.Name })
            .OrderBy(x => x.Name)
            .ToList() ?? new();

        return View(new HomeViewModel
        {
            TotalDoctors = d.Data?.TotalCount ?? 0,
            TotalSpecialties = specChips.Count,
            TotalBranches = branchCount,
            AllowOnlineAppointments = clinic?.AllowOnlineAppointments ?? true,
            Specializations = specChips,
            Doctors = d.Data?.Items.Select(x => DoctorsController.Card(x, currency)).ToList() ?? new()
        });
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
