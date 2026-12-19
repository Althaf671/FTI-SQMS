using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Pages;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FTI.SQMS.Web.Pages.VendorConsole;

public class SettingsModel : DashboardPageModel
{
    public SettingsModel(
        IUserContext userContext,
        INotyfService notyfService,
        IAuthorizationService authorizationService)
        : base(userContext, notyfService, authorizationService)
    {
    }

    public IActionResult OnGet() => Page();
}
