using MediCare.Data.Entities;
using MediCare.Data.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly IUnitOfWork _uow;
    public HomeController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index()
    {
        if (User.IsInRole("Doctor")) return RedirectToAction("Dashboard", "Doctor");
        if (User.IsInRole("Admin")) return RedirectToAction("Index", "Admin");

        var specs = await _uow.Repository<Specialization>().FindAsync(s => s.IsActive);
        var doctors = await DoctorsController.LoadCards(_uow, d => d.IsActive);

        return View(new HomeViewModel
        {
            Specializations = specs.OrderBy(s => s.Name)
                .Select(s => new SpecializationChipViewModel { Id = s.SpecializationId, Name = s.Name }).ToList(),
            Doctors = doctors.OrderBy(d => d.Id).Take(6).ToList(),
        });
    }
}