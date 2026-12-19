

namespace FTI.SQMS.Web.SharedKernel.Models.Views;

public sealed record NavItem
{
    public string Label { get; init; } = string.Empty;
    public string Icon { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
    public string? Badge { get; init; }
    public bool Beta { get; init; }
    public string? RequiredPermission { get; init; }
    public string? FeatureKey { get; init; }
}

public sealed record NavMenu
{
    public string Title { get; init; } = string.Empty;
    public List<NavItem> NavItems { get; init; } = [];
}