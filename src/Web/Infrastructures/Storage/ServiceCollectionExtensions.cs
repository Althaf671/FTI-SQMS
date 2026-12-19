using FTI.SQMS.Web.Infrastructures.Storage.Handlers;
using FTI.SQMS.Web.Infrastructures.Storage.Workers;
using FTI.SQMS.Web.SharedKernel.Events;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.Extensions.Options;

namespace FTI.SQMS.Web.Infrastructures.Storage;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Options binding and validation
        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Options unwrapping
        services.AddSingleton(serviceProvider =>
            serviceProvider.GetRequiredService<IOptions<StorageOptions>>().Value);

        services.AddHostedService<FileRetentionWorker>();
        services.AddScoped<IDomainEventHandler<FileMarkedForDeletionEvent>, FileMarkedForDeletionHandler>();

        return services;
    }
}