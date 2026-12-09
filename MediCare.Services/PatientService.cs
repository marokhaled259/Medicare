using MediCare.Data.Context;
using MediCare.Services.DTOs;
using MediCare.Services.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

public interface IPatientService
{
    Task<PatientProfileDto> GetMyProfileAsync(UserContext user);
    Task<PatientProfileDto> UpdateMyProfileAsync(PatientProfileDto dto, UserContext user);
}

public class PatientService(MediCareDbContext db) : IPatientService
{
    public async Task<PatientProfileDto> GetMyProfileAsync(UserContext user) => Map(await FindAsync(user));

    public async Task<PatientProfileDto> UpdateMyProfileAsync(PatientProfileDto dto, UserContext user)
    {
        var p = await FindAsync(user);
        p.DateOfBirth = dto.DateOfBirth;
        p.Gender = dto.Gender;
        p.Address = dto.Address;
        p.City = dto.City;
        p.BloodType = dto.BloodType;
        p.Allergies = dto.Allergies;
        p.ChronicDiseases = dto.ChronicDiseases;
        p.MedicalHistory = dto.MedicalHistory;
        p.EmergencyContactName = dto.EmergencyContactName;
        p.EmergencyContactPhone = dto.EmergencyContactPhone;
        p.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Map(p);
    }

    private async Task<Data.Entities.Patient> FindAsync(UserContext user)
    {
        if (!user.IsPatient) throw new ForbiddenException("Only patients have a patient profile.");
        return await db.Patients.Include(p => p.User).FirstOrDefaultAsync(p => p.UserId == user.UserId)
            ?? throw new NotFoundException("Patient profile not found.");
    }

    private static PatientProfileDto Map(Data.Entities.Patient p) => new()
    {
        PatientId = p.PatientId, FullName = p.User.FullName, Email = p.User.Email,
        DateOfBirth = p.DateOfBirth, Gender = p.Gender, Address = p.Address, City = p.City,
        BloodType = p.BloodType, Allergies = p.Allergies, ChronicDiseases = p.ChronicDiseases,
        MedicalHistory = p.MedicalHistory, EmergencyContactName = p.EmergencyContactName,
        EmergencyContactPhone = p.EmergencyContactPhone
    };
}
