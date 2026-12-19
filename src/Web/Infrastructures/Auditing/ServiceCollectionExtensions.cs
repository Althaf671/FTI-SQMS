

using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Infrastructures.Auditing;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAuditingInfrastructure(
        this IServiceCollection services)
    {
        services.AddScoped<IAuditLogger, AuditLogger>();
        services.AddScoped<AuditSaveChangesInterceptor>();

        return services;
    }
}