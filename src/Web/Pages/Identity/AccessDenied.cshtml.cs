using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FTI.SQMS.Web.Pages.Identity;

public class AccessDeniedModel : PageModel
{
    public IActionResult OnGet(string? returnUrl = null)
        => RedirectToPage("/Error", new { statusCode = 403, returnUrl });
}
