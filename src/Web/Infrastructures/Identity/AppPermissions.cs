

using System.Reflection;

namespace FTI.SQMS.Web.Infrastructures.Identity;

internal static class AppPermissions
{
    public const string ClaimType = "permission";
    public const string DepartmentClaimType = "department_code";

    public static class Dashboard
    {
        public const string Read = "dashboard.read";
        public const string Export = "dashboard.export";
    }

    public static class Queues
    {
        public const string Read = "queues.read";
        public const string Call = "queues.call";
        public const string ManageDesk = "queues.manage_desk";
        public const string Export = "queues.export";
    }

    public static class Deanery
    {
        public const string ReadAll = "deanery.read_all";
        public const string Override = "deanery.override";
    }

    public static class Devices
    {
        public const string Read = "devices.read";
    }

    public static class Setting
    {
        public const string ReadAllProfile = "setting.read_all_profile";
        public const string EditAllProfile = "setting.edit_all_profile";
        public const string ReadMyProfile = "setting.read_my_profile";
        public const string EditMyProfile = "setting.edit_my_profile";

        public const string ReadMyLoginAndSecurity = "setting.read_my_login_and_security";
        public const string EditMyLoginAndSecurity = "setting.edit_my_login_and_security";

        public const string ReadLogActivity = "setting.read_log_activity";
        public const string ExportLogActivity = "setting.export_log_activity";
    }

    public static IReadOnlySet<string> All { get; } = typeof(AppPermissions)
        .GetNestedTypes(BindingFlags.Public)
        .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static))
        .Where(f => f.IsLiteral && f.FieldType == typeof(string))
        .Select(f => (string)f.GetRawConstantValue()!)
        .ToHashSet();
}