using FTI.SQMS.Web.Infrastructures.FeatureFlags;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IFeatureFlagService
{
    internal Task<IReadOnlyList<FeatureFlag>> GetAllAsync(
        CancellationToken cancellationToken);

    public Task<bool> IsEnabledAsync(
        string key,
        CancellationToken cancellationToken);

    public Task<bool> SetEnabledAsync(
        string key,
        bool isEnabled,
        string? updatedBy,
        CancellationToken cancellationToken);

    public Task SeedDefaultAsync(
        CancellationToken cancellationToken);
}