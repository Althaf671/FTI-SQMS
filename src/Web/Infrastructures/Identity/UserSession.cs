using System.Net;

namespace FTI.SQMS.Web.Infrastructures.Identity;

internal sealed class UserSession
{
    // Main information
    public string Id { get; private set; } = string.Empty;
    public IPAddress? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public string DeviceLabel { get; private set; } = string.Empty;
    public string DeviceDetail { get; private set; } = string.Empty;
    public bool IsRevoked { get; private set; }

    // Timestamps
    public DateTimeOffset? RevokedAt { get; private set; }
    public DateTimeOffset LastActiveAt { get; private set; }
    public DateTimeOffset LoggedAt { get; private set; }

    // Related user id
    public string AppUserId { get; private set; } = string.Empty;

    private UserSession() { }

    private UserSession(
        string id,
        IPAddress? iPAddress,
        string? userAgent,
        string deviceLabel,
        bool isRevoked,
        DateTimeOffset lastActivateAt,
        DateTimeOffset loggedAt,
        string appUserId,
        string deviceDetail)
    {
        Id = id;
        IpAddress = iPAddress;
        UserAgent = userAgent;
        DeviceLabel = deviceLabel;
        DeviceDetail = deviceDetail;
        IsRevoked = isRevoked;
        LastActiveAt = lastActivateAt;
        LoggedAt = loggedAt;
        AppUserId = appUserId;
    }

    public static UserSession Create(
        IPAddress? iPAddress,
        string? userAgent,
        string deviceLabel,
        string appUserId,
        string deviceDetail)
    {
        var now = DateTimeOffset.UtcNow;

        deviceLabel = string.IsNullOrWhiteSpace(deviceLabel)
            ? "Perangkat tidak dikenal."
            : deviceLabel.Trim();

        return new UserSession(
            id: Ulid.NewUlid().ToString(),
            iPAddress: iPAddress,
            userAgent: userAgent?.Trim(),
            deviceLabel: deviceLabel,
            isRevoked: false,
            lastActivateAt: now.ToUniversalTime(),
            loggedAt: now.ToUniversalTime(),
            appUserId: appUserId,
            deviceDetail: deviceDetail);
    }

    public void Touch()
    {
        LastActiveAt = DateTimeOffset.UtcNow;
    }

    public void Revoke()
    {
        if (IsRevoked)
            return;

        IsRevoked = true;
        RevokedAt = DateTimeOffset.UtcNow;
    }
}