

namespace FTI.SQMS.Web.Infrastructures.RateLimiting;

internal sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public TokenBucketOptions LowRateAuth { get; set; } = new();
    public TokenBucketOptions MediumRateAuth { get; set; } = new();
    public TokenBucketOptions HighRateAuth { get; set; } = new();

    public TokenBucketOptions LowRateResource { get; set; } = new();
    public TokenBucketOptions MediumRateResource { get; set; } = new();
    public TokenBucketOptions HighRateResource { get; set; } = new();
}

internal sealed class TokenBucketOptions
{
    public int TokenLimit { get; set; }
    public int TokensPerPeriod { get; set; }
    public int ReplenishmentPeriodInSeconds { get; set; }
    public int QueueLimit { get; set; }
}