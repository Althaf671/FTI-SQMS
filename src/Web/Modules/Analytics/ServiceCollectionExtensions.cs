using FTI.SQMS.Web.Modules.Analytics.Interfaces;
using FTI.SQMS.Web.Modules.Analytics.Services;

namespace FTI.SQMS.Web.Modules.Analytics;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAnalyticsModule(this IServiceCollection services)
    {
        services.AddScoped<IAnalyticsQueryService, AnalyticsQueryService>();
        return services;
    }
}
