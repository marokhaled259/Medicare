using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace MediCare.Web.Controllers;

[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class BranchAdminController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await db.Branches.AsNoTracking().OrderBy(x => x.Name).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Edit(int id = 0)
    {
        await LoadSpecs();
        if (id == 0) return View(new BranchEditModel());
        var b = await db.Branches.AsNoTracking().Include(x => x.BranchSpecializations).SingleOrDefaultAsync(x => x.BranchId == id);
        if (b == null) return NotFound();
        return View(new BranchEditModel {
            BranchId = b.BranchId, Name = b.Name, Address = b.Address, City = b.City, Latitude = b.Latitude, Longitude = b.Longitude,
            OpeningTime = b.OpeningTime, ClosingTime = b.ClosingTime, Is24Hours = b.Is24Hours, PhoneNumber = b.PhoneNumber, IsActive = b.IsActive,
            ClosedDayNumbers = b.ClosedDays.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => int.TryParse(x,out var n) ? n : -1).Where(n => n >= 0 && n <= 6).ToArray(),
            SpecializationIds = b.BranchSpecializations.Select(x => x.SpecializationId).ToArray()
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(BranchEditModel model)
    {
        if (model.BranchId < 0) return BadRequest();
        var days = (model.ClosedDayNumbers ?? []).Distinct().OrderBy(x => x).ToArray();
        var specIds = (model.SpecializationIds ?? []).Distinct().ToArray();
        if (days.Any(x => x < 0 || x > 6) || days.Length == 7) ModelState.AddModelError("", "Choose valid working days.");
        if (!model.Is24Hours && (model.OpeningTime == null || model.ClosingTime == null || model.OpeningTime >= model.ClosingTime)) ModelState.AddModelError("", "Choose opening and closing times within the same day.");
        if (model.Latitude is double lat && !double.IsFinite(lat) || model.Longitude is double lng && !double.IsFinite(lng)) ModelState.AddModelError("", "Invalid coordinates.");
        if (await db.Specializations.CountAsync(x => specIds.Contains(x.SpecializationId) && x.IsActive) != specIds.Length) ModelState.AddModelError("", "Select active specializations only.");
        if (!ModelState.IsValid) { await LoadSpecs(); return View(model); }
        var name = model.Name.Trim();
        if (await db.Branches.AnyAsync(x => x.Name == name && x.BranchId != model.BranchId)) { ModelState.AddModelError("Name", "Branch name is already in use."); await LoadSpecs(); return View(model); }
        Branch b;
        if (model.BranchId == 0) { b = new Branch(); db.Branches.Add(b); }
        else
        {
            var existing = await db.Branches.Include(x => x.BranchSpecializations).SingleOrDefaultAsync(x => x.BranchId == model.BranchId);
            if (existing == null) return NotFound();
            b = existing;
        }
        b.Name = name; b.Address = model.Address.Trim(); b.City = model.City.Trim();
        b.Latitude = model.Latitude!.Value; b.Longitude = model.Longitude!.Value;
        b.Is24Hours = model.Is24Hours; b.OpeningTime = model.Is24Hours ? null : model.OpeningTime; b.ClosingTime = model.Is24Hours ? null : model.ClosingTime;
        b.PhoneNumber = model.PhoneNumber?.Trim(); b.IsActive = model.IsActive; b.UpdatedAt = DateTime.UtcNow;
        b.ClosedDays = string.Join(",", days);
        b.WorkingDays = days.Length == 0 ? "Daily" : string.Join(", ", Enumerable.Range(0,7).Except(days).Select(n => ((DayOfWeek)n).ToString()[..3]));
        foreach(var link in b.BranchSpecializations.Where(x => !specIds.Contains(x.SpecializationId)).ToList()) { b.BranchSpecializations.Remove(link); db.BranchSpecializations.Remove(link); }
        foreach(var sid in specIds.Where(x => !b.BranchSpecializations.Any(l => l.SpecializationId == x))) b.BranchSpecializations.Add(new BranchSpecialization { SpecializationId = sid });
        try { await db.SaveChangesAsync(); }
        catch(DbUpdateException) { ModelState.AddModelError("", "Unable to save branch. Check the branch name and data."); await LoadSpecs(); return View(model); }
        TempData["Success"] = "Branch saved.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadSpecs() => ViewBag.Specs = await db.Specializations.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
}