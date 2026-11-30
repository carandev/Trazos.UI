using System;
using Microsoft.AspNetCore.Components;

namespace Trazos.UI.Components;

/// <summary>
/// One entry inside a <see cref="UserMenu"/>, such as a profile link, a separator,
/// or a danger action like signing out.
/// </summary>
public class UserMenuItem : ComponentBase, IDisposable
{
    [CascadingParameter]
    internal UserMenu? Parent { get; set; }

    /// <summary>Optional identifier reported in <see cref="UserMenu.OnSelect"/>.</summary>
    [Parameter]
    public string? Id { get; set; }

    /// <summary>Text shown in the item when <see cref="ChildContent"/> is not set.</summary>
    [Parameter]
    public string Text { get; set; } = string.Empty;

    /// <summary>When set, the item renders as a link to this address.</summary>
    [Parameter]
    public string? Href { get; set; }

    /// <summary>Draws the item in the danger style, such as "Sign out".</summary>
    [Parameter]
    public bool Danger { get; set; }

    /// <summary>Shows the item but does not let the user choose it.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Explains why the item is disabled, shown as a tooltip and hint.</summary>
    [Parameter]
    public string? DisabledReason { get; set; }

    /// <summary>Shows a loading spinner on the item and prevents clicking it.</summary>
    [Parameter]
    public bool Loading { get; set; }

    /// <summary>Makes the item a separator line instead of an action.</summary>
    [Parameter]
    public bool IsSeparator { get; set; }

    /// <summary>Runs when the item is chosen.</summary>
    [Parameter]
    public EventCallback OnClick { get; set; }

    /// <summary>Content of the item.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    private (string? Id, string Text, string? Href, bool Danger, bool Disabled, string? DisabledReason, bool Loading, bool IsSeparator, bool HasContent)? _state;

    protected override void OnInitialized()
    {
        Parent?.AddItem(this);
    }

    protected override void OnParametersSet()
    {
        var current = (Id, Text, Href, Danger, Disabled, DisabledReason, Loading, IsSeparator, ChildContent is not null);
        var previous = _state;
        _state = current;

        if (previous is not null && previous != current)
        {
            Parent?.NotifyItemChanged();
        }
    }

    internal DropdownMenuItem ToDropdownMenuItem() => new()
    {
        Id = Id,
        Text = Text,
        Href = Href,
        Danger = Danger,
        Disabled = Disabled,
        DisabledReason = DisabledReason,
        Loading = Loading,
        IsSeparator = IsSeparator,
        OnClick = OnClick,
        ChildContent = ChildContent,
    };

    public void Dispose()
    {
        Parent?.RemoveItem(this);
        GC.SuppressFinalize(this);
    }
}
