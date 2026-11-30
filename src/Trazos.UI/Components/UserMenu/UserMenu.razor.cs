using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Trazos.UI.Components;

/// <summary>
/// A user account menu for the <c>UserMenu</c> slot of <see cref="Layout.AppShell"/>.
/// <para>
/// Shows the user's name or email with an optional avatar or initials, and opens a
/// <see cref="DropdownMenu"/> with account actions passed as <see cref="UserMenuItem"/>
/// children or <see cref="Items"/>.
/// </para>
/// </summary>
public partial class UserMenu
{
    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private readonly List<UserMenuItem> _childItems = [];
    private bool _trazosLocalized;

    /// <summary>
    /// Loads the default texts from the registered <see cref="TrazosLocalization"/> before the first
    /// parameters are applied, so an explicit parameter always wins.
    /// </summary>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_trazosLocalized)
        {
            _trazosLocalized = true;
            Label = TrazosLocalization.Resolve(TrazosServices).UserMenuLabel;
        }

        return base.SetParametersAsync(parameters);
    }

    /// <summary>Display name of the signed-in user.</summary>
    [Parameter]
    public string? Name { get; set; }

    /// <summary>Email address of the signed-in user. Shown when <see cref="Name"/> is not set.</summary>
    [Parameter]
    public string? Email { get; set; }

    /// <summary>Optional URL of the user's avatar image.</summary>
    [Parameter]
    public string? AvatarUrl { get; set; }

    /// <summary>
    /// Initials shown when <see cref="AvatarUrl"/> is not set. Computed from <see cref="Name"/>
    /// or <see cref="Email"/> by default; pass an empty string to hide initials.
    /// </summary>
    [Parameter]
    public string? Initials { get; set; }

    /// <summary>
    /// Accessible name of the trigger button. Defaults to <see cref="TrazosLocalization.UserMenuLabel"/>.
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>Where the menu opens relative to the trigger.</summary>
    [Parameter]
    public MenuAlign Align { get; set; } = MenuAlign.End;

    /// <summary>Disables the trigger, so the menu cannot be opened.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Menu entries as data, in addition to or instead of <see cref="UserMenuItem"/> children.</summary>
    [Parameter]
    public IEnumerable<DropdownMenuItem>? Items { get; set; }

    /// <summary>Raised when a menu entry is chosen.</summary>
    [Parameter]
    public EventCallback<DropdownMenuItem> OnSelect { get; set; }

    /// <summary>Declarative <see cref="UserMenuItem"/> entries.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Extra CSS classes.</summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>Extra HTML attributes of the wrapper.</summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string? DisplayName =>
        !string.IsNullOrWhiteSpace(Name) ? Name.Trim()
        : !string.IsNullOrWhiteSpace(Email) ? Email.Trim()
        : null;

    private string? ResolvedInitials =>
        Initials is not null
            ? (string.IsNullOrWhiteSpace(Initials) ? null : Initials.Trim())
            : ComputeInitials(Name, Email);

    private IEnumerable<DropdownMenuItem> AllItems =>
        (Items ?? []).Concat(_childItems.Select(item => item.ToDropdownMenuItem()));

    internal void AddItem(UserMenuItem item)
    {
        if (!_childItems.Contains(item))
        {
            _childItems.Add(item);
            StateHasChanged();
        }
    }

    internal void RemoveItem(UserMenuItem item)
    {
        if (_childItems.Remove(item))
        {
            StateHasChanged();
        }
    }

    internal void NotifyItemChanged() => StateHasChanged();

    private Task HandleSelectAsync(DropdownMenuItem item) =>
        OnSelect.HasDelegate ? OnSelect.InvokeAsync(item) : Task.CompletedTask;

    private static string? ComputeInitials(string? name, string? email)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            var parts = name.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}";
            }

            if (parts.Length == 1)
            {
                return char.ToUpperInvariant(parts[0][0]).ToString();
            }
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            var trimmed = email.Trim();
            return char.ToUpperInvariant(trimmed[0]).ToString();
        }

        return null;
    }
}
