using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.DTOs;
using MediCare.Services.Exceptions;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MediCare.Services;

public interface IPrescriptionService
{
    Task<PrescriptionDto> CreateAsync(CreatePrescriptionDto dto, UserContext user);
    Task<PrescriptionDto> GetByIdAsync(int id, UserContext user);
    Task<List<PrescriptionDto>> GetByRecordAsync(int medicalRecordId, UserContext user);
    Task<List<PrescriptionDto>> GetMyHistoryAsync(UserContext user);
    Task<List<PrescriptionDto>> GetPatientHistoryAsync(int patientId, UserContext user);
    Task<PrescriptionDto> AddItemAsync(int id, PrescriptionItemInputDto dto, UserContext user);
    Task<PrescriptionDto> UpdateItemAsync(int id, int itemId, PrescriptionItemInputDto dto, UserContext user);
    Task<PrescriptionDto> RemoveItemAsync(int id, int itemId, UserContext user);
    Task DeactivateAsync(int id, UserContext user);
    Task<(byte[] Content, string FileName)> ExportPdfAsync(int id, UserContext user);
}

public class PrescriptionService(ApplicationDbContext db, INotificationService notifications) : IPrescriptionService
{
    // ---------- Create / view ----------

    public async Task<PrescriptionDto> CreateAsync(CreatePrescriptionDto dto, UserContext user)
    {
        if (!user.IsDoctor) throw new ForbiddenException("Only doctors can issue prescriptions.");

        var record = await db.MedicalRecords
            .Include(r => r.Appointment).ThenInclude(a => a.Doctor).ThenInclude(d => d.User)
            .Include(r => r.Appointment).ThenInclude(a => a.Patient)
            .FirstOrDefaultAsync(r => r.MedicalRecordId == dto.MedicalRecordId)
            ?? throw new NotFoundException("Medical record not found.");

        if (record.Appointment.Doctor.UserId != user.UserId)
            throw new ForbiddenException("Only the treating doctor can issue a prescription for this record.");

        var prescription = new Prescription
        {
            MedicalRecordId = record.MedicalRecordId,
            DoctorId = record.Appointment.DoctorId,
            Notes = dto.Notes,
            Items = dto.Items.Select(ToItem).ToList()
        };
        db.Prescriptions.Add(prescription);
        await db.SaveChangesAsync();

        var docName = string.IsNullOrWhiteSpace(record.Appointment.Doctor.User?.FullName)
            ? "Your doctor"
            : record.Appointment.Doctor.User.FullName;
        var visitDate = record.Appointment.AppointmentDate.ToString("ddd, dd MMM", System.Globalization.CultureInfo.InvariantCulture);
        await notifications.SendAsync(record.Appointment.Patient.UserId, NotificationType.PrescriptionIssued,
            "New prescription",
            $"{docName} issued a new prescription for your visit on {visitDate}.",
            record.AppointmentId);

        return await GetByIdAsync(prescription.PrescriptionId, user);
    }

    public async Task<PrescriptionDto> GetByIdAsync(int id, UserContext user) =>
        Map(await LoadAsync(id, user, forWrite: false));

    public async Task<List<PrescriptionDto>> GetByRecordAsync(int medicalRecordId, UserContext user)
    {
        var list = await Query().AsNoTracking().Where(p => p.MedicalRecordId == medicalRecordId).ToListAsync();
        return list.Where(p => CanView(p, user)).Select(Map).ToList();
    }

    public async Task<List<PrescriptionDto>> GetMyHistoryAsync(UserContext user)
    {
        if (!user.IsPatient) throw new ForbiddenException("Only patients have a personal prescription history.");
        var list = await Query().AsNoTracking()
            .Where(p => p.MedicalRecord.Appointment.Patient.UserId == user.UserId)
            .OrderByDescending(p => p.IssuedAt).ToListAsync();
        return list.Select(Map).ToList();
    }

