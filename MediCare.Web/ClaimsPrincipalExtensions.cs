using System.Security.Claims;
using MediCare.Services;

namespace MediCare.Web;

public static class ClaimsPrincipalExtensions
{
    public static string GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException();

    public static UserContext ToContext(this ClaimsPrincipal user)
    {
        var role = user.IsInRole(Roles.Admin) ? Roles.Admin
                 : user.IsInRole(Roles.Doctor) ? Roles.Doctor
                 : user.IsInRole(Roles.Patient) ? Roles.Patient
                 : string.Empty;
        return new UserContext(user.GetUserId(), role);
    }
}
