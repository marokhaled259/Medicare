using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Interfaces;
using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Doctors;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Services.Implementations
{
    public class DoctorService : MediCare.Services.Interfaces.IDoctorService
    {
        private readonly MediCare.Services.IFileService _secureFiles;
		private readonly IUnitOfWork _unitOfWork;
		private readonly UserManager<ApplicationUser> _userManager;

		public DoctorService(
			IUnitOfWork unitOfWork,
			UserManager<ApplicationUser> userManager, MediCare.Services.IFileService secureFiles)
		{
            _secureFiles = secureFiles;
			_unitOfWork = unitOfWork;
			_userManager = userManager;
		}

		public async Task<ServiceResult<DoctorDto>> GetByIdAsync(int doctorId)
		{
			var doctor = await _unitOfWork.Repository<Doctor>().GetByIdAsync(doctorId);
			if (doctor == null)
				return ServiceResult<DoctorDto>.Failure("Doctor not found.");

			var dto = await BuildDoctorDtoAsync(doctor);
			return ServiceResult<DoctorDto>.Success(dto);
		}

		public async Task<ServiceResult<DoctorDto>> GetByUserIdAsync(string userId)
		{
			var doctor = await _unitOfWork.Repository<Doctor>()
				.FirstOrDefaultAsync(d => d.UserId == userId);

			if (doctor == null)
				return ServiceResult<DoctorDto>.Failure("Doctor profile not found.");

			var dto = await BuildDoctorDtoAsync(doctor);
			return ServiceResult<DoctorDto>.Success(dto);
		}

		public async Task<ServiceResult<PagedResultDto<DoctorDto>>> SearchAsync(DoctorSearchFilterDto filter)
		{
			
			var doctors = await _unitOfWork.Repository<Doctor>()
				.FindAsync(d => d.IsActive && d.ApprovalStatus == DoctorApprovalStatus.Approved);

			var query = doctors.AsQueryable();

			if (filter.SpecializationId.HasValue)
				query = query.Where(d => d.SpecializationId == filter.SpecializationId.Value);

			if (!string.IsNullOrWhiteSpace(filter.City))
			{
				var city = filter.City.Trim().ToLower();
				query = query.Where(d => d.City.ToLower().Contains(city));
			}

			
			var specs = (await _unitOfWork.Repository<Specialization>().GetAllAsync())
				.ToDictionary(s => s.SpecializationId, s => s.Name);

			var doctorDtos = new List<DoctorDto>();
			foreach (var doc in query)
			{
				var user = await _userManager.FindByIdAsync(doc.UserId);
				if (user == null || !user.IsActive) continue;

				var specName = specs.GetValueOrDefault(doc.SpecializationId, string.Empty);

				if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
				{
					var term = filter.SearchTerm.Trim().ToLower();
					var matchesName = user.FullName.ToLower().Contains(term);
					var matchesSpec = specName.ToLower().Contains(term);
					var matchesCity = doc.City.ToLower().Contains(term);

					if (!matchesName && !matchesSpec && !matchesCity)
						continue;
				}

				doctorDtos.Add(MapToDto(doc, user, specName, new List<DoctorCertificateDto>()));
			}

			//  Pagination
			var totalCount = doctorDtos.Count;
			var pagedItems = doctorDtos
				.Skip((filter.PageNumber - 1) * filter.PageSize)
				.Take(filter.PageSize)
				.ToList();

			var pagedResult = new PagedResultDto<DoctorDto>
			{
				Items = pagedItems,
				PageNumber = filter.PageNumber,
				PageSize = filter.PageSize,
				TotalCount = totalCount
			};

			return ServiceResult<PagedResultDto<DoctorDto>>.Success(pagedResult);
		}

		public async Task<ServiceResult<DoctorDto>> UpdateProfileAsync(
			UpdateDoctorProfileDto dto,
			string webRootPath)
		{
			var doctorRepo = _unitOfWork.Repository<Doctor>();
			var doctor = await doctorRepo.GetByIdAsync(dto.DoctorId);
			if (doctor == null)
				return ServiceResult<DoctorDto>.Failure("Doctor not found.");

			var user = await _userManager.FindByIdAsync(doctor.UserId);
			if (user == null)
				return ServiceResult<DoctorDto>.Failure("Associated user account not found.");

			var specExists = await _unitOfWork.Repository<Specialization>()
				.AnyAsync(s => s.SpecializationId == dto.SpecializationId && s.IsActive);
			if (!specExists)
				return ServiceResult<DoctorDto>.Failure("Selected specialization is invalid.");

			// update profile pic
			if (dto.ProfileImage != null && dto.ProfileImage.Length > 0)
			{
				var imagePath = await SaveFileAsync(dto.ProfileImage, webRootPath, "uploads/doctors/profiles");
				doctor.ProfileImageUrl = imagePath;
			}

			// Update  ApplicationUser
			user.FullName = dto.FullName.Trim();
			if (!string.Equals(user.PhoneNumber, dto.PhoneNumber.Trim(), StringComparison.Ordinal))
                user.PhoneNumberConfirmed = false;
            user.PhoneNumber = dto.PhoneNumber.Trim();
			user.UpdatedAt = DateTime.UtcNow;
			await _userManager.UpdateAsync(user);

			// Update Doctor
			doctor.SpecializationId = dto.SpecializationId;
			doctor.Bio = dto.Bio?.Trim();
			doctor.ConsultationFee = dto.ConsultationFee;
			doctor.YearsOfExperience = dto.YearsOfExperience;
			doctor.ClinicAddress = dto.ClinicAddress.Trim();
			doctor.City = dto.City.Trim();
			doctor.AppointmentDuration = dto.AppointmentDuration;
			doctor.UpdatedAt = DateTime.UtcNow;

			doctorRepo.Update(doctor);
			await _unitOfWork.SaveChangesAsync();

			var updatedDto = await BuildDoctorDtoAsync(doctor);
			return ServiceResult<DoctorDto>.Success(updatedDto, "Doctor profile updated successfully.");
		}

		public async Task<ServiceResult<DoctorCertificateDto>> UploadCertificateAsync(
			UploadCertificateDto dto,
			string webRootPath)
		{
			var doctor = await _unitOfWork.Repository<Doctor>().GetByIdAsync(dto.DoctorId);
			if (doctor == null)
				return ServiceResult<DoctorCertificateDto>.Failure("Doctor not found.");

			if (dto.CertificateFile == null || dto.CertificateFile.Length == 0)
				return ServiceResult<DoctorCertificateDto>.Failure("Certificate file is required.");

			var filePath = (await _secureFiles.SaveAsync(dto.CertificateFile, "certificates")).RelativePath;

			var certificate = new DoctorCertificate
			{
				DoctorId = dto.DoctorId,
				CertificateName = dto.CertificateName.Trim(),
				IssuingOrganization = dto.IssuingOrganization.Trim(),
				FilePath = filePath,
				IssueDate = dto.IssueDate,
				ExpiryDate = dto.ExpiryDate,
				IsVerified = false,
				UploadedAt = DateTime.UtcNow
			};

			await _unitOfWork.Repository<DoctorCertificate>().AddAsync(certificate);
			await _unitOfWork.SaveChangesAsync();

			return ServiceResult<DoctorCertificateDto>.Success(
				MapCertificateToDto(certificate),
				"Certificate uploaded successfully.");
		}

		public async Task<ServiceResult<bool>> DeleteCertificateAsync(int certificateId, int doctorId)
		{
			var repo = _unitOfWork.Repository<DoctorCertificate>();
			var certificate = await repo.FirstOrDefaultAsync(
				c => c.CertificateId == certificateId && c.DoctorId == doctorId);

			if (certificate == null)
				return ServiceResult<bool>.Failure("Certificate not found.");

			repo.Remove(certificate);
			await _unitOfWork.SaveChangesAsync();

			return ServiceResult<bool>.Success(true, "Certificate deleted successfully.");
		}

		// ========================
		// Helpers
		// ========================

		private async Task<DoctorDto> BuildDoctorDtoAsync(Doctor doctor)
		{
			var user = await _userManager.FindByIdAsync(doctor.UserId);
			var spec = await _unitOfWork.Repository<Specialization>().GetByIdAsync(doctor.SpecializationId);
			var certs = await _unitOfWork.Repository<DoctorCertificate>()
				.FindAsync(c => c.DoctorId == doctor.DoctorId);

			return MapToDto(
				doctor,
				user,
				spec?.Name ?? string.Empty,
				certs.Select(MapCertificateToDto).ToList());
		}

		private static Task<string> SaveFileAsync(IFormFile file, string webRootPath, string relativeFolder) =>
            MediCare.Services.Security.SafePublicImage.SaveAsync(file, webRootPath, relativeFolder);

		private static DoctorDto MapToDto(
			Doctor d,
			ApplicationUser? user,
			string specName,
			List<DoctorCertificateDto> certs) => new()
			{
				DoctorId = d.DoctorId,
				UserId = d.UserId,
				FullName = user?.FullName ?? string.Empty,
				Email = user?.Email ?? string.Empty,
				PhoneNumber = user?.PhoneNumber,
				SpecializationId = d.SpecializationId,
				SpecializationName = specName,
				Bio = d.Bio,
				ConsultationFee = d.ConsultationFee,
				ProfileImageUrl = d.ProfileImageUrl,
				LicenseNumber = d.LicenseNumber,
				YearsOfExperience = d.YearsOfExperience,
				ClinicAddress = d.ClinicAddress,
				City = d.City,
				AppointmentDuration = d.AppointmentDuration,
				ApprovalStatus = d.ApprovalStatus,
				IsActive = d.IsActive,
                IsAvailable = d.IsAvailable,
				Certificates = certs
			};

		private static DoctorCertificateDto MapCertificateToDto(DoctorCertificate c) => new()
		{
			CertificateId = c.CertificateId,
			DoctorId = c.DoctorId,
			CertificateName = c.CertificateName,
			IssuingOrganization = c.IssuingOrganization,
			FilePath = $"/api/certificates/{c.CertificateId}/download",
			IssueDate = c.IssueDate,
			ExpiryDate = c.ExpiryDate,
			IsVerified = c.IsVerified,
			VerifiedAt = c.VerifiedAt,
			UploadedAt = c.UploadedAt
		};
	}
}