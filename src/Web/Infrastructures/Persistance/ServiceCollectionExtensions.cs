using FTI.SQMS.Web.Infrastructures.Auditing;
using FTI.SQMS.Web.Infrastructures.Observability;
using FTI.SQMS.Web.Infrastructures.Outbox;
using FTI.SQMS.Web.Infrastructures.Persistance.Exceptions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Infrastructures.Persistance;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPersistance(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new ArgumentException("Database connection not found.");

        services.AddDbContext<IApplicationDbContext, ApplicationDbContext>((sp, options) =>
            options
                .UseNpgsql(connectionString)
                .AddInterceptors(new PostgresExceptionTranslatorInterceptor())
                .AddInterceptors(new OutboxSaveChangesInterceptor())
                .AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>())
                .AddInterceptors(sp.GetRequiredService<QueryMetricsInterceptor>()));

        services.AddScoped<MasterDataSeeder>();

        return services;
    }
}