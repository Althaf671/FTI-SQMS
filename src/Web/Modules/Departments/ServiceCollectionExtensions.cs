using FTI.SQMS.Web.Modules.Departments.Interfaces;
using FTI.SQMS.Web.Modules.Departments.Services;

namespace FTI.SQMS.Web.Modules.Departments;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDepartmentsModule(this IServiceCollection services)
    {
        services.AddScoped<IDepartmentsCommandService, DepartmentsCommandService>();
        services.AddScoped<IDepartmentsQueryService, DepartmentsQueryService>();
        return services;
    }
}
