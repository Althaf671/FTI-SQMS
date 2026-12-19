using FTI.SQMS.Web.SharedKernel.Extensions;

namespace FTI.SQMS.Web.Infrastructures.FeatureFlags;

internal sealed class FeatureFlag
{
    public string Key { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public bool IsEnabled { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public string? UpdatedBy { get; private set; }

    private FeatureFlag() { }

    private FeatureFlag(
        string key,
        string displayName,
        string description,
        string category,
        bool isEnabled)
    {
        Key = key;
        DisplayName = displayName;
        Description = description;
        Category = category;
        IsEnabled = isEnabled;
    }

    public static FeatureFlag Create(
        string key,
        string displayName,
        string description,
        string category,
        bool isEnabled)
    {
        return new FeatureFlag(
            key,
            displayName,
            description,
            category,
            isEnabled);
    }

    public void SetEnabledBool(
        bool isEnabled,
        string? updatedBy)
    {
        IsEnabled = isEnabled;
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = updatedBy?.Trim().ToPascalCaseWithSpaces();
    }
}