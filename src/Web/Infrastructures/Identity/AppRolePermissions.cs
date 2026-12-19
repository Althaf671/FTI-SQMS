namespace FTI.SQMS.Web.Infrastructures.Identity;

internal static class AppRolePermissions
{
    private static readonly string[] Common =
    [
        AppPermissions.Dashboard.Read,
        AppPermissions.Setting.ReadMyProfile,
        AppPermissions.Setting.EditMyProfile,
        AppPermissions.Setting.ReadMyLoginAndSecurity,
        AppPermissions.Setting.EditMyLoginAndSecurity,
    ];

    private static string[] Module(string prefix) =>
        [.. Common, .. AppPermissions.All.Where(p => p.StartsWith(prefix + "."))];

    public static IReadOnlyDictionary<string, string[]> ByRole { get; } =
        new Dictionary<string, string[]>
        {
            [AppRoles.Admin] = Module("queues")
        };
}