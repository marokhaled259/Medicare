using System.Data;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Interfaces;
using MediCare.Data.UnitOfWork;
using MediCare.Services;
using MediCare.Services.BackgroundServices;
using MediCare.Services.DTOs;
using MediCare.Services.DTOs.Appointments;
using MediCare.Services.Exceptions;
using MediCare.Services.NotificationFactory;
using MediCare.Services.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MediCare.Tests;

public class FeatureRegressionTests
{
    [Theory]
    [InlineData(null, true, true, true)]
    [InlineData(null, true, false, false)]
    [InlineData(null, false, true, false)]
    [InlineData(null, false, false, false)]
    [InlineData(false, true, true, false)]
    [InlineData(true, false, false, true)]
    public void Reminder_registration_defaults_to_local_demo_and_honors_explicit_configuration(bool? configured, bool development, bool demoConfigured, bool expected)
    {
        Assert.Equal(expected, MediCare.Web.Security.ReminderActivation.ShouldEnable(configured, development, demoConfigured));
    }

    [Fact]
    public async Task Prescription_can_be_issued_downloaded_and_read_only_by_authorized_patient()
    {
        using var db = TestData.NewDb();
        var s = await TestData.SeedAsync(db);
        var notifications = new FakeNotificationService();
        var service = new PrescriptionService(db, notifications);
        var doctor = new UserContext(s.DoctorUserId, Roles.Doctor);
        var patient = new UserContext(s.PatientUserId, Roles.Patient);
        var other = new UserContext(s.OtherPatientUserId, Roles.Patient);
        var record = await db.MedicalRecords.SingleAsync();
        var dto = new CreatePrescriptionDto
        {
            MedicalRecordId = record.MedicalRecordId,
            Notes = "Synthetic software test only",
            Items = new() { new() { MedicationName = "TEST ITEM - NOT MEDICINE", Dosage = "N/A", Frequency = "N/A", Duration = "N/A" } }
        };
        await Assert.ThrowsAsync<ForbiddenException>(() => service.CreateAsync(dto, patient));
        var rx = await service.CreateAsync(dto, doctor);
        Assert.Single(rx.Items);
        Assert.Equal(rx.PrescriptionId, Assert.Single(await service.GetMyHistoryAsync(patient)).PrescriptionId);
        Assert.Empty(await service.GetMyHistoryAsync(other));
        await Assert.ThrowsAsync<ForbiddenException>(() => service.ExportPdfAsync(rx.PrescriptionId, other));
        var pdf = await service.ExportPdfAsync(rx.PrescriptionId, patient);
        Assert.EndsWith(".pdf", pdf.FileName);
        Assert.True(pdf.Content.Length > 5);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf.Content, 0, 5));
        Assert.Contains(notifications.Sent, x => x.UserId == s.PatientUserId && x.Type == NotificationType.PrescriptionIssued);
    }

    private sealed class LocalEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "MediCare.Tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public async Task Medical_document_round_trip_and_ownership()
    {
        using var db = TestData.NewDb();
        var s = await TestData.SeedAsync(db);
        var root = Path.Combine(Path.GetTempPath(), "medicare-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var files = new FileService(Options.Create(new FileStorageSettings { RootPath = "private" }), new LocalEnvironment { ContentRootPath = root });
            var service = new MedicalRecordService(db, files, new FakeNotificationService());
            var record = await db.MedicalRecords.SingleAsync();
            // Generated non-clinical PDF, not a real patient's file.
            var bytes = MediCare.Services.Implementations.RevenueReportExports.Pdf(new MediCare.Services.DTOs.Reports.RevenueReportDto());
            using var stream = new MemoryStream(bytes);
            var form = new FormFile(stream, 0, bytes.Length, "File", "synthetic.pdf");
            var doctor = new UserContext(s.DoctorUserId, Roles.Doctor);
            var patient = new UserContext(s.PatientUserId, Roles.Patient);
            var other = new UserContext(s.OtherPatientUserId, Roles.Patient);
            var doc = await service.UploadDocumentAsync(record.MedicalRecordId, new UploadMedicalDocumentDto { File = form, Title = "Synthetic PDF" }, doctor);
            var download = await service.DownloadDocumentAsync(doc.MedicalDocumentId, patient);
            await using (var content = download.Content)
            {
                using var copy = new MemoryStream();
                await content.CopyToAsync(copy);
                Assert.Equal(bytes, copy.ToArray());
            }
            Assert.Equal("application/pdf", download.ContentType);
            await Assert.ThrowsAsync<ForbiddenException>(() => service.DownloadDocumentAsync(doc.MedicalDocumentId, other));
            using var invalid = new MemoryStream(Encoding.UTF8.GetBytes("not a PDF"));
            await Assert.ThrowsAsync<BadRequestException>(() => files.SaveAsync(new FormFile(invalid, 0, invalid.Length, "File", "bad.pdf"), "test"));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Follow_up_rejects_past_date_and_saves_future_date()
    {
        using var db = TestData.NewDb();
        var s = await TestData.SeedAsync(db);
        var service = new MedicalRecordService(db, null!, new FakeNotificationService());
        var id = (await db.MedicalRecords.SingleAsync()).MedicalRecordId;
        var doctor = new UserContext(s.DoctorUserId, Roles.Doctor);
        await Assert.ThrowsAsync<BadRequestException>(() => service.SetFollowUpAsync(id, new FollowUpDto { RequiresFollowUp = true, FollowUpDate = ClinicClock.Today.AddDays(-1) }, doctor));
        var future = ClinicClock.Today.AddDays(3);
        await service.SetFollowUpAsync(id, new FollowUpDto { RequiresFollowUp = true, FollowUpDate = future }, doctor);
        Assert.Equal(future, (await service.GetByIdAsync(id, doctor)).FollowUpDate);
    }

    // InMemory exercises service rules and persistence; SQL transaction/concurrency semantics are not simulated.
    private sealed class InMemoryUnitOfWork(ApplicationDbContext db) : IUnitOfWork
    {
        private readonly UnitOfWork real = new(db);
        public IGenericRepository<T> Repository<T>() where T : class => real.Repository<T>();
        public Task<int> SaveChangesAsync(CancellationToken ct = default) => real.SaveChangesAsync(ct);
        public Task<IDbContextTransaction> BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.Serializable, CancellationToken cancellationToken = default) => db.Database.BeginTransactionAsync(cancellationToken);
    }

    [Fact]
    public async Task Reschedule_and_cancel_enforce_ownership_and_update_appointment()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var database = Guid.NewGuid().ToString();
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(database).ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var s = await TestData.SeedAsync(db);
        db.Roles.AddRange(new IdentityRole("Patient") { Id = "patient-role", NormalizedName = "PATIENT" }, new IdentityRole("Doctor") { Id = "doctor-role", NormalizedName = "DOCTOR" });
        db.UserRoles.AddRange(new IdentityUserRole<string> { RoleId = "patient-role", UserId = s.PatientUserId }, new IdentityUserRole<string> { RoleId = "patient-role", UserId = s.OtherPatientUserId }, new IdentityUserRole<string> { RoleId = "doctor-role", UserId = s.DoctorUserId });
        db.ClinicSettings.Add(new ClinicSetting { ClinicSettingId = 1, CancellationDeadlineHours = 0, RescheduleDeadlineHours = 0 });
        var a = await db.Appointments.SingleAsync();
        var date = ClinicClock.Today.AddDays(3);
        a.AppointmentDate = date;
        a.StartTime = new TimeOnly(9, 0); a.EndTime = new TimeOnly(9, 30);
        a.Status = AppointmentStatus.Confirmed;
        var doctor = await db.Doctors.SingleAsync();
        doctor.IsAvailable = true;
        db.DoctorSchedules.Add(new DoctorSchedule { DoctorId = s.DoctorId, DayOfWeek = date.DayOfWeek, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(12, 0), IsActive = true });
        await db.SaveChangesAsync();
        var notifications = new FakeNotificationService();
        var service = new MediCare.Services.Implementations.AppointmentService(new InMemoryUnitOfWork(db), users, notifications, NullLogger<MediCare.Services.Implementations.AppointmentService>.Instance);
        var move = new MediCare.Services.DTOs.Appointments.RescheduleAppointmentDto { AppointmentId = s.AppointmentId, NewAppointmentDate = date, NewStartTime = new TimeOnly(10, 0) };
        Assert.False((await service.RescheduleAppointmentAsync(move, s.OtherPatientUserId)).IsSuccess);
        var moved = await service.RescheduleAppointmentAsync(move, s.PatientUserId);
        Assert.True(moved.IsSuccess, moved.Message);
        Assert.Equal(new TimeOnly(10, 0), a.StartTime);
        Assert.Equal(AppointmentStatus.Pending, a.Status);
        Assert.Contains(notifications.Sent, n => n.UserId == s.DoctorUserId && n.Type == NotificationType.AppointmentRescheduled);
        var cancel = new CancelAppointmentDto { AppointmentId = s.AppointmentId, CancellationReason = "Synthetic test" };
        Assert.False((await service.CancelAppointmentAsync(cancel, s.OtherPatientUserId)).IsSuccess);
        var cancelled = await service.CancelAppointmentAsync(cancel, s.PatientUserId);
        Assert.True(cancelled.IsSuccess, cancelled.Message);
        Assert.Equal(AppointmentStatus.Cancelled, a.Status);
        Assert.False((await service.CancelAppointmentAsync(cancel, s.PatientUserId)).IsSuccess);
    }

    private sealed class CapturingHttp(HttpStatusCode status) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public string? Path { get; private set; }
        public string? Scheme { get; private set; }
        public string? Body { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++;
            Path = request.RequestUri!.AbsolutePath;
            Scheme = request.Headers.Authorization?.Scheme;
            Body = request.Content == null ? null : await request.Content.ReadAsStringAsync(ct);
            return new HttpResponseMessage(status);
        }
    }

    [Theory]
    [InlineData(202, true)]
    [InlineData(403, false)]
    public async Task SendGrid_HTTP_contract_and_failure_handling(int status, bool accepted)
    {
        using var handler = new CapturingHttp((HttpStatusCode)status);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://example.invalid/") };
        var service = new EmailService(client, Options.Create(new SendGridSettings { ApiKey = "fake-token", FromEmail = "sender@example.test" }), NullLogger<EmailService>.Instance);
        var result = await service.SendAsync("recipient@example.test", "Synthetic test", "Test only");
        Assert.Equal(accepted, result.Success);
        Assert.Equal("/v3/mail/send", handler.Path);
        Assert.Equal("Bearer", handler.Scheme);
        using var json = JsonDocument.Parse(handler.Body!);
        Assert.Equal("recipient@example.test", json.RootElement.GetProperty("personalizations")[0].GetProperty("to")[0].GetProperty("email").GetString());
    }

    [Theory]
    [InlineData(201, true)]
    [InlineData(400, false)]
    public async Task Twilio_HTTP_contract_and_failure_handling(int status, bool accepted)
    {
        using var handler = new CapturingHttp((HttpStatusCode)status);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://example.invalid/") };
        var service = new SmsService(client, Options.Create(new TwilioSettings { AccountSid = "fake-sid", AuthToken = "fake-token", FromNumber = "+12025550100" }), NullLogger<SmsService>.Instance);
        var result = await service.SendAsync("+12025550101", "Synthetic test");
        Assert.Equal(accepted, result.Success);
        Assert.Equal("/2010-04-01/Accounts/fake-sid/Messages.json", handler.Path);
        Assert.Equal("Basic", handler.Scheme);
        Assert.Contains("Body=Synthetic+test", handler.Body!);
    }

    [Fact]
    public async Task Missing_provider_settings_do_not_send_requests()
    {
        using var handler = new CapturingHttp(HttpStatusCode.OK);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://example.invalid/") };
        var email = new EmailService(client, Options.Create(new SendGridSettings()), NullLogger<EmailService>.Instance);
        var sms = new SmsService(client, Options.Create(new TwilioSettings()), NullLogger<SmsService>.Instance);
        Assert.False((await email.SendAsync("recipient@example.test", "Test", "Test")).Success);
        Assert.False((await sms.SendAsync("+12025550101", "Test")).Success);
        Assert.Equal(0, handler.Calls);
    }

    private sealed class CaptureRealtime : IRealtimeNotifier
    {
        public List<string> Recipients { get; } = new();
        public Task PushAsync(string userId, object payload, CancellationToken ct = default)
        { Recipients.Add(userId); return Task.CompletedTask; }
    }

    [Fact]
    public async Task Reminder_cycle_only_notifies_confirmed_nearby_appointments_and_deduplicates()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var name = Guid.NewGuid().ToString();
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(name));
        var capture = new CaptureRealtime();
        services.AddSingleton<IRealtimeNotifier>(capture);
        services.AddScoped<INotificationSender, InAppNotificationSender>();
        services.AddScoped<INotificationFactory, NotificationFactory>();
        services.AddScoped<INotificationService, NotificationService>();
        using var provider = services.BuildServiceProvider();
        int id;
        Scenario s;
        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            s = await TestData.SeedAsync(db);
            var a = await db.Appointments.SingleAsync();
            id = a.AppointmentId;
            var start = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow.AddHours(3), ClinicClock.Zone);
            a.AppointmentDate = DateOnly.FromDateTime(start);
            a.StartTime = TimeOnly.FromDateTime(start);
            a.EndTime = a.StartTime.AddMinutes(30);
            a.Status = AppointmentStatus.Confirmed;
            db.ClinicSettings.Add(new ClinicSetting { ClinicSettingId = 1, ReminderHoursBeforeAppointment = 24 });
            db.Appointments.Add(new Appointment { DoctorId = s.DoctorId, PatientId = s.PatientId, AppointmentDate = ClinicClock.Today.AddDays(4), StartTime = new TimeOnly(10,0), EndTime = new TimeOnly(10,30), Status = AppointmentStatus.Confirmed });
            db.Appointments.Add(new Appointment { DoctorId = s.DoctorId, PatientId = s.PatientId, AppointmentDate = a.AppointmentDate, StartTime = a.StartTime, EndTime = a.EndTime, Status = AppointmentStatus.Cancelled });
            await db.SaveChangesAsync();
        }
        using var worker = new AppointmentReminderService(provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<AppointmentReminderService>.Instance);
        var cycle = typeof(AppointmentReminderService).GetMethod("RunOnceAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await (Task)cycle.Invoke(worker, new object[] { CancellationToken.None })!;
        await (Task)cycle.Invoke(worker, new object[] { CancellationToken.None })!;
        using var read = provider.CreateScope();
        var rows = await read.ServiceProvider.GetRequiredService<ApplicationDbContext>().Notifications.Where(n => n.Type == NotificationType.AppointmentReminder).ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, n => Assert.Equal(id, n.AppointmentId));
        Assert.Equal(new[] { s.DoctorUserId, s.PatientUserId }.OrderBy(x => x), capture.Recipients.OrderBy(x => x));
    }
}
