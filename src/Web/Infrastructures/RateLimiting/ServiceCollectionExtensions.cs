using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace FTI.SQMS.Web.Infrastructures.RateLimiting;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<RateLimitingOptions>()
            .Bind(configuration.GetSection(RateLimitingOptions.SectionName));

        services.AddRateLimiter(_ => { });

        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitingOptions>>((limiter, settings) =>
            {
                RateLimitingOptions limits = settings.Value;

                limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                limiter.OnRejected = OnRejectedAsync;

                AddTokenBucketPolicy(limiter, RateLimitingPolicies.LowRateAuth, limits.LowRateAuth);
                AddTokenBucketPolicy(limiter, RateLimitingPolicies.MediumRateAuth, limits.MediumRateAuth);
                AddTokenBucketPolicy(limiter, RateLimitingPolicies.HighRateAuth, limits.HighRateAuth);

                AddTokenBucketPolicy(limiter, RateLimitingPolicies.LowRateResource, limits.LowRateResource);
                AddTokenBucketPolicy(limiter, RateLimitingPolicies.MediumRateResource, limits.MediumRateResource);
                AddTokenBucketPolicy(limiter, RateLimitingPolicies.HighRateResource, limits.HighRateResource);
            });

        return services;
    }

    private static void AddTokenBucketPolicy(
        RateLimiterOptions limiter,
        string policyName,
        TokenBucketOptions bucket)
    {
        limiter.AddPolicy(policyName, httpContext =>
            RateLimitPartition.GetTokenBucketLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new TokenBucketRateLimiterOptions
                {
                    TokenLimit = bucket.TokenLimit,
                    TokensPerPeriod = bucket.TokensPerPeriod,
                    ReplenishmentPeriod = TimeSpan.FromSeconds(bucket.ReplenishmentPeriodInSeconds),
                    QueueLimit = bucket.QueueLimit,
                    AutoReplenishment = true
                }));
    }

    private static ValueTask OnRejectedAsync(
        OnRejectedContext context,
        CancellationToken cancellationToken)
    {
        HttpContext httpContext = context.HttpContext;

        var retryAfterSeconds = 60;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
        {
            retryAfterSeconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
        }

        httpContext.Response.Headers.RetryAfter =
            retryAfterSeconds.ToString(CultureInfo.InvariantCulture);

        if (HttpMethods.IsPost(httpContext.Request.Method))
        {
            ITempDataDictionary tempData = httpContext.RequestServices
                .GetRequiredService<ITempDataDictionaryFactory>()
                .GetTempData(httpContext);

            tempData["RateLimitMessage"] =
                $"Terlalu banyak percobaan. Coba lagi dalam {retryAfterSeconds} detik.";
            tempData.Save();

            httpContext.Response.StatusCode = StatusCodes.Status303SeeOther;
            httpContext.Response.Headers.Location =
                httpContext.Request.Path + httpContext.Request.QueryString;
        }
        else
        {
            httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        }

        return ValueTask.CompletedTask;
    }
}