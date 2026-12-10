using MediCare.Data.Context;
using MediCare.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
namespace MediCare.Web.Controllers;
public class BranchesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var branches = await db.Branches.AsNoTracking().Where(b => b.IsActive).Include(b => b.BranchSpecializations).ThenInclude(x => x.Specialization).OrderBy(b => b.Name).ToListAsync();
        return View(branches.Select(b => new BranchViewModel
        {
            Id = b.BranchId, Name = b.Name, Address = b.Address + ", " + b.City,
            Lat = b.Latitude, Lng = b.Longitude,
            Open = b.OpeningTime?.ToTimeSpan().TotalHours, Close = b.ClosingTime?.ToTimeSpan().TotalHours,
            H24 = b.Is24Hours, Days = b.WorkingDays,
            ClosedDays = b.ClosedDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(x => int.TryParse(x, out var n) ? n : -1).Where(n => n >= 0 && n <= 6).ToArray(),
            Specialties = b.BranchSpecializations.Where(x => x.Specialization.IsActive).Select(x => x.Specialization.Name).ToArray()
        }).ToList());
    }
}