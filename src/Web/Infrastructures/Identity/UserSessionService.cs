using System.Net;
using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Errors;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.SharedKernel.Models.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using UAParser;

namespace FTI.SQMS.Web.Infrastructures.Identity;

internal sealed class UserSessionService : IUserSessionService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IMemoryCache _memoryCache;
    private static readonly Parser UaParser = Parser.GetDefault();

    public UserSessionService(
        IApplicationDbContext dbContext,
        IMemoryCache memoryCache)
    {
        _dbContext = dbContext;
        _memoryCache = memoryCache;
    }

    public async Task<string> CreateAsync(
        string appUserId,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var info = UaParser.Parse(httpContext.Request.Headers.UserAgent);
        var deviceLabel = $"{info.UA.Family} • {info.OS.Family}";

        var detailParts = new[] { info.Device.Brand, info.Device.Model }
            .Where(x => !string.IsNullOrWhiteSpace(x)
                && !x.Equals("Other", StringComparison.OrdinalIgnoreCase)
                && !x.Equals("K", StringComparison.OrdinalIgnoreCase)
                && !x.StartsWith("Generic", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var deviceDetail = detailParts.Length > 0
            ? string.Join(" ", detailParts)
            : string.Empty;

        var session = UserSession.Create(
            httpContext.Connection.RemoteIpAddress,
            httpContext.Request.Headers.UserAgent,
            deviceLabel,
            appUserId,
            deviceDetail);

        _dbContext.UserSessions.Add(session);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return session.Id;
    }

    public async Task<Result<IReadOnlyList<UserSessionResponse>>> GetActiveByUserAsync(
        string appUserId,
        string? currentSessionId,
        CancellationToken cancellationToken)
    {
        var appUserExisted = await _dbContext.ApplicationUsers
            .AnyAsync(x => x.Id == appUserId, cancellationToken);
        if (!appUserExisted)
            return Result<IReadOnlyList<UserSessionResponse>>
                .Failure(UserSessionErrors.AppUserNotFound);

        var res = await (
            from sessions in _dbContext.UserSessions.AsNoTracking()
            where
                sessions.AppUserId == appUserId
                && !sessions.IsRevoked
            orderby sessions.LastActiveAt descending
            select new UserSessionResponse
            {
                Id = sessions.Id,
                IpAddress = sessions.IpAddress == null
                    ? IPAddress.None.ToString()
                    : sessions.IpAddress.ToString(),
                DeviceLabel = sessions.DeviceLabel,
                DeviceDetail = sessions.DeviceDetail,
                LoggedAt = sessions.LoggedAt,
                LastActiveAt = sessions.LastActiveAt,
                IsCurrent = sessions.Id == currentSessionId
            })
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<UserSessionResponse>>.Success(res);
    }

    public async Task<bool> IsValidAsync(
        string sessionId,
        CancellationToken cancellationToken)
    {
        var cacheKey = ValidCacheKey(sessionId);
        if (_memoryCache.TryGetValue(cacheKey, out bool isValid))
            return isValid;

        isValid = await _dbContext.UserSessions
            .AsNoTracking()
            .Where(x => x.Id == sessionId && !x.IsRevoked)
            .AnyAsync(cancellationToken);

        _memoryCache.Set(cacheKey, isValid, TimeSpan.FromSeconds(30));

        return isValid;
    }

    public async Task<Result> RevokeAsync(
        string appUserId,
        string currentSessionId,
        CancellationToken cancellationToken)
    {
        var session = await _dbContext.UserSessions
            .Where(x => x.Id == currentSessionId && x.AppUserId == appUserId)
            .FirstOrDefaultAsync(cancellationToken);
        if (session is null)
            return Result.Failure(UserSessionErrors.NotFound);

        if (session.IsRevoked)
            return Result.Idempotance;

        session.Revoke();

        await _dbContext.SaveChangesAsync(cancellationToken);

        _memoryCache.Remove(ValidCacheKey(currentSessionId));

        return Result.Success;
    }

    public async Task<Result> RevokeOthersAsync(
        string appUserId,
        string currentSessionId,
        CancellationToken cancellationToken)
    {
        var otherSessions = await _dbContext.UserSessions
            .Where(x => x.AppUserId == appUserId
                && !x.IsRevoked
                && x.Id != currentSessionId)
            .ToListAsync(cancellationToken);

        if (otherSessions.Count is 0)
            return Result.Idempotance;

        foreach (var session in otherSessions)
        {
            session.Revoke();
            _memoryCache.Remove(ValidCacheKey(session.Id));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success;
    }

    public async Task TouchIfNeededAsync(
        string sessionId,
        CancellationToken cancellationToken)
    {
        var touchKey = TouchCacheKey(sessionId);
        if (_memoryCache.TryGetValue(touchKey, out _))
            return;

        var now = DateTimeOffset.UtcNow;

        await _dbContext.UserSessions
            .Where(x => x.Id == sessionId && !x.IsRevoked)
            .ExecuteUpdateAsync(s =>
                s.SetProperty(x => x.LastActiveAt, now), cancellationToken);

        _memoryCache.Set(touchKey, true, TimeSpan.FromMinutes(5));
    }

    private static string ValidCacheKey(string sessionId)
        => $"us:valid:{sessionId}";

    private static string TouchCacheKey(string sessionId)
        => $"us:touch:{sessionId}";
}