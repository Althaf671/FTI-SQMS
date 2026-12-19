namespace FTI.SQMS.Web.Infrastructures.Identity;

public static class AppRoles
{
    public const string Vendor = nameof(Vendor);
    public const string SuperAdmin = nameof(SuperAdmin);
    public const string Admin = nameof(Admin);

    public static readonly string[] AllAdmin =
    [
        SuperAdmin,
        Admin
    ];

    public static readonly string[] All =
    [
        .. AllAdmin,
        Vendor
    ];
}