    public async Task<List<PrescriptionDto>> GetPatientHistoryAsync(int patientId, UserContext user)
    {
        var query = Query().AsNoTracking().Where(p => p.MedicalRecord.Appointment.PatientId == patientId);

        if (user.IsDoctor) query = query.Where(p => p.Doctor.UserId == user.UserId);
        else if (user.IsPatient) query = query.Where(p => p.MedicalRecord.Appointment.Patient.UserId == user.UserId);
        else if (!user.IsAdmin) throw new ForbiddenException();

        var list = await query.OrderByDescending(p => p.IssuedAt).ToListAsync();
        return list.Select(Map).ToList();
    }

    // ---------- Manage items ----------

    public async Task<PrescriptionDto> AddItemAsync(int id, PrescriptionItemInputDto dto, UserContext user)
    {
        var p = await LoadForEditAsync(id, user);
        p.Items.Add(ToItem(dto));
        p.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Map(p);
    }

    public async Task<PrescriptionDto> UpdateItemAsync(int id, int itemId, PrescriptionItemInputDto dto, UserContext user)
    {
        var p = await LoadForEditAsync(id, user);
        var item = p.Items.FirstOrDefault(i => i.PrescriptionItemId == itemId)
            ?? throw new NotFoundException("Prescription item not found.");

        item.MedicationName = dto.MedicationName;
        item.Dosage = dto.Dosage;
        item.Frequency = dto.Frequency;
        item.Duration = dto.Duration;
        item.Instructions = dto.Instructions;
        item.UpdatedAt = DateTime.UtcNow;
        p.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Map(p);
    }

    public async Task<PrescriptionDto> RemoveItemAsync(int id, int itemId, UserContext user)
    {
        var p = await LoadForEditAsync(id, user);
        var item = p.Items.FirstOrDefault(i => i.PrescriptionItemId == itemId)
            ?? throw new NotFoundException("Prescription item not found.");
        if (p.Items.Count == 1)
            throw new BadRequestException("A prescription must have at least one item. Deactivate it instead.");

        db.PrescriptionItems.Remove(item);
        p.Items.Remove(item);
        p.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Map(p);
    }

