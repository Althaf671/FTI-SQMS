using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Infrastructures.Persistance;
using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Extensions;

internal static class DatabaseInitializationExtensions
{
    public static async Task InitializeDevelopmentDataAsync(
        this WebApplication app,
        CancellationToken cancellationToken = default)
    {
        using var scope = app.Services.CreateScope();

        var featureFlagService = scope.ServiceProvider.GetRequiredService<IFeatureFlagService>();
        await featureFlagService.SeedDefaultAsync(cancellationToken);

        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        var identitySeeder = scope.ServiceProvider.GetRequiredService<IdentitySeeder>();
        await identitySeeder.SeedAsync();

        var masterDataSeeder = scope.ServiceProvider.GetRequiredService<MasterDataSeeder>();
        await masterDataSeeder.SeedAsync(cancellationToken);
    }
}
