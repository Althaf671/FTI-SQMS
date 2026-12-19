using System.Net;
using System.Net.Sockets;
using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Errors;

namespace FTI.SQMS.Web.SharedKernel.Helpers;

public static class UriHelper
{
    private const int MaxUrlLength = 2056;
    private const int MaxDecodePasses = 3;

    private static readonly string[] ForbiddenPatterns =
    [
        "javascript:",
        "vbscript:",
        "data:",
        "<script",
        "</script",
        "onerror=",
        "onload="
    ];

    public static Result<Uri> CreateHttpUri(
        string? url,
        IReadOnlyCollection<string>? allowedHosts = null)
    {
        if (string.IsNullOrWhiteSpace(url))
            return Result<Uri>.Failure(UriError.Empty);

        var trimmed = url.Trim();

        if (trimmed.Length > MaxUrlLength)
            return Result<Uri>.Failure(UriError.TooLong);

        // Tolak control chars, whitespace, backslash (\), dan karakter HTML breakout
        if (HasUnsafeCharacters(trimmed))
            return Result<Uri>.Failure(UriError.UnsafeContent);

        // Decode berulang untuk mendeteksi double/triple encoding (%253c, dll.)
        var decoded = DecodeIteratively(trimmed);
        if (HasUnsafeCharacters(decoded)
            || ForbiddenPatterns.Any(p =>
                trimmed.Contains(p, StringComparison.OrdinalIgnoreCase)
                || decoded.Contains(p, StringComparison.OrdinalIgnoreCase)))
        {
            return Result<Uri>.Failure(UriError.UnsafeContent);
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
            return Result<Uri>.Failure(UriError.InvalidFormat);

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return Result<Uri>.Failure(UriError.UnsupportedScheme);

        // Tolak embedded credentials (user:pass@host)
        if (!string.IsNullOrEmpty(uri.UserInfo))
            return Result<Uri>.Failure(UriError.UnsafeContent);

        var host = uri.Host;
        if (string.IsNullOrWhiteSpace(host)
            || uri.IsLoopback
            || host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || !host.Contains('.'))
        {
            return Result<Uri>.Failure(UriError.InvalidHost);
        }

        // SSRF Prevention: tolak private, loopback, link-local, dan cloud metadata IP
        if (IPAddress.TryParse(host, out var ip) && IsPrivateOrReservedIp(ip))
            return Result<Uri>.Failure(UriError.InvalidHost);

        // Domain allowlist opsional
        if (allowedHosts is { Count: > 0 } && !IsHostAllowed(host, allowedHosts))
            return Result<Uri>.Failure(UriError.HostNotAllowed);

        return Result<Uri>.Success(uri);
    }

    public static Result<Uri?> CreateOptionalHttpUri(
        string? url,
        IReadOnlyCollection<string>? allowedHosts = null)
    {
        if (string.IsNullOrWhiteSpace(url))
            return Result<Uri?>.Success(null);

        var result = CreateHttpUri(url, allowedHosts);
        return result.IsFailure
            ? Result<Uri?>.Failure(result.Error)
            : Result<Uri?>.Success(result.Value);
    }

    private static bool HasUnsafeCharacters(string value)
        => value.Any(c =>
            char.IsControl(c)
            || char.IsWhiteSpace(c)
            || c is '\\' or '<' or '>' or '"' or '\'' or '`');

    private static string DecodeIteratively(string value)
    {
        var current = value;
        for (var i = 0; i < MaxDecodePasses; i++)
        {
            var next = Uri.UnescapeDataString(current);
            if (string.Equals(next, current, StringComparison.Ordinal))
                break;
            current = next;
        }
        return current;
    }

    private static bool IsPrivateOrReservedIp(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();

        if (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any))
            return true;

        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = ip.GetAddressBytes();
            return b[0] == 0                                      // 0.0.0.0/8
                || b[0] == 10                                     // 10.0.0.0/8 (Private)
                || b[0] == 127                                    // 127.0.0.0/8 (Loopback)
                || (b[0] == 100 && b[1] is >= 64 and <= 127)      // 100.64.0.0/10 (CGNAT)
                || (b[0] == 169 && b[1] == 254)                   // 169.254.0.0/16 (Link-Local / Cloud Metadata)
                || (b[0] == 172 && b[1] is >= 16 and <= 31)       // 172.16.0.0/12 (Private)
                || (b[0] == 192 && b[1] == 168);                  // 192.168.0.0/16 (Private)
        }

        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast)
                return true;

            var b = ip.GetAddressBytes();
            return (b[0] & 0xFE) == 0xFC;                         // fc00::/7 (Unique Local)
        }

        return false;
    }

    private static bool IsHostAllowed(string host, IReadOnlyCollection<string> allowedHosts)
        => allowedHosts.Any(allowed =>
            host.Equals(allowed, StringComparison.OrdinalIgnoreCase)
            || host.EndsWith("." + allowed, StringComparison.OrdinalIgnoreCase));
}
