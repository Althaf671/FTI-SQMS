using FTI.SQMS.Web.SharedKernel.Abstractions;

namespace FTI.SQMS.Web.Modules.Devices.Interfaces;

public interface IDevicesCommandService
{
    public Task<Result> RecordHeartbeatAsync(
        string deviceCode,
        string? metadataJson,
        CancellationToken cancellationToken);

    public Task<Result> MarkOfflineAsync(
        string deviceCode,
        CancellationToken cancellationToken);
}
