using FTI.SQMS.Web.Pages;


using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FTI.SQMS.Web.Pages.VendorConsole.Settings.Auth;

public class ShowRecoveryCodesModel : DashboardPageModel
{
    [TempData]
    public string[]? RecoveryCodes { get; set; }

    public ShowRecoveryCodesModel(
        IUserContext userContext,
        INotyfService notyfService,
        IAuthorizationService authorizationService)
        : base(userContext, notyfService, authorizationService)
    {
    }

    public IActionResult OnGet()
    {
        if (RecoveryCodes is null || RecoveryCodes.Length == 0)
            return RedirectToPage("./TwoFactorAuthentication");

        return Page();
    }
}
