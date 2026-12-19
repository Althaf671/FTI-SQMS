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
public class GenerateRecoveryCodesModel : DashboardPageModel
{
    private readonly IIdentityService _identityService;

    [TempData]
    public string[]? RecoveryCodes { get; set; }

    public GenerateRecoveryCodesModel(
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
        var result = await _identityService.GenerateRecoveryCodesAsync();
        if (result.IsFailure)
        {
            _toast.ToastError("Gagal", result.Error.Description!);
            return RedirectToPage("./TwoFactorAuthentication");
        }

        RecoveryCodes = result.Value!;
        _toast.ToastSuccess("Berhasil", "Kode pemulihan baru telah dibuat.");
        return RedirectToPage("./ShowRecoveryCodes");
    }
}
