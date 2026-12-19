using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Pages;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FTI.SQMS.Web.Pages.VendorConsole.LicenseConfig;

public class LicenseConfigModel : DashboardPageModel
{
    public LicenseConfigModel(
        IUserContext userContext,
        INotyfService notyfService,
        IAuthorizationService authorizationService)
        : base(userContext, notyfService, authorizationService)
    {
    }

    public IActionResult OnGet() => Page();
}
