using System.Security.Claims;
using System.Text;
using MediCare.Services.DTOs;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MediCare.Web.Security;

public class JwtSettings
{
    /// <summary>Signing key, at least 32 characters. Keep the real one out of git (user-secrets / environment variable).</summary>
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "MediCare";
    public string Audience { get; set; } = "MediCare.Clients";
    public int ExpiryMinutes { get; set; } = 120;
}

public interface IJwtTokenService
{
    LoginResponseDto Create(AuthUserDto user);
}

/// <summary>Creates the JWT returned by POST /api/auth/login (free: only Microsoft.IdentityModel, no paid library).</summary>
public class JwtTokenService(IOptions<JwtSettings> options) : IJwtTokenService
{
    public LoginResponseDto Create(AuthUserDto user)
    {
        var s = options.Value;
        var expires = DateTime.UtcNow.AddMinutes(s.ExpiryMinutes);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email)
        };
        claims.AddRange(user.Roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = s.Issuer,
            Audience = s.Audience,
            Expires = expires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(s.Key)), SecurityAlgorithms.HmacSha256)
        });

        return new LoginResponseDto(user, token, expires);
    }
}
