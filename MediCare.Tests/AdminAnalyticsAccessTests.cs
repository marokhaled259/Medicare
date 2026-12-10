using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Services.Implementations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MediCare.Tests;

[Collection("Clinic Settings")]
public class AdminAnalyticsAccessTests
{
    [Fact]
    public async Task Analytics_RequireAdmin_AndReturnConsistentCounts()
    {
        using var provider = TestServices.Build();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal("MediCareTestDB", db.Database.GetDbConnection().Database);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var service = ActivatorUtilities.CreateInstance<AdminAnalyticsService>(scope.ServiceProvider);
        var patient = await users.FindByEmailAsync("patient.test@medicare.example");
        Assert.NotNull(patient);
        Assert.False((await service.GetPopularDoctorsAsync(patient!.Id)).IsSuccess);
        Assert.False((await service.GetPatientGenderAsync(patient.Id)).IsSuccess);
        Assert.False((await service.GetPatientAgeGroupsAsync(patient.Id)).IsSuccess);
        Assert.False((await service.GetMonthlyNewPatientsAsync(patient.Id)).IsSuccess);
        var email = $"analytics-{Guid.NewGuid():N}@medicare.example";
        var admin = new ApplicationUser { UserName = email, Email = email, FullName = "Analytics test", IsActive = true };
        Assert.True((await users.CreateAsync(admin)).Succeeded);
        try
        {
            Assert.True((await users.AddToRoleAsync(admin, "Admin")).Succeeded);
            var doctors = await service.GetPopularDoctorsAsync(admin.Id);
            var genders = await service.GetPatientGenderAsync(admin.Id);
            var ages = await service.GetPatientAgeGroupsAsync(admin.Id);
            var months = await service.GetMonthlyNewPatientsAsync(admin.Id);
            Assert.True(doctors.IsSuccess && genders.IsSuccess && ages.IsSuccess && months.IsSuccess);
            Assert.NotNull(doctors.Data);
            Assert.NotNull(genders.Data);
            Assert.NotNull(ages.Data);
            Assert.NotNull(months.Data);
            Assert.InRange(doctors.Data!.Values.Count, 0, 10);
            Assert.Equal(doctors.Data.Values.OrderByDescending(v => v).ToArray(), doctors.Data.Values.ToArray());
            var count = (decimal)await db.Patients.CountAsync();
            Assert.Equal(count, genders.Data!.Values.Sum());
            Assert.Equal(count, ages.Data!.Values.Sum());
            Assert.Equal(6, months.Data!.Values.Count);
            Assert.Equal(6, months.Data.Labels.Count);
        }
        finally
        {
            db.ChangeTracker.Clear();
            var saved = await users.FindByIdAsync(admin.Id);
            if (saved != null) Assert.True((await users.DeleteAsync(saved)).Succeeded);
        }
    }
}