    public async Task DeactivateAsync(int id, UserContext user)
    {
        var p = await LoadAsync(id, user, forWrite: true);
        if (!p.IsActive) return;

        p.IsActive = false;
        p.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    // ---------- PDF export ----------

    public async Task<(byte[] Content, string FileName)> ExportPdfAsync(int id, UserContext user)
    {
        var p = await LoadAsync(id, user, forWrite: false);
        QuestPDF.Settings.License = LicenseType.Community; // free for students / small projects

        var doctorName = p.Doctor.User.FullName;
        var patientName = p.MedicalRecord.Appointment.Patient.User.FullName;
        var specialization = p.Doctor.Specialization?.Name;
        var date = p.MedicalRecord.Appointment.AppointmentDate;

        var pdf = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(t => t.FontSize(11));

            page.Header().Column(col =>
            {
                col.Item().Text("MediCare").FontSize(24).Bold().FontColor(Colors.Teal.Darken2);
                col.Item().Text("Medical Prescription").FontSize(14).FontColor(Colors.Grey.Darken2);
                col.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Teal.Darken2);
            });

            page.Content().PaddingVertical(15).Column(col =>
            {
                col.Spacing(8);
                col.Item().Text($"Prescription #: {p.PrescriptionId}");
                col.Item().Text($"Date: {p.IssuedAt:yyyy-MM-dd}    Visit date: {date:yyyy-MM-dd}");
                col.Item().Text($"Doctor: {doctorName}{(specialization != null ? $" ({specialization})" : "")}");
                col.Item().Text($"Patient: {patientName}");
                if (!p.IsActive)
                    col.Item().Text("Status: DEACTIVATED").Bold().FontColor(Colors.Red.Medium);

                col.Item().PaddingTop(10).Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(25);
                        c.RelativeColumn(3);
                        c.RelativeColumn(2);
                        c.RelativeColumn(2);
                        c.RelativeColumn(2);
                    });

                    table.Header(h =>
                    {
                        h.Cell().Element(HeaderCell).Text("#");
                        h.Cell().Element(HeaderCell).Text("Medication");
                        h.Cell().Element(HeaderCell).Text("Dosage");
                        h.Cell().Element(HeaderCell).Text("Frequency");
                        h.Cell().Element(HeaderCell).Text("Duration");
                    });

                    var index = 1;
                    foreach (var item in p.Items)
                    {
                        table.Cell().Element(BodyCell).Text((index++).ToString());
                        table.Cell().Element(BodyCell).Column(c =>
                        {
                            c.Item().Text(item.MedicationName).SemiBold();
                            if (!string.IsNullOrWhiteSpace(item.Instructions))
                                c.Item().Text(item.Instructions).FontSize(9).FontColor(Colors.Grey.Darken2);
                        });
                        table.Cell().Element(BodyCell).Text(item.Dosage);
                        table.Cell().Element(BodyCell).Text(item.Frequency);
                        table.Cell().Element(BodyCell).Text(item.Duration);
                    }
                });

                if (!string.IsNullOrWhiteSpace(p.Notes))
                    col.Item().PaddingTop(10).Text($"Notes: {p.Notes}");
            });

            page.Footer().AlignCenter().Text(t =>
            {
                t.Span("Page ");
                t.CurrentPageNumber();
                t.Span(" of ");
                t.TotalPages();
            });
        })).GeneratePdf();

        return (pdf, $"prescription-{p.PrescriptionId}.pdf");

        static IContainer HeaderCell(IContainer c) =>
            c.Background(Colors.Grey.Lighten3).Padding(5).DefaultTextStyle(x => x.SemiBold());
        static IContainer BodyCell(IContainer c) =>
            c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5);
    }

    // ---------- Helpers ----------

    private IQueryable<Prescription> Query() => db.Prescriptions
        .Include(p => p.Items)
        .Include(p => p.Doctor).ThenInclude(d => d.User)
        .Include(p => p.Doctor).ThenInclude(d => d.Specialization)
        .Include(p => p.MedicalRecord).ThenInclude(r => r.Appointment).ThenInclude(a => a.Patient).ThenInclude(pt => pt.User);

    private async Task<Prescription> LoadAsync(int id, UserContext user, bool forWrite)
    {
        var p = await Query().FirstOrDefaultAsync(x => x.PrescriptionId == id)
            ?? throw new NotFoundException("Prescription not found.");

        if (forWrite)
        {
            if (!IsPrescribingDoctor(p, user)) throw new ForbiddenException("Only the prescribing doctor can change this prescription.");
        }
        else if (!CanView(p, user))
        {
            throw new ForbiddenException();
        }
        return p;
    }

    private async Task<Prescription> LoadForEditAsync(int id, UserContext user)
    {
        var p = await LoadAsync(id, user, forWrite: true);
        if (!p.IsActive) throw new BadRequestException("This prescription is deactivated and can no longer be changed.");
        return p;
    }

    private static bool IsPrescribingDoctor(Prescription p, UserContext u) => u.IsDoctor && p.Doctor.UserId == u.UserId;
    private static bool CanView(Prescription p, UserContext u) =>
        u.IsAdmin || IsPrescribingDoctor(p, u) ||
        (u.IsPatient && p.MedicalRecord.Appointment.Patient.UserId == u.UserId);

    private static PrescriptionItem ToItem(PrescriptionItemInputDto d) => new()
    {
        MedicationName = d.MedicationName,
        Dosage = d.Dosage,
        Frequency = d.Frequency,
        Duration = d.Duration,
        Instructions = d.Instructions
    };

    private static PrescriptionDto Map(Prescription p) => new(
        p.PrescriptionId, p.MedicalRecordId, p.Doctor.User.FullName,
        p.MedicalRecord.Appointment.Patient.User.FullName,
        p.Notes, p.IsActive, p.IssuedAt, p.UpdatedAt,
        p.Items.OrderBy(i => i.PrescriptionItemId)
            .Select(i => new PrescriptionItemDto(i.PrescriptionItemId, i.MedicationName, i.Dosage,
                i.Frequency, i.Duration, i.Instructions)).ToList());
}
