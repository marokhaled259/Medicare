using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.DTOs;
using MediCare.Services.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

public interface IAuthService
{
    Task<AuthUserDto> RegisterPatientAsync(RegisterPatientDto dto);
    Task<AuthUserDto> RegisterDoctorAsync(RegisterDoctorDto dto);
    Task<AuthUserDto> LoginAsync(LoginDto dto);
    Task LogoutAsync();
    Task<AuthUserDto> GetCurrentAsync(string userId);
}

/// <summary>Cookie-based authentication on top of ASP.NET Core Identity.</summary>
public class AuthService(
    MediCareDbContext db,
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    INotificationService notifications) : IAuthService
{
    public async Task<AuthUserDto> RegisterPatientAsync(RegisterPatientDto dto)
    {
        var user = await CreateUserAsync(dto.Email, dto.Password, dto.FullName, dto.PhoneNumber, Roles.Patient);
        try
        {
            db.Patients.Add(new Patient { UserId = user.Id, DateOfBirth = dto.DateOfBirth, Gender = dto.Gender });
            db.NotificationPreferences.Add(new NotificationPreference { UserId = user.Id });
            await db.SaveChangesAsync();
        }
        catch
        {
            await users.DeleteAsync(user); // don't leave a half-created account behind
            throw;
        }
        return new AuthUserDto(user.Id, user.Email!, user.FullName, [Roles.Patient]);
    }

    public async Task<AuthUserDto> RegisterDoctorAsync(RegisterDoctorDto dto)
    {
        if (!await db.Specializations.AnyAsync(s => s.SpecializationId == dto.SpecializationId && s.IsActive))
            throw new BadRequestException("Specialization not found.");

        var user = await CreateUserAsync(dto.Email, dto.Password, dto.FullName, dto.PhoneNumber, Roles.Doctor);
        try
        {
            db.Doctors.Add(new Doctor
            {
                UserId = user.Id,
                SpecializationId = dto.SpecializationId,
                LicenseNumber = dto.LicenseNumber,
                YearsOfExperience = dto.YearsOfExperience,
                ConsultationFee = dto.ConsultationFee,
                ClinicAddress = dto.ClinicAddress,
                City = dto.City,
                Bio = dto.Bio,
                ApprovalStatus = DoctorApprovalStatus.Pending,
                RegistrationSource = RegistrationSource.SelfRegistration,
                IsActive = false
            });
            db.NotificationPreferences.Add(new NotificationPreference { UserId = user.Id });
            await db.SaveChangesAsync();
        }
        catch
        {
            await users.DeleteAsync(user);
            throw;
        }

        // Tell the admins that a doctor is waiting for approval.
        foreach (var admin in await users.GetUsersInRoleAsync(Roles.Admin))
            await notifications.SendAsync(admin.Id, NotificationType.General,
                "New doctor registration", $"{dto.FullName} is waiting for approval.");

        return new AuthUserDto(user.Id, user.Email!, user.FullName, [Roles.Doctor]);
    }

    public async Task<AuthUserDto> LoginAsync(LoginDto dto)
    {
        var user = await users.FindByEmailAsync(dto.Email) ?? throw new UnauthorizedException();

        var check = await signIn.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: true);
        if (check.IsLockedOut) throw new ForbiddenException("Too many failed attempts. Try again later.");
        if (!check.Succeeded) throw new UnauthorizedException();
        if (!user.IsActive) throw new ForbiddenException("This account is suspended.");

        var roles = (await users.GetRolesAsync(user)).ToList();
        if (roles.Contains(Roles.Doctor))
        {
            var doctor = await db.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.UserId == user.Id);
            if (doctor?.ApprovalStatus == DoctorApprovalStatus.Pending)
                throw new ForbiddenException("Your account is waiting for admin approval.");
            if (doctor?.ApprovalStatus == DoctorApprovalStatus.Rejected)
                throw new ForbiddenException($"Your registration was rejected: {doctor.RejectionReason}");
        }

        await signIn.SignInAsync(user, isPersistent: false);
        return new AuthUserDto(user.Id, user.Email!, user.FullName, roles);
    }

    public Task LogoutAsync() => signIn.SignOutAsync();

    public async Task<AuthUserDto> GetCurrentAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId) ?? throw new NotFoundException("User not found.");
        return new AuthUserDto(user.Id, user.Email!, user.FullName, (await users.GetRolesAsync(user)).ToList());
    }

    private async Task<ApplicationUser> CreateUserAsync(string email, string password, string fullName, string? phone, string role)
    {
        var user = new ApplicationUser { UserName = email, Email = email, FullName = fullName, PhoneNumber = phone };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new BadRequestException(string.Join(" ", result.Errors.Select(e => e.Description)));

        await users.AddToRoleAsync(user, role);
        return user;
    }
}
