
using MediCare.Data.Entities;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.SeedData
{
    public static class AdminSeeder
    {
        public static async Task SeedAdminAsync(
            UserManager<ApplicationUser> userManager,
            string email)
        {
            // Check if admin already exists
            var existingUser =
                await userManager.FindByEmailAsync(email);

            if (existingUser != null)
            {
                if (!await userManager.IsInRoleAsync(
                    existingUser, "Admin"))
                {
                    throw new InvalidOperationException(
                        "An account with this email exists without the Admin role.");
                }

                return;
            }

            // Create admin without password
            var admin = new ApplicationUser
            {
                FullName = "System Administrator",
                UserName = email,
                Email = email,
                EmailConfirmed = false,
                IsActive = false,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(admin);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(", ",
                        result.Errors.Select(e => e.Description)));
            }

            // Assign Admin role
            var roleResult = await userManager.AddToRoleAsync(
                admin, "Admin");

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(", ",
                        roleResult.Errors.Select(e => e.Description)));
            }
        }
    }
}
