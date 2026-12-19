using Microsoft.Extensions.Options;

namespace FTI.SQMS.Web.Infrastructures.Mqtt;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMqttInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Options binding and validation
        services.AddOptions<MqttOptions>()
            .Bind(configuration.GetSection(MqttOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Options unwrapping
        services.AddSingleton(serviceProvider =>
            serviceProvider.GetRequiredService<IOptions<MqttOptions>>().Value);

        services.AddHostedService<KioskMqttWorker>();

        return services;
    }
}