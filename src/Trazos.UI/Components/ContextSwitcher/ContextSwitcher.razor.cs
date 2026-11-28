using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Trazos.UI.Internal;

namespace Trazos.UI.Components;

/// <summary>
/// A compact selector for the context the app works in, such as the active company or tenant.
/// <para>
/// It is a <see cref="DropdownMenu"/> with the role of a listbox: the chosen context is marked
/// with <c>aria-selected</c> and the trigger is named by its label. With a
/// <see cref="StorageKey"/> the choice is kept in the session storage, so it survives a
/// reload of the page and disappears when the tab is closed.
/// </para>
/// </summary>
public partial class ContextSwitcher : IDisposable
{
    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    private readonly string _id = $"trazos-context-switcher-{Guid.NewGuid():N}";
    private IJSObjectReference? _module;
    private bool _trazosLocalized;
    private bool _restored;

    private string LabelId => $"{_id}-label";
    private string ValueId => $"{_id}-value";

    /// <summary>
    /// Loads the default texts from the registered <see cref="TrazosLocalization"/> before the first
    /// parameters are applied, so an explicit parameter always wins.
    /// </summary>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_trazosLocalized)
        {
            _trazosLocalized = true;
            var localization = TrazosLocalization.Resolve(TrazosServices);
            Label = localization.ContextSwitcherLabel;
            Placeholder = localization.ContextSwitcherPlaceholder;
            FilterLabel = localization.ContextSwitcherFilterLabel;
            FilterPlaceholder = localization.ContextSwitcherFilterPlaceholder;
        }

        return base.SetParametersAsync(parameters);
    }

    /// <summary>The contexts to choose from.</summary>
    [Parameter]
    public IEnumerable<ContextSwitcherItem> Items { get; set; } = [];

    /// <summary>Id of the chosen context.</summary>
    [Parameter]
    public string? Value { get; set; }

    /// <summary>Raised when the chosen context changes.</summary>
    [Parameter]
    public EventCallback<string?> ValueChanged { get; set; }

    /// <summary>Accessible name of the selector, for screen readers.</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>Text shown while no context is chosen.</summary>
    [Parameter]
    public string? Placeholder { get; set; }

    /// <summary>
    /// Key of the session storage entry that keeps the choice. Without it the choice is not
    /// remembered.
    /// </summary>
    [Parameter]
    public string? StorageKey { get; set; }

    /// <summary>Accessible name of the filter box.</summary>
    [Parameter]
    public string? FilterLabel { get; set; }

    /// <summary>Placeholder of the filter box.</summary>
    [Parameter]
    public string? FilterPlaceholder { get; set; }

    /// <summary>
    /// Shows the filter box. By default it appears when the list has more than
    /// <see cref="FilterThreshold"/> items.
    /// </summary>
    [Parameter]
    public bool? ShowFilter { get; set; }

    /// <summary>Number of items from which the filter box appears.</summary>
    [Parameter]
    public int FilterThreshold { get; set; } = 8;

    /// <summary>Raised when a context is chosen, with the chosen item.</summary>
    [Parameter]
    public EventCallback<ContextSwitcherItem> OnSelect { get; set; }

    /// <summary>Extra CSS classes.</summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>Extra HTML attributes of the wrapper.</summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private List<ContextSwitcherItem> ItemList => Items?.ToList() ?? [];

    private ContextSwitcherItem? Selected => ItemList.FirstOrDefault(item => item.Id == Value);

    private string CurrentText => Selected?.Label ?? Placeholder ?? string.Empty;

    private bool HasValue => Selected is not null;

    private bool FilterVisible => ShowFilter ?? ItemList.Count > FilterThreshold;

    /// <summary>The contexts as entries of the menu, so the list can filter them.</summary>
    private List<DropdownMenuItem> MenuItems => ItemList
        .Select(item => new DropdownMenuItem
        {
            Id = item.Id,
            Text = item.Label,
            Keywords = item.Description,
        })
        .ToList();

    private async Task HandleSelectAsync(DropdownMenuItem item)
    {
        var chosen = ItemList.FirstOrDefault(candidate => candidate.Id == item.Id);
        if (chosen is null)
        {
            return;
        }

        Value = chosen.Id;

        if (ValueChanged.HasDelegate)
        {
            await ValueChanged.InvokeAsync(chosen.Id);
        }

        if (StorageKey is not null)
        {
            await WriteSessionAsync(StorageKey, chosen.Id);
        }

        if (OnSelect.HasDelegate)
        {
            await OnSelect.InvokeAsync(chosen);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || _restored || StorageKey is null)
        {
            return;
        }

        _restored = true;
        var stored = await ReadSessionAsync(StorageKey);
        if (stored is null || stored == Value)
        {
            return;
        }

        if (!ItemList.Any(item => item.Id == stored))
        {
            return;
        }

        Value = stored;
        if (ValueChanged.HasDelegate)
        {
            await ValueChanged.InvokeAsync(stored);
        }

        // The restored value shows in the trigger right away.
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>Reads the kept choice from the session storage.</summary>
    private async Task<string?> ReadSessionAsync(string key)
    {
        try
        {
            _module ??= await TrazosModule.ImportAsync(JS);
            return await _module.InvokeAsync<string?>("getSessionItem", key);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            // Without JavaScript the choice is not remembered.
            return null;
        }
    }

    /// <summary>Keeps the choice in the session storage.</summary>
    private async Task WriteSessionAsync(string key, string value)
    {
        try
        {
            _module ??= await TrazosModule.ImportAsync(JS);
            await _module.InvokeVoidAsync("setSessionItem", key, value);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            // The storage is unavailable: the choice lasts this visit only.
        }
    }

    public void Dispose()
    {
        if (_module is not null)
        {
            _ = _module.DisposeAsync();
            _module = null;
        }

        GC.SuppressFinalize(this);
    }
}
