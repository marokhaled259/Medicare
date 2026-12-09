
using MediCare.Data.Context;
using MediCare.Data.Entities;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.SeedData
{
    public static class DatabaseInitializer
    {
        public static async Task InitializeAsync(
            ApplicationDbContext context,
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager,
            string adminEmail)
        {
            // 1. Seed Roles
            await RoleSeeder.SeedRolesAsync(roleManager);

            // 2. Seed Admin without password
            await AdminSeeder.SeedAdminAsync(
                userManager,
                adminEmail);

            // 3. Seed Specializations
            await SpecializationSeeder
                .SeedSpecializationsAsync(context);

            // 4. Seed Clinic Settings
            await ClinicSettingSeeder
                .SeedClinicSettingsAsync(context);
            await BranchSeeder.SeedBranchesAsync(context);
            await DoctorSeeder.SeedDoctorsAsync(context, userManager);
        }
    }
}
