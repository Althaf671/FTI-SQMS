using FTI.SQMS.Web.Pages;


using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Infrastructures.RateLimiting;
using FTI.SQMS.Web.SharedKernel.Extensions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FTI.SQMS.Web.Pages.VendorConsole.Settings.Auth;

[EnableRateLimiting(RateLimitingPolicies.HighRateAuth)]
public class ResetAuthenticatorModel : DashboardPageModel
{
    private readonly IIdentityService _identityService;

    public ResetAuthenticatorModel(
        IUserContext userContext,
        INotyfService notyfService,
        IAuthorizationService authorizationService,
        IIdentityService identityService)
        : base(userContext, notyfService, authorizationService)
    {
        _identityService = identityService;
    }

    public IActionResult OnGet() => Page();

    public async Task<IActionResult> OnPostAsync()
    {
        var result = await _identityService.ResetAuthenticatorAsync();
        if (result.IsFailure)
        {
            _toast.ToastError("Gagal", result.Error.Description!);
            return RedirectToPage("./TwoFactorAuthentication");
        }

        _toast.ToastSuccess("Berhasil", "Kunci autentikator telah direset. Silakan konfigurasi ulang.");
        return RedirectToPage("./EnableAuthenticator");
    }
}
