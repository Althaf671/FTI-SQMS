using FTI.SQMS.Web.Modules.Devices.Common.Enums;
using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Extensions;

namespace FTI.SQMS.Web.Modules.Devices.Domain;

internal sealed class KioskDevice : EntityBase
{
    public string DeviceCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Location { get; private set; } = string.Empty;
    public bool IsSimulated { get; private set; }
    public DeviceStatus Status { get; private set; }
    public DateTimeOffset? LastHeartbeatAt { get; private set; }
    public string? MetadataJson { get; private set; }

    private KioskDevice() { }

    private KioskDevice(
        string id,
        string deviceCode,
        string name,
        string location,
        bool isSimulated,
        DeviceStatus status,
        DateTimeOffset? lastHeartbeatAt,
        string? metadataJson) : base(id)
    {
        DeviceCode = deviceCode;
        Name = name;
        Location = location;
        IsSimulated = isSimulated;
        Status = status;
        LastHeartbeatAt = lastHeartbeatAt;
        MetadataJson = metadataJson;
    }

    public static Result<KioskDevice> Create(
        string deviceCode,
        string name,
        string location,
        bool isSimulated)
    {
        var validated = Validate();
        if (validated.IsFailure)
            return Result<KioskDevice>.Failure(validated.Error);

        return Result<KioskDevice>.Success(
            new KioskDevice(
                id: Ulid.NewUlid().ToString(),
                deviceCode: deviceCode.Trim().ToUpperInvariant(),
                name: name.Trim().ToPascalCaseWithSpaces(),
                location: location.Trim(),
                isSimulated: isSimulated,
                status: DeviceStatus.Offline,
                lastHeartbeatAt: null,
                metadataJson: null));
    }

    public Result UpdateDetails(string name, string location)
    {
        name = name.Trim().ToPascalCaseWithSpaces();
        location = location.Trim();

        if (string.Equals(Name, name) && string.Equals(Location, location))
            return Result.Idempotance;

        Name = name;
        Location = location;

        MarkAsUpdated();

        return Result.Success;
    }

    public Result RecordHeartbeat(string? metadataJson = null)
    {
        Status = DeviceStatus.Online;
        LastHeartbeatAt = DateTimeOffset.UtcNow;

        if (!string.IsNullOrWhiteSpace(metadataJson))
            MetadataJson = metadataJson.Trim();

        MarkAsUpdated();

        return Result.Success;
    }

    public Result MarkOffline()
    {
        if (Status == DeviceStatus.Offline)
            return Result.Idempotance;

        Status = DeviceStatus.Offline;

        MarkAsUpdated();

        return Result.Success;
    }

    private static Result Validate()
    {
        return Result.Success;
    }
}
