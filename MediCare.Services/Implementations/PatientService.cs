using MediCare.Data.Entities;
using MediCare.Data.Interfaces;
using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Patients;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Services.Implementations
{
      public class PatientService : MediCare.Services.Interfaces.IPatientService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;

        public PatientService(
            IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
        }

        public async Task<ServiceResult<PatientDto>> GetByIdAsync(int patientId)
        {
            var patient = await _unitOfWork.Repository<Patient>().GetByIdAsync(patientId);
            if (patient == null)
                return ServiceResult<PatientDto>.Failure("Patient not found.");

            var user = await _userManager.FindByIdAsync(patient.UserId);
            return ServiceResult<PatientDto>.Success(MapToDto(patient, user));
        }

        public async Task<ServiceResult<PatientDto>> GetByUserIdAsync(string userId)
        {
            var patient = await _unitOfWork.Repository<Patient>()
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (patient == null)
                return ServiceResult<PatientDto>.Failure("Patient profile not found.");

            var user = await _userManager.FindByIdAsync(patient.UserId);
            return ServiceResult<PatientDto>.Success(MapToDto(patient, user));
        }

        public async Task<ServiceResult<PatientDto>> UpdateProfileAsync(
            UpdatePatientProfileDto dto,
            string webRootPath)
        {
            var repo = _unitOfWork.Repository<Patient>();
            var patient = await repo.GetByIdAsync(dto.PatientId);
            if (patient == null)
                return ServiceResult<PatientDto>.Failure("Patient not found.");

            var user = await _userManager.FindByIdAsync(patient.UserId);
            if (user == null)
                return ServiceResult<PatientDto>.Failure("Associated user account not found.");

            if (dto.ProfileImage != null && dto.ProfileImage.Length > 0)
            {
                patient.ProfileImageUrl = await SaveFileAsync(dto.ProfileImage, webRootPath, "uploads/patients/profiles");
            }

            user.FullName = dto.FullName.Trim();
            user.PhoneNumber = dto.PhoneNumber.Trim();
            user.UpdatedAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);

            patient.DateOfBirth = dto.DateOfBirth;
            patient.Gender = dto.Gender;
            patient.Address = dto.Address?.Trim();
            patient.City = dto.City?.Trim();
            patient.BloodType = dto.BloodType?.Trim();
            patient.Allergies = dto.Allergies?.Trim();
            patient.ChronicDiseases = dto.ChronicDiseases?.Trim();
            patient.MedicalHistory = dto.MedicalHistory?.Trim();
            patient.EmergencyContactName = dto.EmergencyContactName?.Trim();
            patient.EmergencyContactPhone = dto.EmergencyContactPhone?.Trim();
            patient.UpdatedAt = DateTime.UtcNow;

            repo.Update(patient);
            await _unitOfWork.SaveChangesAsync();

            return ServiceResult<PatientDto>.Success(MapToDto(patient, user), "Patient profile updated successfully.");
        }

        // ========================
        // Helpers
        // ========================

        private static async Task<string> SaveFileAsync(IFormFile file, string webRootPath, string relativeFolder)
        {
            var uploadsFolder = Path.Combine(webRootPath, relativeFolder);
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            var fullPath = Path.Combine(uploadsFolder, uniqueFileName);

            using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);

            return $"/{relativeFolder}/{uniqueFileName}";
        }

        private static PatientDto MapToDto(Patient p, ApplicationUser? user) => new()
        {
            PatientId = p.PatientId,
            UserId = p.UserId,
            FullName = user?.FullName ?? string.Empty,
            Email = user?.Email ?? string.Empty,
            PhoneNumber = user?.PhoneNumber,
            DateOfBirth = p.DateOfBirth,
            Gender = p.Gender,
            Address = p.Address,
            City = p.City,
            ProfileImageUrl = p.ProfileImageUrl,
            BloodType = p.BloodType,
            Allergies = p.Allergies,
            ChronicDiseases = p.ChronicDiseases,
            MedicalHistory = p.MedicalHistory,
            EmergencyContactName = p.EmergencyContactName,
            EmergencyContactPhone = p.EmergencyContactPhone
        };
    }
}