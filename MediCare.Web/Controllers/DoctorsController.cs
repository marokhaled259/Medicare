using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.DTOs.Doctors;
using MediCare.Services.Interfaces;
using MediCare.Services.Security;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Controllers;

public class DoctorsController(
    IDoctorService doctors,
    ISpecializationService specs,
    IDoctorScheduleService schedules,
    IDoctorVacationService vacations,
    UserManager<ApplicationUser> users,
    ApplicationDbContext db) : Controller
{
    private static readonly DayOfWeek[] WeekOrder =
    [
        DayOfWeek.Saturday,
        DayOfWeek.Sunday,
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday
    ];

    public async Task<IActionResult> Index(string? q, string? specialty, string? city, int page = 1)
    {
        if (page < 1 || page > 10000) return BadRequest();
        var s = await specs.GetAllAsync(activeOnly: true);
        var activeSpecs = (s.Data ?? Enumerable.Empty<MediCare.Services.DTOs.Specializations.SpecializationDto>())
            .OrderBy(x => x.Name)
            .ToList();
        var specNames = activeSpecs.Select(x => x.Name).ToList();

        int? specId = null;
        if (!string.IsNullOrWhiteSpace(specialty))
        {
            specId = activeSpecs.FirstOrDefault(x => string.Equals(x.Name, specialty.Trim(), StringComparison.OrdinalIgnoreCase))?.SpecializationId;
            if (!specId.HasValue)
            {
                return View(new DoctorListViewModel
                {
                    Query = q,
                    Specialty = specialty,
                    City = city,
                    Specializations = specNames
                });
            }
        }
        var currency = await db.ClinicSettings.AsNoTracking().Select(c => c.Currency).FirstOrDefaultAsync() ?? "EGP";
        var result = await doctors.SearchAsync(new DoctorSearchFilterDto
        {
            SearchTerm = q,
            SpecializationId = specId,
            City = city,
            PageNumber = page,
            PageSize = 24
        });
        return View(new DoctorListViewModel
        {
            Query = q,
            Specialty = specialty,
            City = city,
            Specializations = specNames,
            PageNumber = page,
            TotalCount = result.Data?.TotalCount ?? 0,
            HasNextPage = result.Data?.HasNextPage == true,
            Doctors = result.Data?.Items.Select(d => Card(d, currency)).ToList() ?? new()
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var result = await doctors.GetByIdAsync(id);
        var d = result.Data;
        if (!result.IsSuccess || d == null || !d.IsActive || d.ApprovalStatus != DoctorApprovalStatus.Approved || (await users.FindByIdAsync(d.UserId))?.IsActive != true)
            return NotFound();

        var clinic = await db.ClinicSettings.AsNoTracking()
            .Select(c => new { c.Currency, c.AllowOnlineAppointments })
            .FirstOrDefaultAsync();

        var schedResult = await schedules.GetByDoctorIdAsync(d.DoctorId);
        var activeSchedules = (schedResult.Data ?? Enumerable.Empty<DoctorScheduleDto>())
            .Where(s => s.IsActive)
            .OrderBy(s => Array.IndexOf(WeekOrder, s.DayOfWeek))
            .ThenBy(s => s.StartTime)
            .Select(s => new DoctorScheduleItemViewModel
            {
                DayOfWeek = s.DayOfWeek,
                StartTime = s.StartTime,
                EndTime = s.EndTime
            })
            .ToList();

        var today = ClinicClock.Today;
        var vacResult = await vacations.GetByDoctorIdAsync(d.DoctorId);
        var nextVacation = (vacResult.Data ?? Enumerable.Empty<DoctorVacationDto>())
            .Where(v => v.IsActive && v.EndDate >= today && v.StartDate <= today.AddDays(14))
            .OrderBy(v => v.StartDate)
            .Select(v => new DoctorVacationNoticeViewModel
            {
                StartDate = v.StartDate,
                EndDate = v.EndDate,
                IsOngoing = v.StartDate <= today && v.EndDate >= today
            })
            .FirstOrDefault();

        var verifiedCerts = (d.Certificates ?? new List<DoctorCertificateDto>())
            .Where(c => c.IsVerified)
            .OrderByDescending(c => c.IssueDate)
            .Select(c => new DoctorCertificateSummaryViewModel
            {
                CertificateName = c.CertificateName,
                IssuingOrganization = c.IssuingOrganization,
                IssueDate = c.IssueDate
            })
            .ToList();

        return View(new DoctorDetailsViewModel
        {
            Id = d.DoctorId,
            FullName = d.FullName,
            ProfileImageUrl = d.ProfileImageUrl,
            Specialization = d.SpecializationName,
            Bio = d.Bio,
            ConsultationFee = d.ConsultationFee,
            Currency = string.IsNullOrWhiteSpace(clinic?.Currency) ? "EGP" : clinic.Currency,
            YearsOfExperience = d.YearsOfExperience,
            AppointmentDuration = d.AppointmentDuration,
            LicenseNumber = d.LicenseNumber,
            IsAvailable = d.IsAvailable,
            AllowOnlineAppointments = clinic?.AllowOnlineAppointments ?? true,
            City = d.City,
            ClinicAddress = d.ClinicAddress,
            UpcomingVacation = nextVacation,
            Schedules = activeSchedules,
            Certificates = verifiedCerts
        });
    }

    internal static DoctorCardViewModel Card(DoctorDto d) => Card(d, "EGP");

    internal static DoctorCardViewModel Card(DoctorDto d, string currency) => new()
    {
        Id = d.DoctorId,
        FullName = d.FullName,
        Specialization = d.SpecializationName,
        City = d.City,
        ProfileImageUrl = d.ProfileImageUrl,
        ConsultationFee = d.ConsultationFee,
        Currency = string.IsNullOrWhiteSpace(currency) ? "EGP" : currency,
        YearsOfExperience = d.YearsOfExperience,
        IsAvailable = d.IsAvailable
    };
}
