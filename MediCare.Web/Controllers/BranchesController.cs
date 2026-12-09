using MediCare.Data.Entities;
using MediCare.Data.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize]
public class BranchesController : Controller
{
    private readonly IUnitOfWork _uow;
    public BranchesController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index()
    {
        var branches = (await _uow.Repository<Branch>().FindAsync(b => b.IsActive)).ToList();
        var specs = (await _uow.Repository<Specialization>().GetAllAsync()).ToDictionary(s => s.SpecializationId, s => s.Name);
        var links = await _uow.Repository<BranchSpecialization>().GetAllAsync();

        var model = branches.OrderBy(b => b.Name).Select(b => new BranchViewModel
        {
            Id = b.BranchId,
            Name = b.Name,
            Address = b.Address,
            Lat = b.Latitude,
            Lng = b.Longitude,
            Open = b.OpeningTime?.ToTimeSpan().TotalHours,
            Close = b.ClosingTime?.ToTimeSpan().TotalHours,
            H24 = b.Is24Hours,
            Days = b.WorkingDays,
            ClosedDays = b.ClosedDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(int.Parse).ToArray(),
            Specialties = links.Where(l => l.BranchId == b.BranchId && specs.ContainsKey(l.SpecializationId))
                .Select(l => specs[l.SpecializationId]).ToArray()
        }).ToList();

        return View(model);
    }
}