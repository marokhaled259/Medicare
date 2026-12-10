using MediCare.Services.Interfaces;
using MediCare.Services.DTOs.Doctors;
using MediCare.Web.ViewModels;
using MediCare.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace MediCare.Web.Controllers;

public class HomeController(IDoctorService doctors, ISpecializationService specs) : Controller
{
    public async Task<IActionResult> Index()
    {
        var s = await specs.GetAllAsync(activeOnly: true);
        var d = await doctors.SearchAsync(new DoctorSearchFilterDto { PageSize = 6 });
        return View(new HomeViewModel
        {
            Specializations = s.Data?.Select(x => new SpecializationChipViewModel { Id = x.SpecializationId, Name = x.Name }).OrderBy(x => x.Name).ToList() ?? new(),
            Doctors = d.Data?.Items.Select(DoctorsController.Card).ToList() ?? new()
        });
    }
    public IActionResult Privacy() => View();
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}