using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Infrastructures.Persistance;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Extensions;

internal static class DatabaseInitializationExtensions
{
    public static async Task InitializeDevelopmentDataAsync(
        this WebApplication app,
        CancellationToken cancellationToken = default)
    {
        using var scope = app.Services.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);

        var featureFlagService = scope.ServiceProvider.GetRequiredService<IFeatureFlagService>();
        await featureFlagService.SeedDefaultAsync(cancellationToken);

        var identitySeeder = scope.ServiceProvider.GetRequiredService<IdentitySeeder>();
        await identitySeeder.SeedAsync();

        var masterDataSeeder = scope.ServiceProvider.GetRequiredService<MasterDataSeeder>();
        await masterDataSeeder.SeedAsync(cancellationToken);
    }
}
