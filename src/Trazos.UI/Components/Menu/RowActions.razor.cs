using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Trazos.UI.Components;

/// <summary>
/// The menu of the secondary actions of a row: a <see cref="DropdownMenu"/> with a
/// <c>⋯</c> trigger, so a table row shows one button instead of three to six of them.
/// <para>
/// The trigger takes its accessible name from the registered <see cref="TrazosLocalization"/>
/// ("More actions"), or from <see cref="Label"/> when the app gives a name for the row, such as
/// "Actions of Juan".
/// </para>
/// </summary>
public partial class RowActions
{
    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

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
            Label = TrazosLocalization.Resolve(TrazosServices).RowActionsLabel;
        }

        return base.SetParametersAsync(parameters);
    }

    /// <summary>The actions of the row.</summary>
    [Parameter]
    public IEnumerable<DropdownMenuItem> Items { get; set; } = [];

    /// <summary>
    /// Accessible name of the trigger, such as "Actions of Juan". Without it the name comes
    /// from the localization ("More actions").
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>Where the menu opens relative to the trigger.</summary>
    [Parameter]
    public MenuAlign Align { get; set; } = MenuAlign.End;

    /// <summary>Raised when an action is chosen.</summary>
    [Parameter]
    public EventCallback<DropdownMenuItem> OnSelect { get; set; }

    /// <summary>Extra CSS classes.</summary>
    [Parameter]
    public string? Class { get; set; }

    private Task HandleSelectAsync(DropdownMenuItem item) =>
        OnSelect.HasDelegate ? OnSelect.InvokeAsync(item) : Task.CompletedTask;
}
