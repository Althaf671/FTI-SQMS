using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Models.Auth;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IUserSessionService
{
    public Task<string> CreateAsync(
        string appUserId,
        HttpContext httpContext,
        CancellationToken cancellationToken);

    public Task<Result<IReadOnlyList<UserSessionResponse>>> GetActiveByUserAsync(
        string appUserId,
        string? currentSessionId,
        CancellationToken cancellationToken);

    public Task<bool> IsValidAsync(
        string sessionId,
        CancellationToken cancellationToken);

    public Task TouchIfNeededAsync(
        string sessionId,
        CancellationToken cancellationToken);

    public Task<Result> RevokeAsync(
        string appUserId,
        string currentSessionId,
        CancellationToken cancellationToken);

    public Task<Result> RevokeOthersAsync(
        string appUserId,
        string currentSessionId,
        CancellationToken cancellationToken);
}