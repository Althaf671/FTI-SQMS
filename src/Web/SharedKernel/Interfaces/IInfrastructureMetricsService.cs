using FTI.SQMS.Web.Infrastructures.Observability;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IInfrastructureMetricsService
{
    public Task<InfrastructureSnapshot> GetSnapshotAsync(
        CancellationToken cancellationToken);
}