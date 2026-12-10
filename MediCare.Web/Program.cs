
using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.SeedData;
using MediCare.Data.Interfaces;
using MediCare.Data.Repositories;
using MediCare.Data.UnitOfWork;

using CoreInterfaces = MediCare.Services.Interfaces;
using CoreServices = MediCare.Services.Implementations;

using MediCare.Services;
using MediCare.Services.NotificationFactory;
using MediCare.Web.Hubs;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ========================================
// Database Connection
// ========================================

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string not found.");

builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseSqlServer(connectionString));

// ========================================
// Repository & Unit of Work
// ========================================

builder.Services.AddScoped(
    typeof(IGenericRepository<>),
    typeof(GenericRepository<>));

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// ========================================
// Backend 1 & Backend 2 Services
// ========================================

builder.Services.AddScoped<
    CoreInterfaces.ISpecializationService,
    CoreServices.SpecializationService>();

builder.Services.AddScoped<
    CoreInterfaces.IAuthService,
    CoreServices.AuthService>();

builder.Services.AddScoped<
    CoreInterfaces.IDoctorService,
    CoreServices.DoctorService>();

builder.Services.AddScoped<
    CoreInterfaces.IDoctorScheduleService,
    CoreServices.DoctorScheduleService>();

builder.Services.AddScoped<
    CoreInterfaces.IDoctorVacationService,
    CoreServices.DoctorVacationService>();

builder.Services.AddScoped<
    CoreInterfaces.IPatientService,
    CoreServices.PatientService>();

builder.Services.AddScoped<
    CoreInterfaces.IUserManagementService,
    CoreServices.UserManagementService>();

builder.Services.AddScoped<
    CoreInterfaces.IAppointmentService,
    CoreServices.AppointmentService>();

builder.Services.AddScoped<
    CoreInterfaces.IClinicSettingService,
    CoreServices.ClinicSettingService>();

builder.Services.AddScoped<
    CoreInterfaces.IAdminDashboardService,
    CoreServices.AdminDashboardService>();

builder.Services.AddScoped<
    CoreInterfaces.IRevenueReportService,
    CoreServices.RevenueReportService>();

// AI chatbot (DeployAI). The API key must come from User Secrets / environment, not appsettings.json.
builder.Services.AddHttpClient<
    CoreInterfaces.IChatbotService,
    CoreServices.ChatbotService>(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(30);
    });

// ========================================
// Backend 3 Configuration
// ========================================

builder.Services.Configure<SendGridSettings>(
    builder.Configuration.GetSection("SendGrid"));

builder.Services.Configure<TwilioSettings>(
    builder.Configuration.GetSection("Twilio"));

builder.Services.Configure<BrevoSettings>(
    builder.Configuration.GetSection("Brevo"));

builder.Services.Configure<FileStorageSettings>(
    builder.Configuration.GetSection("FileStorage"));

// ========================================
// Medical Records & Prescriptions
// ========================================

builder.Services.AddScoped<
    IMedicalRecordService, MedicalRecordService>();

builder.Services.AddScoped<
    IPrescriptionService, PrescriptionService>();

builder.Services.AddSingleton<
    IFileService, FileService>();

// ========================================
// Notification Services
// ========================================

builder.Services.AddScoped<
    INotificationService, NotificationService>();

builder.Services.AddScoped<
    INotificationPreferenceService,
    NotificationPreferenceService>();

builder.Services.AddHttpClient<
    IEmailService, EmailService>(client =>
    {
        client.BaseAddress =
            new Uri("https://api.sendgrid.com/");
    });

builder.Services.AddHttpClient<
    ISmsService, SmsService>(client =>
    {
        client.BaseAddress =
            new Uri("https://api.twilio.com/");
    });

builder.Services.AddSingleton<
    IRealtimeNotifier, SignalRNotifier>();

builder.Services.AddScoped<
    INotificationSender, InAppNotificationSender>();

builder.Services.AddScoped<
    INotificationSender, EmailNotificationSender>();

builder.Services.AddScoped<
    INotificationSender, SmsNotificationSender>();

builder.Services.AddScoped<
    INotificationFactory, NotificationFactory>();

