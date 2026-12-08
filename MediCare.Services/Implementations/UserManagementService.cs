using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Interfaces;
using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Doctors;
using MediCare.Services.DTOs.Users;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Services.Implementations
{
    public class UserManagementService : IUserManagementService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUnitOfWork _unitOfWork;

        public UserManagementService(
            UserManager<ApplicationUser> userManager,
            IUnitOfWork unitOfWork)
        {
            _userManager = userManager;
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<IEnumerable<UserSummaryDto>>> GetAllUsersAsync(string? role = null)
        {
            var users = string.IsNullOrWhiteSpace(role)
                ? _userManager.Users.ToList()
                : (await _userManager.GetUsersInRoleAsync(role)).ToList();

            var result = new List<UserSummaryDto>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                result.Add(new UserSummaryDto
                {
                    UserId = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? string.Empty,
                    PhoneNumber = user.PhoneNumber,
                    Role = roles.FirstOrDefault() ?? string.Empty,
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt
                });
            }

            return ServiceResult<IEnumerable<UserSummaryDto>>.Success(
                result.OrderByDescending(u => u.CreatedAt));
        }

        public async Task<ServiceResult<bool>> ToggleUserActiveStatusAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return ServiceResult<bool>.Failure("User not found.");

            user.IsActive = !user.IsActive;
            user.UpdatedAt = DateTime.UtcNow;

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
                return ServiceResult<bool>.Failure("Failed to update user status.");

            // لو المستخدم دكتور، نحدّث حالة التفعيل في جدول Doctors كمان
            var doctorRepo = _unitOfWork.Repository<Doctor>();
            var doctor = await doctorRepo.FirstOrDefaultAsync(d => d.UserId == userId);
            if (doctor != null)
            {
                doctor.IsActive = user.IsActive;
                doctor.UpdatedAt = DateTime.UtcNow;
                doctorRepo.Update(doctor);
                await _unitOfWork.SaveChangesAsync();
            }

            var statusText = user.IsActive ? "activated" : "deactivated";
            return ServiceResult<bool>.Success(user.IsActive, $"Account {statusText} successfully.");
        }

        public async Task<ServiceResult<IEnumerable<DoctorDto>>> GetPendingDoctorsAsync()
        {
            var pendingDoctors = await _unitOfWork.Repository<Doctor>()
                .FindAsync(d => d.ApprovalStatus == DoctorApprovalStatus.Pending);

            var specs = (await _unitOfWork.Repository<Specialization>().GetAllAsync())
                .ToDictionary(s => s.SpecializationId, s => s.Name);

            var dtos = new List<DoctorDto>();
            foreach (var doc in pendingDoctors)
            {
                var user = await _userManager.FindByIdAsync(doc.UserId);
                var certs = await _unitOfWork.Repository<DoctorCertificate>()
                    .FindAsync(c => c.DoctorId == doc.DoctorId);

                dtos.Add(new DoctorDto
                {
                    DoctorId = doc.DoctorId,
                    UserId = doc.UserId,
                    FullName = user?.FullName ?? string.Empty,
                    Email = user?.Email ?? string.Empty,
                    PhoneNumber = user?.PhoneNumber,
                    SpecializationId = doc.SpecializationId,
                    SpecializationName = specs.GetValueOrDefault(doc.SpecializationId, string.Empty),
                    LicenseNumber = doc.LicenseNumber,
                    YearsOfExperience = doc.YearsOfExperience,
                    ConsultationFee = doc.ConsultationFee,
                    ClinicAddress = doc.ClinicAddress,
                    City = doc.City,
                    ApprovalStatus = doc.ApprovalStatus,
                    IsActive = doc.IsActive,
                    Certificates = certs.Select(c => new DoctorCertificateDto
                    {
                        CertificateId = c.CertificateId,
                        DoctorId = c.DoctorId,
                        CertificateName = c.CertificateName,
                        IssuingOrganization = c.IssuingOrganization,
                        FilePath = c.FilePath,
                        IssueDate = c.IssueDate,
                        ExpiryDate = c.ExpiryDate,
                        IsVerified = c.IsVerified,
                        VerifiedAt = c.VerifiedAt,
                        UploadedAt = c.UploadedAt
                    }).ToList()
                });
            }

            return ServiceResult<IEnumerable<DoctorDto>>.Success(dtos);
        }

        public async Task<ServiceResult<bool>> ApproveDoctorAsync(int doctorId, string adminUserId)
        {
            var doctorRepo = _unitOfWork.Repository<Doctor>();
            var doctor = await doctorRepo.GetByIdAsync(doctorId);
            if (doctor == null)
                return ServiceResult<bool>.Failure("Doctor not found.");

            var user = await _userManager.FindByIdAsync(doctor.UserId);
            if (user == null)
                return ServiceResult<bool>.Failure("Associated user account not found.");

            doctor.ApprovalStatus = DoctorApprovalStatus.Approved;
            doctor.IsActive = true;
            doctor.ApprovedBy = adminUserId;
            doctor.ApprovedAt = DateTime.UtcNow;
            doctor.RejectionReason = null;
            doctor.UpdatedAt = DateTime.UtcNow;

            doctorRepo.Update(doctor);

            user.IsActive = true;
            user.UpdatedAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();

            return ServiceResult<bool>.Success(true, "Doctor approved and activated successfully.");
        }

        public async Task<ServiceResult<bool>> RejectDoctorAsync(RejectDoctorDto dto, string adminUserId)
        {
            var doctorRepo = _unitOfWork.Repository<Doctor>();
            var doctor = await doctorRepo.GetByIdAsync(dto.DoctorId);
            if (doctor == null)
                return ServiceResult<bool>.Failure("Doctor not found.");

            var user = await _userManager.FindByIdAsync(doctor.UserId);

            doctor.ApprovalStatus = DoctorApprovalStatus.Rejected;
            doctor.IsActive = false;
            doctor.ApprovedBy = adminUserId;
            doctor.RejectionReason = dto.RejectionReason.Trim();
            doctor.UpdatedAt = DateTime.UtcNow;

            doctorRepo.Update(doctor);

            if (user != null)
            {
                user.IsActive = false;
                user.UpdatedAt = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);
            }

            await _unitOfWork.SaveChangesAsync();

            return ServiceResult<bool>.Success(true, "Doctor application rejected.");
        }

        public async Task<ServiceResult<bool>> VerifyCertificateAsync(int certificateId, string adminUserId)
        {
            var repo = _unitOfWork.Repository<DoctorCertificate>();
            var certificate = await repo.GetByIdAsync(certificateId);
            if (certificate == null)
                return ServiceResult<bool>.Failure("Certificate not found.");

            certificate.IsVerified = true;
            certificate.VerifiedBy = adminUserId;
            certificate.VerifiedAt = DateTime.UtcNow;

            repo.Update(certificate);
            await _unitOfWork.SaveChangesAsync();

            return ServiceResult<bool>.Success(true, "Certificate verified successfully.");
        }

        public async Task<ServiceResult<string>> InviteDoctorAsync(InviteDoctorDto dto, string adminUserId)
        {
            var existingUser = await _userManager.FindByEmailAsync(dto.Email);
            if (existingUser != null)
                return ServiceResult<string>.Failure("Email is already registered.");

            var specExists = await _unitOfWork.Repository<Specialization>()
                .AnyAsync(s => s.SpecializationId == dto.SpecializationId && s.IsActive);
            if (!specExists)
                return ServiceResult<string>.Failure("Selected specialization is invalid.");

            var user = new ApplicationUser
            {
                UserName = dto.Email,
                Email = dto.Email,
                FullName = dto.FullName.Trim(),
                PhoneNumber = dto.PhoneNumber.Trim(),
                EmailConfirmed = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Creating doc acc with temporary password
            var tempPassword = $"Doc@{Guid.NewGuid().ToString("N")[..8]}1!";
            var createResult = await _userManager.CreateAsync(user, tempPassword);
            if (!createResult.Succeeded)
                return ServiceResult<string>.Failure(
                    "Failed to create doctor account.",
                    createResult.Errors.Select(e => e.Description));

            await _userManager.AddToRoleAsync(user, "Doctor");

            var doctor = new Doctor
            {
                UserId = user.Id,
                SpecializationId = dto.SpecializationId,
                LicenseNumber = dto.LicenseNumber.Trim(),
                YearsOfExperience = dto.YearsOfExperience,
                ConsultationFee = dto.ConsultationFee,
                ClinicAddress = dto.ClinicAddress.Trim(),
                City = dto.City.Trim(),
                ApprovalStatus = DoctorApprovalStatus.Approved,
                RegistrationSource = RegistrationSource.AdminCreated,
                IsActive = true,
                ApprovedBy = adminUserId,
                ApprovedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Repository<Doctor>().AddAsync(doctor);
            await _unitOfWork.SaveChangesAsync();

            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
            return ServiceResult<string>.Success(resetToken, "Doctor invited and account created successfully.");
        }
    }
}