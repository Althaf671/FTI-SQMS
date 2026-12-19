using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.SharedKernel.Errors;
using FTI.SQMS.Web.SharedKernel.Extensions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FTI.SQMS.Web.Pages;

public abstract class DashboardPageModel : PageModel
{
    protected readonly IUserContext _userContext;
    protected readonly INotyfService _toast;
    protected readonly IAuthorizationService _authorizationService;

    protected DashboardPageModel(
        IUserContext userContext,
        INotyfService notyfService,
        IAuthorizationService authorizationService)
    {
        _userContext = userContext;
        _toast = notyfService;
        _authorizationService = authorizationService;
    }

    protected JsonResult AjaxErrors()
    {
        foreach (var (k, v) in ModelState.Where(e => e.Value!.Errors.Count > 0))
            Console.WriteLine($"[422] key='{k}' => {v!.Errors[0].ErrorMessage}");

        return new(new
        {
            errors = ModelState
                .Where(e => e.Value is { Errors.Count: > 0 })
                .ToDictionary(
                    e => e.Key,
                    e => e.Value!.Errors.Select(x => x.ErrorMessage).ToArray())
        })

        { StatusCode = StatusCodes.Status422UnprocessableEntity };
    }

    protected void AddModelErrors(IEnumerable<Error> errors, string prefix)
    {
        foreach (var error in errors)
        {
            var description = error.Description ?? string.Empty;
            var key = string.IsNullOrEmpty(error.Field) ? string.Empty
                    : string.IsNullOrEmpty(prefix) ? error.Field
                    : $"{prefix}.{error.Field}";

            ModelState.AddModelError(key, description);

            if (!IsAjax && string.IsNullOrEmpty(error.Field)
                && !string.IsNullOrWhiteSpace(description))
            {
                _toast.ToastError("Gagal", description);
            }
        }
    }

    protected void KeepOnly(string prefix)
    {
        foreach (var key in ModelState.Keys
            .Where(k => k != prefix
                    && !k.StartsWith(prefix + ".")
                    && !k.StartsWith(prefix + "["))
            .ToList())
        {
            ModelState.Remove(key);
        }
    }

    protected async Task<bool> HasPermissionAsync(string permission)
    {
        var result = await _authorizationService.AuthorizeAsync(
            User,
            permission);

        return result.Succeeded;
    }

    protected bool TryGetUserId(out string appUserId)
    {
        appUserId = _userContext.UserId ?? "";
        return !string.IsNullOrWhiteSpace(appUserId);
    }

    protected bool IsAjax =>
        Request.Headers.XRequestedWith == "XMLHttpRequest";

    protected bool IsHtmx =>
        Request.Headers.ContainsKey("HX-Request");
}