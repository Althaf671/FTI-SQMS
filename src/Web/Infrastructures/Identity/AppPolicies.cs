

using Microsoft.AspNetCore.Authorization;

namespace FTI.SQMS.Web.Infrastructures.Identity;

internal static class AppPolicies
{
    public const string SuperAdminOnly = nameof(SuperAdminOnly);
    public const string VendorOnly = nameof(VendorOnly);

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(SuperAdminOnly, p => p.RequireRole(AppRoles.SuperAdmin));
        options.AddPolicy(VendorOnly, p => p.RequireRole(AppRoles.Vendor));
    }
}