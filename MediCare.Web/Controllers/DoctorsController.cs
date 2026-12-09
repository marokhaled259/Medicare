using System.Linq.Expressions;
using MediCare.Data.Entities;
using MediCare.Data.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize]
public class DoctorsController : Controller
{
    private readonly IUnitOfWork _uow;
    public DoctorsController(IUnitOfWork uow) => _uow = uow;

    private static readonly Dictionary<string, string[]> SymptomMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Cardiology"] = new[] { "chest", "heart", "palpitation", "pressure" },
        ["Dermatology"] = new[] { "skin", "rash", "acne", "itch" },
        ["Pediatrics"] = new[] { "child", "baby", "kid", "fever" },
        ["Orthopedics"] = new[] { "bone", "knee", "back", "joint", "fracture" },
        ["Neurology"] = new[] { "head", "migraine", "dizz", "seizure" },
        ["Dentistry"] = new[] { "tooth", "teeth", "gum", "dental" },
    };

    public async Task<IActionResult> Index(string? q, string? specialty)
    {
        IEnumerable<DoctorCardViewModel> result = await LoadCards(_uow, d => d.IsActive);

        if (!string.IsNullOrWhiteSpace(specialty))
            result = result.Where(d => Same(d.Specialization, specialty.Trim()));

        var t = q?.Trim();
        if (!string.IsNullOrEmpty(t))
            result = result.Where(d => Has(d.FullName, t) || Has(d.Specialization, t) || Has(d.City, t) || MatchesSymptom(d.Specialization, t));

        return View(new DoctorListViewModel
        {
            Query = t,
            Specialty = specialty?.Trim(),
            Doctors = result.OrderBy(d => d.FullName).ToList(),
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var doctor = await _uow.Repository<Doctor>().GetByIdAsync(id);
        if (doctor == null || !doctor.IsActive) return NotFound();
        var card = (await LoadCards(_uow, d => d.DoctorId == id)).First();
        return View(new DoctorDetailsViewModel
        {
            Id = card.Id,
            FullName = card.FullName,
            Specialization = card.Specialization,
            City = card.City,
            ClinicAddress = doctor.ClinicAddress,
        });
    }

    internal static async Task<List<DoctorCardViewModel>> LoadCards(IUnitOfWork uow, Expression<Func<Doctor, bool>> filter)
    {
        var doctors = (await uow.Repository<Doctor>().FindAsync(filter)).ToList();
        var ids = doctors.Select(d => d.UserId).ToList();
        var users = (await uow.Repository<ApplicationUser>().FindAsync(u => ids.Contains(u.Id))).ToDictionary(u => u.Id);
        var specs = (await uow.Repository<Specialization>().GetAllAsync()).ToDictionary(s => s.SpecializationId);

        return doctors.Select(d => new DoctorCardViewModel
        {
            Id = d.DoctorId,
            FullName = users.TryGetValue(d.UserId, out var u) ? u.FullName ?? "Doctor" : "Doctor",
            Specialization = specs.TryGetValue(d.SpecializationId, out var s) ? s.Name : "",
            City = d.City ?? "",
        }).ToList();
    }

    private static bool Has(string? source, string term) => source?.Contains(term, StringComparison.OrdinalIgnoreCase) == true;
    private static bool Same(string? a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static bool MatchesSymptom(string specialtyName, string term) =>
        SymptomMap.TryGetValue(specialtyName, out var words)
        && words.Any(w => term.Contains(w, StringComparison.OrdinalIgnoreCase) || (term.Length >= 3 && w.Contains(term, StringComparison.OrdinalIgnoreCase)));
}
