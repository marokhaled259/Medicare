using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.SeedData
{
    public static class DoctorSeeder
    {
        private const string Password = "Doctor@123";

        private record Seed(string Name, string Spec, int Fee, int Years, string Branch, string Area, string City);

        public static async Task SeedDoctorsAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            var seeds = new[]
            {
                new Seed("Ahmed Hassan", "General Medicine", 300, 12, "MediCare Zamalek", "Zamalek", "Cairo"),
                new Seed("Mona Abdelrahman", "General Medicine", 250, 8, "MediCare Maadi", "Maadi", "Cairo"),
                new Seed("Tarek Fouad", "General Medicine", 200, 5, "MediCare Nasr City", "Nasr City", "Cairo"),
                new Seed("Khaled Mansour", "Cardiology", 500, 20, "MediCare Heliopolis", "Heliopolis", "Cairo"),
                new Seed("Nadia Farouk", "Cardiology", 450, 15, "MediCare Dokki", "Dokki", "Giza"),
                new Seed("Laila Samir", "Dermatology", 350, 10, "MediCare Zamalek", "Zamalek", "Cairo"),
                new Seed("Omar Nabil", "Dermatology", 400, 9, "MediCare New Cairo", "Fifth Settlement, New Cairo", "Cairo"),
                new Seed("Heba Ragab", "Dermatology", 300, 6, "MediCare Nasr City", "Nasr City", "Cairo"),
                new Seed("Yasmin Gamal", "Pediatrics", 300, 11, "MediCare Maadi", "Maadi", "Cairo"),
                new Seed("Mostafa Ibrahim", "Pediatrics", 280, 7, "MediCare Heliopolis", "Heliopolis", "Cairo"),
                new Seed("Dina Salah", "Pediatrics", 320, 13, "MediCare New Cairo", "Fifth Settlement, New Cairo", "Cairo"),
                new Seed("Karim Wahba", "Dentistry", 250, 9, "MediCare Maadi", "Maadi", "Cairo"),
                new Seed("Rania Shawky", "Dentistry", 280, 8, "MediCare Dokki", "Dokki", "Giza"),
                new Seed("Hossam Zaki", "Neurology", 550, 18, "MediCare Zamalek", "Zamalek", "Cairo"),
                new Seed("Amira Lotfy", "Neurology", 500, 14, "MediCare New Cairo", "Fifth Settlement, New Cairo", "Cairo"),
                new Seed("Youssef Fahmy", "Orthopedics", 450, 16, "MediCare Nasr City", "Nasr City", "Cairo"),
                new Seed("Salma Reda", "Orthopedics", 400, 10, "MediCare Dokki", "Dokki", "Giza"),
                new Seed("Walid Sherif", "Ophthalmology", 350, 12, "MediCare Heliopolis", "Heliopolis", "Cairo"),
                new Seed("Nermeen Kamel", "ENT", 300, 9, "MediCare Maadi", "Maadi", "Cairo"),
                new Seed("Mariam Essam", "Gynecology", 450, 14, "MediCare Zamalek", "Zamalek", "Cairo"),
                new Seed("Dalia Hegazy", "Gynecology", 480, 17, "MediCare New Cairo", "Fifth Settlement, New Cairo", "Cairo")
            };

            var number = 1000;
            foreach (var s in seeds)
            {
                number++;
                var email = s.Name.ToLower().Replace(' ', '.') + "@medicare.demo";

                if (await userManager.FindByEmailAsync(email) != null) continue;

                var spec = await context.Specializations.FirstOrDefaultAsync(x => x.Name == s.Spec);
                if (spec == null) continue;

                var user = new ApplicationUser
                {
                    FullName = "Dr. " + s.Name,
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                var created = await userManager.CreateAsync(user, Password);
                if (!created.Succeeded)
                    throw new InvalidOperationException(string.Join(", ", created.Errors.Select(e => e.Description)));

                var role = await userManager.AddToRoleAsync(user, "Doctor");
                if (!role.Succeeded)
                    throw new InvalidOperationException(string.Join(", ", role.Errors.Select(e => e.Description)));

                await context.Doctors.AddAsync(new Doctor
                {
                    UserId = user.Id,
                    SpecializationId = spec.SpecializationId,
                    Bio = $"{s.Spec} specialist with {s.Years} years of experience.",
                    ConsultationFee = s.Fee,
                    LicenseNumber = $"MC-{number}",
                    YearsOfExperience = s.Years,
                    ClinicAddress = $"{s.Branch}, {s.Area}",
                    City = s.City,
                    AppointmentDuration = 30,
                    ApprovalStatus = DoctorApprovalStatus.Approved,
                    RegistrationSource = RegistrationSource.AdminCreated,
                    IsActive = true,
                    ApprovedAt = DateTime.UtcNow
                });
                await context.SaveChangesAsync();
            }
        }
    }
}