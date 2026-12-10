
using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Interfaces;
using MediCare.Data.Repositories;
using MediCare.Data.UnitOfWork;
using MediCare.Services.Interfaces;
using MediCare.Services.Implementations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.Tests
{
    public static class TestServices
    {
        public static ServiceProvider Build()
        {
            var services = new ServiceCollection();

            services.AddLogging();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    "Server=localhost;" +
                    "Database=MediCareTestDB;" +
                    "Trusted_Connection=True;" +
                    "TrustServerCertificate=True;"));

            services.AddIdentityCore<ApplicationUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            services.AddScoped(
                typeof(IGenericRepository<>),
                typeof(GenericRepository<>));

            services.AddScoped<IUnitOfWork, UnitOfWork>();

            // Fake Notification Service
            services.AddScoped<FakeNotificationService>();

            services.AddScoped<MediCare.Services.INotificationService>(
                sp => sp.GetRequiredService<FakeNotificationService>());

            // Appointment Service
            services.AddScoped<IAppointmentService,
                AppointmentService>();

            return services.BuildServiceProvider(
                validateScopes: true);
        }
    }
}
