using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Middlewares;

internal sealed class FeatureGateMiddleware
{
    private static readonly (string PathPrefix, string FeatureKey)[] RouteGates =
    [
        ("/admin/dashboard/inquiries", "Inquiries"),
        ("/admin/dashboard/invoice-history", "Invoices"),
        ("/admin/dashboard/booking-schedule", "BookingSchedule"),
        ("/admin/dashboard/tickets", "Ticketing"),
        ("/admin/dashboard/studio-services", "StudioServices"),
        ("/admin/dashboard/settings/audit-log", "AuditLog"),
        ("/admin/dashboard/blog-portfolios", "BlogPortfolios")
    ];

    private RequestDelegate _next;

    public FeatureGateMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext httpContext,
        IFeatureFlagService featureFlags)
    {
        var path = httpContext.Request.Path.Value
            ?? string.Empty;

        foreach (var (prefix, featureKey) in RouteGates)
        {
            if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                var enabled = await featureFlags.IsEnabledAsync(
                    featureKey,
                    httpContext.RequestAborted);
                if (!enabled)
                {
                    httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }

                break;
            }
        }

        await _next(httpContext);
    }
}