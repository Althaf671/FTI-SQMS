using FTI.SQMS.Web.Modules.Queues.Interfaces;
using FTI.SQMS.Web.Modules.Queues.Services;

namespace FTI.SQMS.Web.Modules.Queues;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddQueuesModule(this IServiceCollection services)
    {
        services.AddScoped<IQueueService, QueueService>();
        services.AddScoped<IQueuesQueryService, QueuesQueryService>();
        return services;
    }
}
