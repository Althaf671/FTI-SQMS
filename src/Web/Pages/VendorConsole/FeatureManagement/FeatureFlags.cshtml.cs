using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Infrastructures.FeatureFlags;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FTI.SQMS.Web.Pages.VendorConsole.FeatureManagement;

public sealed class FeatureFlagsModel : PageModel
{
    private readonly IFeatureFlagService _featureFlagService;
    private readonly INotyfService _notyfService;

    public FeatureFlagsModel(
        IFeatureFlagService featureFlagService,
        INotyfService notyfService)
    {
        _featureFlagService = featureFlagService;
        _notyfService = notyfService;
    }

    internal IReadOnlyList<FeatureFlag> Flags { get; private set; } = [];
    public int EnabledCount { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Flags = await _featureFlagService.GetAllAsync(cancellationToken);
        EnabledCount = Flags.Count(x => x.IsEnabled);
        return Page();
    }

    public async Task<IActionResult> OnPostToggleAsync(
        string key,
        bool isEnabled,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(key))
            return RedirectToPage();

        var actor = User.Identity?.Name ?? "Vendor";
        var updated = await _featureFlagService.SetEnabledAsync(key, isEnabled, actor, cancellationToken);

        if (updated)
        {
            var statusLabel = isEnabled ? "diaktifkan" : "dinonaktifkan";
            _notyfService.Success($"Modul '{key}' berhasil {statusLabel}.");
        }
        else
        {
            _notyfService.Error($"Modul '{key}' tidak ditemukan.");
        }

        return RedirectToPage();
    }
}
