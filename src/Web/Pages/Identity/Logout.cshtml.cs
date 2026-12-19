

using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FTI.SQMS.Web.Pages.Identity;

public class LogoutModel : PageModel
{
    private readonly IIdentityService _identityService;

    public LogoutModel(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public IActionResult OnGet()
    {
        return Redirect("/");
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await _identityService.LogoutAsync(cancellationToken);
        return Redirect("/");
    }
}