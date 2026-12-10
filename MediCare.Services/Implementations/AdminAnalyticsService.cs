using System.Globalization;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Interfaces;
using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Dashboard;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Implementations;

public sealed class AdminAnalyticsService(IUnitOfWork unitOfWork, UserManager<ApplicationUser> users)
{
    private async Task<bool> IsAdminAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return false;
        var user = await users.FindByIdAsync(userId);
        return user is { IsActive: true } && await users.IsInRoleAsync(user, "Admin");
    }

    private static TimeZoneInfo ClinicZone() => TimeZoneInfo.FindSystemTimeZoneById(
        OperatingSystem.IsWindows() ? "Egypt Standard Time" : "Africa/Cairo");

    private static DateOnly Today() => DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ClinicZone()));

    public async Task<ServiceResult<DashboardChartDto>> GetPopularDoctorsAsync(string userId)
    {
        if (!await IsAdminAsync(userId)) return ServiceResult<DashboardChartDto>.Failure("Access denied.");
        // Popularity = completed visits, all time. Stable tie breaking by doctor ID.
        var rows = await unitOfWork.Repository<Appointment>().Query()
            .Where(a => a.Status == AppointmentStatus.Completed)
            .GroupBy(a => new { a.DoctorId, a.Doctor.User.FullName })
            .Select(g => new { g.Key.DoctorId, g.Key.FullName, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.DoctorId).Take(10).ToListAsync();
        return ServiceResult<DashboardChartDto>.Success(new DashboardChartDto
        {
            Labels = rows.Select(x => $"{x.FullName} (#{x.DoctorId})").ToList(),
            Values = rows.Select(x => (decimal)x.Count).ToList()
        });
    }

    public async Task<ServiceResult<DashboardChartDto>> GetPatientGenderAsync(string userId)
    {
        if (!await IsAdminAsync(userId)) return ServiceResult<DashboardChartDto>.Failure("Access denied.");
        var rows = await unitOfWork.Repository<Patient>().Query()
            .GroupBy(p => p.Gender).Select(g => new { Gender = g.Key, Count = g.Count() }).ToListAsync();
        var groups = rows.GroupBy(x => string.IsNullOrWhiteSpace(x.Gender) ? "Unknown" :
            x.Gender.Trim().ToLowerInvariant() switch { "male" => "Male", "female" => "Female", _ => "Other / Unknown" })
            .Select(g => new { Label = g.Key, Count = g.Sum(x => x.Count) }).OrderBy(x => x.Label).ToList();
        return ServiceResult<DashboardChartDto>.Success(new DashboardChartDto
        {
            Labels = groups.Select(x => x.Label).ToList(),
            Values = groups.Select(x => (decimal)x.Count).ToList()
        });
    }

    public async Task<ServiceResult<DashboardChartDto>> GetPatientAgeGroupsAsync(string userId)
    {
        if (!await IsAdminAsync(userId)) return ServiceResult<DashboardChartDto>.Failure("Access denied.");
        var today = Today();
        var cut18 = today.AddYears(-18);
        var cut30 = today.AddYears(-30);
        var cut45 = today.AddYears(-45);
        var cut60 = today.AddYears(-60);
        var oldest = today.AddYears(-130);
        var counts = await unitOfWork.Repository<Patient>().Query()
            .GroupBy(p => p.DateOfBirth > today || p.DateOfBirth < oldest ? 5 :
                p.DateOfBirth > cut18 ? 0 : p.DateOfBirth > cut30 ? 1 :
                p.DateOfBirth > cut45 ? 2 : p.DateOfBirth > cut60 ? 3 : 4)
            .Select(g => new { Bucket = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Bucket, x => x.Count);
        return ServiceResult<DashboardChartDto>.Success(new DashboardChartDto
        {
            Labels = new() { "0-17", "18-29", "30-44", "45-59", "60+", "Unknown" },
            Values = Enumerable.Range(0, 6).Select(i => (decimal)counts.GetValueOrDefault(i)).ToList()
        });
    }

    public async Task<ServiceResult<DashboardChartDto>> GetMonthlyNewPatientsAsync(string userId)
    {
        if (!await IsAdminAsync(userId)) return ServiceResult<DashboardChartDto>.Failure("Access denied.");
        var now = DateTime.UtcNow;
        var zone = ClinicZone();
        var local = TimeZoneInfo.ConvertTimeFromUtc(now, zone);
        var month = new DateTime(local.Year, local.Month, 1).AddMonths(-5);
        var query = unitOfWork.Repository<Patient>().Query();
        var chart = new DashboardChartDto();
        for (int i = 0; i < 6; i++)
        {
            var start = month.AddMonths(i);
            var from = TimeZoneInfo.ConvertTimeToUtc(start, zone);
            var to = TimeZoneInfo.ConvertTimeToUtc(start.AddMonths(1), zone);
            chart.Labels.Add(start.ToString("MMM yyyy", CultureInfo.InvariantCulture));
            chart.Values.Add(await query.CountAsync(p => p.CreatedAt >= from && p.CreatedAt < to && p.CreatedAt <= now));
        }
        return ServiceResult<DashboardChartDto>.Success(chart);
    }
}