// ========================================
// SignalR
// ========================================

builder.Services.AddSignalR();
// Default to reminders for the isolated local demo only. Explicit configuration
// overrides the default; the local demo seeder rejects non-local SQL before hosting starts.
if (MediCare.Web.Security.ReminderActivation.ShouldEnable(
    builder.Configuration.GetValue<bool?>("Notifications:EnableBackgroundReminders"),
    builder.Environment.IsDevelopment(),
    !string.IsNullOrWhiteSpace(builder.Configuration["DemoData:Password"])))
{
    builder.Services.AddHostedService<
        MediCare.Services.BackgroundServices.AppointmentReminderService>();
}

// ========================================
// ASP.NET Core Identity
// ========================================

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(
    options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;

        options.User.RequireUniqueEmail = true;

        options.Lockout.MaxFailedAccessAttempts = 5;

        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(5);

        options.SignIn.RequireConfirmedEmail = builder.Configuration.GetValue<bool>("Authentication:RequireConfirmedEmail");
    })
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Optional Google OAuth sign-in (enabled when Authentication:Google:ClientId & ClientSecret are configured)
var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    builder.Services.AddAuthentication().AddGoogle(options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        options.CallbackPath = "/signin-google";
        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
    });
}

// ========================================
// Cookie Settings
// ========================================

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";

    options.AccessDeniedPath =
        "/Account/AccessDenied";

    options.ExpireTimeSpan =
        TimeSpan.FromHours(2);

    options.SlidingExpiration = true;

    options.Cookie.HttpOnly = true;

    options.Cookie.SecurePolicy =
        CookieSecurePolicy.Always;

    options.Events.OnValidatePrincipal = async context =>
    {
        var userManager = context.HttpContext.RequestServices
            .GetRequiredService<UserManager<ApplicationUser>>();

        var user = context.Principal == null
            ? null
            : await userManager.GetUserAsync(
                context.Principal);

        if (user == null || !user.IsActive)
        {
            context.RejectPrincipal();

            var signInManager =
                context.HttpContext.RequestServices
                .GetRequiredService<
                    SignInManager<ApplicationUser>>();

            await signInManager.SignOutAsync();

            return;
        }

        await SecurityStampValidator
            .ValidatePrincipalAsync(context);
    };
});

// ========================================
// MVC Services
// ========================================

builder.Services.AddControllersWithViews(o => o.Filters.Add<MediCare.Web.Security.ApiServiceExceptionFilter>());
MediCare.Web.Security.BackendCompletionRegistration.AddBackendCompletion(builder.Services);
builder.Services.Configure<Microsoft.AspNetCore.Identity.DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(2));

builder.Services.AddScoped<CoreServices.AdminAnalyticsService>();
var app = builder.Build();

// ========================================
// Database Seeding
// ========================================

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var context = services
        .GetRequiredService<ApplicationDbContext>();

    var roleManager = services
        .GetRequiredService<RoleManager<IdentityRole>>();

    var userManager = services
        .GetRequiredService<UserManager<ApplicationUser>>();

    var adminEmail =
        builder.Configuration["AdminSettings:Email"]
        ?? throw new InvalidOperationException(
            "Admin email is not configured.");

    await DatabaseInitializer.InitializeAsync(
        context,
        roleManager,
        userManager,
        adminEmail);

    var demoPassword = app.Configuration["DemoData:Password"];
    if (app.Environment.IsDevelopment() && !string.IsNullOrWhiteSpace(demoPassword))
        await MediCare.Web.SeedData.LocalDemoSeeder.SeedAsync(context, userManager, demoPassword);
}

// ========================================
// HTTP Request Pipeline
// ========================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Prevent direct access to legacy certificate uploads. Use the authorized download API.
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/uploads/doctors/certificates", StringComparison.OrdinalIgnoreCase) ||
        ctx.Request.Path.StartsWithSegments("/SecureFiles", StringComparison.OrdinalIgnoreCase))
    {
        ctx.Response.StatusCode = 404;
        return;
    }
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    await next();
});
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseRateLimiter();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<NotificationHub>(
    "/hubs/notifications")
    .RequireAuthorization();

app.Run();
