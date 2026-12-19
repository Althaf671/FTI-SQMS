

namespace FTI.SQMS.Web.Infrastructures.Identity.Options;

internal sealed class IdentitySettingsOptions
{
    public const string SectionName = "Identity";

    public LockoutSettings Lockout { get; init; } = new();
    public PasswordSettings Password { get; init; } = new();
    public UserSettings User { get; init; } = new();
    public SignInSettings SignIn { get; init; } = new();

    public sealed class LockoutSettings
    {
        public int MaxFailedAccessAttempts { get; init; } = 10;
        public int DefaultLockoutTimeSpanInMinutes { get; init; } = 15;
        public bool AllowedForNewUsers { get; init; } = true;
    }

    public sealed class PasswordSettings
    {
        public int RequiredLength { get; init; } = 12;
        public int RequiredUniqueChars { get; init; } = 1;
        public bool RequireUppercase { get; init; } = true;
        public bool RequireLowercase { get; init; } = true;
        public bool RequireNonAlphanumeric { get; init; } = true;
        public bool RequireDigit { get; init; } = true;
    }

    public sealed class UserSettings
    {
        public bool RequireUniqueEmail { get; init; } = true;
    }

    public sealed class SignInSettings
    {
        public bool RequireConfirmedEmail { get; init; } = true;
        public bool RequireConfirmedPhoneNumber { get; init; }
    }
}