
using MediCare.Data.Context;
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.SeedData
{
    public static class SpecializationSeeder
    {
        public static async Task SeedSpecializationsAsync(
            ApplicationDbContext context)
        {
            string[] specializations =
            {
                "General Medicine",
                "Cardiology",
                "Dermatology",
                "Dentistry",
                "Neurology",
                "Orthopedics",
                "Pediatrics",
                "Ophthalmology",
                "ENT",
                "Psychiatry",
                "Gynecology",
                "Urology",
                "Gastroenterology",
                "Endocrinology",
                "Pulmonology"
            };

            foreach (var name in specializations)
            {
                var exists = await context.Specializations
                    .AnyAsync(s => s.Name == name);

                if (!exists)
                {
                    await context.Specializations.AddAsync(
                        new Specialization
                        {
                            Name = name,
                            IsActive = true,
                            CreatedAt = DateTime.UtcNow
                        });
                }
            }

            await context.SaveChangesAsync();
        }
    }
}
