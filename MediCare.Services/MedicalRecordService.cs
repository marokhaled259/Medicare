using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.DTOs;
using MediCare.Services.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

public interface IMedicalRecordService
{
    Task<MedicalRecordDto> CreateAsync(CreateMedicalRecordDto dto, UserContext user);
    Task<MedicalRecordDto> UpdateAsync(int id, UpdateMedicalRecordDto dto, UserContext user);
    Task<MedicalRecordDto> GetByIdAsync(int id, UserContext user);
    Task<List<MedicalRecordSummaryDto>> GetMyHistoryAsync(UserContext user);
    Task<List<MedicalRecordSummaryDto>> GetPatientHistoryAsync(int patientId, UserContext user);
    Task<MedicalRecordDto> SetFollowUpAsync(int id, FollowUpDto dto, UserContext user);
    Task<List<MedicalRecordSummaryDto>> GetUpcomingFollowUpsAsync(UserContext user);
    Task<MedicalDocumentDto> UploadDocumentAsync(int recordId, UploadMedicalDocumentDto dto, UserContext user);
    Task<(Stream Content, string ContentType, string FileName)> DownloadDocumentAsync(int documentId, UserContext user);
}

public class MedicalRecordService(
    ApplicationDbContext db,
    IFileService files,
    INotificationService notifications) : IMedicalRecordService
{
    // ---------- Medical records ----------

    public async Task<MedicalRecordDto> CreateAsync(CreateMedicalRecordDto dto, UserContext user)
    {
        ValidateMedicalFields(dto.Diagnosis, dto.Symptoms, dto.TreatmentNotes, dto.Notes);
        if (!user.IsDoctor) throw new ForbiddenException("Only doctors can create medical records.");

        var appointment = await db.Appointments.Include(a => a.Doctor)
            .FirstOrDefaultAsync(a => a.AppointmentId == dto.AppointmentId)
            ?? throw new NotFoundException("Appointment not found.");

        if (appointment.Doctor.UserId != user.UserId)
            throw new ForbiddenException("This appointment belongs to another doctor.");
        if (appointment.Status is not (AppointmentStatus.InProgress or AppointmentStatus.Completed))
            throw new BadRequestException("A medical record can only be created for an in-progress or completed appointment.");
        if (await db.MedicalRecords.AnyAsync(r => r.AppointmentId == dto.AppointmentId))
            throw new BadRequestException("This appointment already has a medical record.");
        ValidateFollowUp(dto.RequiresFollowUp, dto.FollowUpDate);

        var record = new MedicalRecord
        {
            AppointmentId = dto.AppointmentId,
            Symptoms = dto.Symptoms,
            Diagnosis = dto.Diagnosis,
            TreatmentNotes = dto.TreatmentNotes,
            Notes = dto.Notes,
            RequiresFollowUp = dto.RequiresFollowUp,
            FollowUpDate = dto.RequiresFollowUp ? dto.FollowUpDate : null
        };
        db.MedicalRecords.Add(record);
        await db.SaveChangesAsync();

        return await GetByIdAsync(record.MedicalRecordId, user);
    }

    public async Task<MedicalRecordDto> UpdateAsync(int id, UpdateMedicalRecordDto dto, UserContext user)
    {
        ValidateMedicalFields(dto.Diagnosis, dto.Symptoms, dto.TreatmentNotes, dto.Notes);
        var record = await LoadRecordAsync(id, track: true);
        if (!IsRecordDoctor(record, user)) throw new ForbiddenException("Only the treating doctor can update this record.");

        record.Symptoms = dto.Symptoms;
        record.Diagnosis = dto.Diagnosis;
        record.TreatmentNotes = dto.TreatmentNotes;
        record.Notes = dto.Notes;
        record.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return Map(record);
    }

    public async Task<MedicalRecordDto> GetByIdAsync(int id, UserContext user)
    {
        var record = await LoadRecordAsync(id);
        if (!CanView(record, user)) throw new ForbiddenException();
        return Map(record);
    }

    public async Task<List<MedicalRecordSummaryDto>> GetMyHistoryAsync(UserContext user)
    {
        if (!user.IsPatient) throw new ForbiddenException("Only patients have a personal medical history.");
        return await HistoryQuery().Where(r => r.Appointment.Patient.UserId == user.UserId)
            .Select(Summary).ToListAsync();
    }

    public async Task<List<MedicalRecordSummaryDto>> GetPatientHistoryAsync(int patientId, UserContext user)
    {
        var query = HistoryQuery().Where(r => r.Appointment.PatientId == patientId);

        if (user.IsDoctor) query = query.Where(r => r.Appointment.Doctor.UserId == user.UserId); // only his own visits
        else if (user.IsPatient) query = query.Where(r => r.Appointment.Patient.UserId == user.UserId);
        else if (!user.IsAdmin) throw new ForbiddenException();

        return await query.Select(Summary).ToListAsync();
    }

    // ---------- Follow-up ----------

    public async Task<MedicalRecordDto> SetFollowUpAsync(int id, FollowUpDto dto, UserContext user)
    {
        var record = await LoadRecordAsync(id, track: true);
        if (!IsRecordDoctor(record, user)) throw new ForbiddenException("Only the treating doctor can manage follow-up.");
        ValidateFollowUp(dto.RequiresFollowUp, dto.FollowUpDate);

        record.RequiresFollowUp = dto.RequiresFollowUp;
        record.FollowUpDate = dto.RequiresFollowUp ? dto.FollowUpDate : null;
        record.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return Map(record);
    }

    public async Task<List<MedicalRecordSummaryDto>> GetUpcomingFollowUpsAsync(UserContext user)
    {
        var today = MediCare.Services.Security.ClinicClock.Today;
        var query = HistoryQuery().Where(r => r.RequiresFollowUp && r.FollowUpDate >= today);

        if (user.IsDoctor) query = query.Where(r => r.Appointment.Doctor.UserId == user.UserId);
        else if (user.IsPatient) query = query.Where(r => r.Appointment.Patient.UserId == user.UserId);
        else if (!user.IsAdmin) throw new ForbiddenException();

        return await query.OrderBy(r => r.FollowUpDate).Select(Summary).ToListAsync();
    }

    // ---------- Documents ----------

    public async Task<MedicalDocumentDto> UploadDocumentAsync(int recordId, UploadMedicalDocumentDto dto, UserContext user)
    {
        var record = await LoadRecordAsync(recordId);
        var isDoctor = IsRecordDoctor(record, user);
        var isPatient = IsRecordPatient(record, user);
        if (!isDoctor && !isPatient) throw new ForbiddenException("Only the treating doctor or the patient can upload documents.");

        var stored = await files.SaveAsync(dto.File, $"records/{recordId}");

        var document = new MedicalDocument
        {
            MedicalRecordId = recordId,
            UploadedBy = user.UserId,
            Title = dto.Title,
            Description = dto.Description,
            DocumentType = dto.DocumentType,
            FileName = stored.FileName,
            FilePath = stored.RelativePath,
            ContentType = stored.ContentType,
            FileSize = stored.Size
        };
        db.MedicalDocuments.Add(document);
        await db.SaveChangesAsync();

        // Tell the other party.
        var recipientUserId = isDoctor ? record.Appointment.Patient.UserId : record.Appointment.Doctor.UserId;
        var uploaderName = isDoctor
            ? (string.IsNullOrWhiteSpace(record.Appointment.Doctor.User?.FullName) ? "Your doctor" : record.Appointment.Doctor.User.FullName)
            : (string.IsNullOrWhiteSpace(record.Appointment.Patient.User?.FullName) ? "Your patient" : record.Appointment.Patient.User.FullName);
        var visitDate = record.Appointment.AppointmentDate.ToString("ddd, dd MMM", System.Globalization.CultureInfo.InvariantCulture);
        await notifications.SendAsync(recipientUserId, NotificationType.MedicalDocumentUploaded,
            "New medical document",
            $"{uploaderName} uploaded a new document for the visit on {visitDate}.",
            record.AppointmentId);

        return MapDocument(document);
    }

    public async Task<(Stream Content, string ContentType, string FileName)> DownloadDocumentAsync(int documentId, UserContext user)
    {
        var document = await db.MedicalDocuments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.MedicalDocumentId == documentId)
            ?? throw new NotFoundException("Document not found.");

        var record = await LoadRecordAsync(document.MedicalRecordId);
        if (!CanView(record, user)) throw new ForbiddenException();

        return (files.OpenRead(document.FilePath), document.ContentType, document.FileName);
    }

    // ---------- Helpers ----------

    private async Task<MedicalRecord> LoadRecordAsync(int id, bool track = false)
    {
        var query = db.MedicalRecords
            .Include(r => r.Documents)
            .Include(r => r.Appointment).ThenInclude(a => a.Doctor).ThenInclude(d => d.User)
            .Include(r => r.Appointment).ThenInclude(a => a.Patient).ThenInclude(p => p.User)
            .AsQueryable();
        if (!track) query = query.AsNoTracking();

        return await query.FirstOrDefaultAsync(r => r.MedicalRecordId == id)
            ?? throw new NotFoundException("Medical record not found.");
    }

    private IQueryable<MedicalRecord> HistoryQuery() =>
        db.MedicalRecords.AsNoTracking().OrderByDescending(r => r.Appointment.AppointmentDate);

    private static void ValidateMedicalFields(string? diagnosis, string? symptoms, string? treatment, string? notes)
    {
        if (string.IsNullOrWhiteSpace(diagnosis) || diagnosis.Length > 3000 ||
            symptoms?.Length > 2000 || treatment?.Length > 4000 || notes?.Length > 2000)
            throw new BadRequestException("Medical record fields are missing or exceed the allowed size.");
    }

    private static void ValidateFollowUp(bool requires, DateOnly? date)
    {
        if (requires && date == null) throw new BadRequestException("Follow-up date is required.");
        if (requires && date < MediCare.Services.Security.ClinicClock.Today) throw new BadRequestException("Follow-up date cannot be in the past.");
    }

    // Shared access rules (also used by PrescriptionService).
    internal static bool IsRecordDoctor(MedicalRecord r, UserContext u) => u.IsDoctor && r.Appointment.Doctor.UserId == u.UserId;
    internal static bool IsRecordPatient(MedicalRecord r, UserContext u) => u.IsPatient && r.Appointment.Patient.UserId == u.UserId;
    internal static bool CanView(MedicalRecord r, UserContext u) => u.IsAdmin || IsRecordDoctor(r, u) || IsRecordPatient(r, u);

    private static readonly System.Linq.Expressions.Expression<Func<MedicalRecord, MedicalRecordSummaryDto>> Summary = r =>
        new MedicalRecordSummaryDto(r.MedicalRecordId, r.AppointmentId, r.Appointment.AppointmentDate,
            r.Appointment.Doctor.User.FullName, r.Appointment.Patient.User.FullName,
            r.Diagnosis, r.RequiresFollowUp, r.FollowUpDate);

    private static MedicalRecordDto Map(MedicalRecord r) => new(
        r.MedicalRecordId, r.AppointmentId, r.Appointment.AppointmentDate,
        r.Appointment.Doctor.User.FullName, r.Appointment.Patient.User.FullName,
        r.Symptoms, r.Diagnosis, r.TreatmentNotes, r.Notes,
        r.RequiresFollowUp, r.FollowUpDate, r.CreatedAt, r.UpdatedAt,
        r.Documents.OrderByDescending(d => d.UploadedAt).Select(MapDocument).ToList());

    private static MedicalDocumentDto MapDocument(MedicalDocument d) => new(
        d.MedicalDocumentId, d.Title, d.Description, d.DocumentType,
        d.FileName, d.ContentType, d.FileSize, d.UploadedAt);
}
