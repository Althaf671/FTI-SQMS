using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Infrastructures.FeatureFlags;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFeatureFlags(
        this IServiceCollection services)
    {
        services.AddScoped<IFeatureFlagService, FeatureFlagService>();
        return services;
    }
}