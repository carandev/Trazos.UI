using Microsoft.AspNetCore.Components;

namespace Trazos.UI.Components;

/// <summary>
/// One entry of a <see cref="DropdownMenu"/>: an action, a link, a separator or a choice.
/// </summary>
public sealed class DropdownMenuItem
{
    /// <summary>Text shown in the item.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Identifies the item, so a list can mark the chosen one with <c>aria-selected</c>.
    /// </summary>
    public string? Id { get; set; }

    /// <summary>When set, the item is a link to this address instead of a button.</summary>
    public string? Href { get; set; }

    /// <summary>Draws the item in the danger style, such as "Delete".</summary>
    public bool Danger { get; set; }

    /// <summary>Shows the item but does not let the user choose it.</summary>
    public bool Disabled { get; set; }

    /// <summary>Explains why the item is disabled, shown as a tooltip and hint.</summary>
    public string? DisabledReason { get; set; }

    /// <summary>Shows a loading spinner on the item and prevents clicking it.</summary>
    public bool Loading { get; set; }

    /// <summary>Makes the item a separator line instead of an action.</summary>
    public bool IsSeparator { get; set; }

    /// <summary>
    /// Extra text the filter of a long list looks at, such as the description of a company.
    /// </summary>
    public string? Keywords { get; set; }

    /// <summary>Runs when the item is chosen.</summary>
    public EventCallback OnClick { get; set; }

    /// <summary>Replaces the text of the item.</summary>
    public RenderFragment? ChildContent { get; set; }
}
