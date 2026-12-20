using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Infrastructures.MachineLearning;

internal static class ServiceCollectionExtension
{
    public static IServiceCollection AddMachineLearningInfrastructure(
        this IServiceCollection services)
    {
        services.AddSingleton<IWaitTimePredictor, WaitTimePredictor>();
        services.AddHostedService<WaitTimeRetrainWorker>();

        return services;
    }
}
