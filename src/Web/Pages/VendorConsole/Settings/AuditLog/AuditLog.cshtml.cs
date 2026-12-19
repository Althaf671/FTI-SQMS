using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Pages;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FTI.SQMS.Web.Pages.VendorConsole.Settings.AuditLog;

public class AuditLogModel : DashboardPageModel
{
    public AuditLogModel(
        IUserContext userContext,
        INotyfService notyfService,
        IAuthorizationService authorizationService)
        : base(userContext, notyfService, authorizationService)
    {
    }

    public IActionResult OnGet() => Page();
}
