using FTI.SQMS.Web.Modules.Devices.Interfaces;
using FTI.SQMS.Web.Modules.Devices.Services;

namespace FTI.SQMS.Web.Modules.Devices;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDevicesModule(this IServiceCollection services)
    {
        services.AddScoped<IDevicesCommandService, DevicesCommandService>();
        services.AddScoped<IDevicesQueryService, DevicesQueryService>();
        return services;
    }
}
