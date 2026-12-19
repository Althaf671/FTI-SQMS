

using Microsoft.AspNetCore.Mvc.Rendering;

namespace FTI.SQMS.Web.SharedKernel.Models.Views;

public sealed record DropdownItem
{
    public required string Value { get; init; }
    public required string Label { get; init; }
    public string? Subtitle { get; init; }
    public string? Meta { get; init; }

    public static IReadOnlyList<DropdownItem> FromSelectList(IEnumerable<SelectListItem> items) =>
        items.Select(x => new DropdownItem
        {
            Value = x.Value ?? string.Empty,
            Label = x.Text ?? string.Empty
        }).ToList();
}

public sealed record DropdownViewModel
{
    public required string Name { get; init; }
    public string? Id { get; init; }
    public string? SelectedValue { get; init; }
    public string Placeholder { get; init; } = "Pilih opsi";
    public string? EmptyOptionLabel { get; init; }
    public bool Searchable { get; init; } = true;
    public string SearchPlaceholder { get; init; } = "Cari...";
    public IReadOnlyList<DropdownItem> Items { get; init; } = [];
}
