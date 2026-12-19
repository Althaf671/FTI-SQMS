using System.Security.Claims;
using FTI.SQMS.Web.Infrastructures.Identity;

namespace FTI.SQMS.Web.Extensions;

internal static class ClaimsPrincipalExtensions
{
    public static bool IsAdmin(this ClaimsPrincipal user) =>
        AppRoles.AllAdmin.Any(user.IsInRole);

    public static bool IsSuperAdmin(this ClaimsPrincipal user) =>
        user.IsInRole(AppRoles.SuperAdmin);

    public static bool HasPermissions(
        this ClaimsPrincipal user,
        string permission)
    {
        if (user.IsInRole(AppRoles.SuperAdmin))
            return true;

        return user.HasClaim(AppPermissions.ClaimType, permission);
    }
}