using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Interfaces;
using MediCare.Services.DTOs.Auth;
using MediCare.Services.DTOs.Common;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Services.Implementations
{
    public class AuthService : MediCare.Services.Interfaces.IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IUnitOfWork _unitOfWork;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IUnitOfWork unitOfWork)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<string>> RegisterPatientAsync(RegisterPatientDto dto)
        {
            await using var transaction =
               await _unitOfWork.BeginTransactionAsync();

            var existingUser = await _userManager.FindByEmailAsync(dto.Email);
            if (existingUser != null)
                return ServiceResult<string>.Failure("Email is already registered.");

            var user = new ApplicationUser
            {
                UserName = dto.Email,
                Email = dto.Email,
                FullName = dto.FullName.Trim(),
                PhoneNumber = dto.PhoneNumber.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, dto.Password);
            if (!createResult.Succeeded)
                return ServiceResult<string>.Failure(
                    "Registration failed.",
                    createResult.Errors.Select(e => e.Description));

            await _userManager.AddToRoleAsync(user, "Patient");

            var patient = new Patient
            {
                UserId = user.Id,
                DateOfBirth = dto.DateOfBirth,
                Gender = dto.Gender,
                City = dto.City?.Trim(),
                Address = dto.Address?.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Repository<Patient>().AddAsync(patient);
            await _unitOfWork.SaveChangesAsync();

            var emailToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            await transaction.CommitAsync();
            return ServiceResult<string>.Success(emailToken, "Patient registered successfully.");
        }

        public async Task<ServiceResult<string>> RegisterDoctorAsync(RegisterDoctorDto dto)
        {
            await using var transaction =
                  await _unitOfWork.BeginTransactionAsync();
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
                IsActive = false, 
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, dto.Password);
            if (!createResult.Succeeded)
                return ServiceResult<string>.Failure(
                    "Registration failed.",
                    createResult.Errors.Select(e => e.Description));


            var roleResult = await _userManager
                .AddToRoleAsync(user, "Doctor");

            if (!roleResult.Succeeded)
            {
                return ServiceResult<string>.Failure(
                    "Role assignment failed.",
                    roleResult.Errors.Select(e => e.Description));
            }

            var doctor = new Doctor
            {
                UserId = user.Id,
                SpecializationId = dto.SpecializationId,
                LicenseNumber = dto.LicenseNumber.Trim(),
                YearsOfExperience = dto.YearsOfExperience,
                ConsultationFee = dto.ConsultationFee,
                ClinicAddress = dto.ClinicAddress.Trim(),
                City = dto.City.Trim(),
                Bio = dto.Bio?.Trim(),
                ApprovalStatus = DoctorApprovalStatus.Pending,
                RegistrationSource = RegistrationSource.SelfRegistration,
                IsActive = false,
                CreatedAt = DateTime.UtcNow
            };


            await _unitOfWork.Repository<Doctor>().AddAsync(doctor);
            await _unitOfWork.SaveChangesAsync();

            var emailToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            await transaction.CommitAsync();
            return ServiceResult<string>.Success(
                emailToken,
                "Doctor registered successfully. Your account is pending admin approval.");
        }


        public async Task<ServiceResult<string>> LoginAsync(LoginDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);

            if (user == null || !user.IsActive)
                return ServiceResult<string>.Failure(
                    "Invalid email or password.");

            var roles = await _userManager.GetRolesAsync(user);

            var validRoles = new[] { "Admin", "Doctor", "Patient" };

            var primaryRole = roles.FirstOrDefault(
                role => validRoles.Contains(role));

            if (primaryRole == null)
                return ServiceResult<string>.Failure(
                    "Invalid email or password.");

            var result = await _signInManager.PasswordSignInAsync(
                user,
                dto.Password,
                dto.RememberMe,
                lockoutOnFailure: true);

            if (result.IsLockedOut)
                return ServiceResult<string>.Failure(
                    "Account is locked. Try again later.");

            if (!result.Succeeded)
                return ServiceResult<string>.Failure(
                    "Invalid email or password.");

            return ServiceResult<string>.Success(
                primaryRole,
                "Logged in successfully.");
        }


        public async Task LogoutAsync()
        {
            await _signInManager.SignOutAsync();
        }

        public async Task<ServiceResult<bool>> ConfirmEmailAsync(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return ServiceResult<bool>.Failure("User not found.");

            var result = await _userManager.ConfirmEmailAsync(user, token);
            if (!result.Succeeded)
                return ServiceResult<bool>.Failure("Email confirmation failed or token expired.");

            return ServiceResult<bool>.Success(true, "Email confirmed successfully.");
        }

        public async Task<ServiceResult<string>> GeneratePasswordResetTokenAsync(ForgotPasswordDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return ServiceResult<string>.Failure("If the email exists, a reset link will be sent.");

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            return ServiceResult<string>.Success(token, "Password reset token generated.");
        }

        public async Task<ServiceResult<bool>> ResetPasswordAsync(ResetPasswordDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return ServiceResult<bool>.Failure("Invalid request.");

            var result = await _userManager.ResetPasswordAsync(user, dto.Token, dto.NewPassword);
            if (!result.Succeeded)
                return ServiceResult<bool>.Failure(
                    "Password reset failed.",
                    result.Errors.Select(e => e.Description));

            return ServiceResult<bool>.Success(true, "Password has been reset successfully.");
        }
    }
}