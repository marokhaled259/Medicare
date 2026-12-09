using MediCare.Data.Context;
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.SeedData
{
    public static class BranchSeeder
    {
        private record Seed(
            string Name, string Address, string City, double Lat, double Lng,
            TimeOnly? Open, TimeOnly? Close, bool H24, string Days, string Closed, string[] Specs);

        public static async Task SeedBranchesAsync(ApplicationDbContext context)
        {
            var seeds = new[]
            {
                new Seed("MediCare Zamalek", "Zamalek, Cairo", "Cairo", 30.0626, 31.2197, new TimeOnly(8, 0), new TimeOnly(22, 0), false, "Sat–Thu", "5", new[] { "General Medicine", "Dermatology" }),
                new Seed("MediCare Maadi", "Maadi, Cairo", "Cairo", 29.9602, 31.2569, new TimeOnly(9, 0), new TimeOnly(21, 0), false, "Daily", "", new[] { "General Medicine", "Pediatrics", "Dentistry" }),
                new Seed("MediCare Heliopolis", "Heliopolis, Cairo", "Cairo", 30.0911, 31.3225, new TimeOnly(8, 0), new TimeOnly(20, 0), false, "Sat–Thu", "5", new[] { "Pediatrics", "Dentistry" }),
                new Seed("MediCare Nasr City", "Nasr City, Cairo", "Cairo", 30.0561, 31.3301, null, null, true, "Daily", "", new[] { "General Medicine", "Pediatrics", "Dermatology" }),
                new Seed("MediCare Dokki", "Dokki, Giza", "Giza", 30.0384, 31.2115, new TimeOnly(10, 0), new TimeOnly(22, 0), false, "Sat–Thu", "5", new[] { "Dentistry", "Dermatology" }),
                new Seed("MediCare New Cairo", "Fifth Settlement, New Cairo", "Cairo", 30.0300, 31.4700, new TimeOnly(9, 0), new TimeOnly(23, 0), false, "Daily", "", new[] { "General Medicine", "Pediatrics", "Dentistry", "Dermatology" })
            };

            foreach (var s in seeds)
            {
                var branch = await context.Branches.FirstOrDefaultAsync(b => b.Name == s.Name);
                if (branch == null)
                {
                    branch = new Branch
                    {
                        Name = s.Name,
                        Address = s.Address,
                        City = s.City,
                        Latitude = s.Lat,
                        Longitude = s.Lng,
                        OpeningTime = s.Open,
                        ClosingTime = s.Close,
                        Is24Hours = s.H24,
                        WorkingDays = s.Days,
                        ClosedDays = s.Closed,
                        IsActive = true
                    };
                    await context.Branches.AddAsync(branch);
                    await context.SaveChangesAsync();
                }

                foreach (var specName in s.Specs)
                {
                    var spec = await context.Specializations.FirstOrDefaultAsync(x => x.Name == specName);
                    if (spec == null) continue;

                    var linked = await context.BranchSpecializations.AnyAsync(x =>
                        x.BranchId == branch.BranchId && x.SpecializationId == spec.SpecializationId);
                    if (!linked)
                        await context.BranchSpecializations.AddAsync(new BranchSpecialization
                        {
                            BranchId = branch.BranchId,
                            SpecializationId = spec.SpecializationId
                        });
                }
                await context.SaveChangesAsync();
            }
        }
    }
}