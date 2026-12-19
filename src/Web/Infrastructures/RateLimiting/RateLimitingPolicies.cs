

namespace FTI.SQMS.Web.Infrastructures.RateLimiting;

internal static class RateLimitingPolicies
{
    public const string LowRateAuth = nameof(LowRateAuth);
    public const string MediumRateAuth = nameof(MediumRateAuth);
    public const string HighRateAuth = nameof(HighRateAuth);

    public const string LowRateResource = nameof(LowRateResource);
    public const string MediumRateResource = nameof(MediumRateResource);
    public const string HighRateResource = nameof(HighRateResource);
}