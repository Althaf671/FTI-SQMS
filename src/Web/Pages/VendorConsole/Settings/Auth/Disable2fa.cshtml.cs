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
public class Disable2faModel : DashboardPageModel
{
    private readonly IIdentityService _identityService;

    public Disable2faModel(
        IUserContext userContext,
        INotyfService notyfService,
        IAuthorizationService authorizationService,
        IIdentityService identityService)
        : base(userContext, notyfService, authorizationService)
    {
        _identityService = identityService;
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var status = await _identityService.GetTwoFactorStatusAsync();
        if (status.IsFailure || !status.Value!.Is2faEnabled)
            return RedirectToPage("./TwoFactorAuthentication");

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var result = await _identityService.DisableTwoFactorAsync();
        if (result.IsFailure)
        {
            _toast.ToastError("Gagal", result.Error.Description!);
            return RedirectToPage("./TwoFactorAuthentication");
        }

        _toast.ToastSuccess("MFA Dinonaktifkan", "Verifikasi dua langkah telah dinonaktifkan.");
        return RedirectToPage("./TwoFactorAuthentication");
    }
}
