using FTI.SQMS.Web.Pages;
using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Infrastructures.RateLimiting;
using FTI.SQMS.Web.SharedKernel.Extensions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.SharedKernel.Models.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FTI.SQMS.Web.Pages.VendorConsole.Settings.Auth;

[EnableRateLimiting(RateLimitingPolicies.LowRateResource)]
public class ActiveSessionsModel : DashboardPageModel
{
    private readonly IUserSessionService _sessionService;

    public IReadOnlyList<UserSessionResponse> Sessions { get; private set; } = [];
    public int OtherSessionCount => Sessions.Count(x => !x.IsCurrent);

    public ActiveSessionsModel(
        IUserContext userContext,
        INotyfService notyfService,
        IAuthorizationService authorizationService,
        IUserSessionService sessionService)
        : base(userContext, notyfService, authorizationService)
    {
        _sessionService = sessionService;
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken = default)
    {
        if (TempData["ToastSuccess"] is string success)
            _toast.ToastSuccess("Sukses", success);
        else if (TempData["ToastInfo"] is string info)
            _toast.ToastInfo("Info", info);

        if (string.IsNullOrWhiteSpace(_userContext.UserId))
            return Challenge();

        var res = await _sessionService.GetActiveByUserAsync(
            _userContext.UserId,
            _userContext.SessionId,
            cancellationToken);

        if (res.IsFailure)
        {
            _toast.ToastError("Gagal", res.Error.Description!);
            return Page();
        }

        Sessions = res.Value!;
        return Page();
    }

    public async Task<IActionResult> OnPostRevokeAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_userContext.UserId))
            return Challenge();

        var res = await _sessionService.RevokeAsync(
            _userContext.UserId,
            sessionId,
            cancellationToken);

        if (res.IsFailure)
            _toast.ToastError("Gagal", res.Error.Description!);
        else if (res.IsIdempotent)
            TempData["ToastInfo"] = "Sesi tersebut sudah berakhir.";
        else
            TempData["ToastSuccess"] = "Sesi perangkat berhasil diakhiri.";

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRevokeOthersAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_userContext.UserId) || string.IsNullOrWhiteSpace(_userContext.SessionId))
            return Challenge();

        var res = await _sessionService.RevokeOthersAsync(
            _userContext.UserId,
            _userContext.SessionId,
            cancellationToken);

        if (res.IsFailure)
            _toast.ToastError("Gagal", res.Error.Description!);
        else if (res.IsIdempotent)
            TempData["ToastInfo"] = "Tidak ada sesi perangkat lain yang aktif.";
        else
            TempData["ToastSuccess"] = "Semua sesi perangkat lain berhasil diakhiri.";

        return RedirectToPage();
    }
}
