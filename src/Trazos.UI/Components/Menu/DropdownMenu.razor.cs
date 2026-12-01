using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Trazos.UI.Internal;

namespace Trazos.UI.Components;

/// <summary>
/// A button that opens a themed menu of actions, links or choices.
/// <para>
/// The popup follows the theme, opens under the trigger (or over it when there is no room
/// below) and closes when the user clicks anywhere else, presses Escape or chooses an item.
/// Keyboard: Enter, Space or the down arrow opens the menu on its first item, the up arrow on
/// its last one; the arrows, Home and End move between the items; Escape closes the menu and
/// gives the focus back to the trigger.
/// </para>
/// </summary>
public partial class DropdownMenu : IDisposable
{
    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    private readonly string _id = $"trazos-menu-{Guid.NewGuid():N}";
    private ElementReference _trigger;
    private ElementReference _popup;
    private IJSObjectReference? _module;
    private DotNetObjectReference<DropdownMenu>? _reference;
    private bool _isOpen;
    private bool _watching;
    private bool _pendingFocus;
    private bool _disposed;
    private int _activeIndex = -1;
    private string _filter = string.Empty;
    private string? _loadingKey;

    private string TriggerId => $"{_id}-trigger";
    private string ListId => $"{_id}-list";
    private string FilterId => $"{_id}-filter";
    private string ItemId(int index) => $"{_id}-item-{index}";
    private string ReasonId(int index) => $"{_id}-reason-{index}";
    private static string ItemLoadingKey(DropdownMenuItem item, int index) =>
        !string.IsNullOrEmpty(item.Id) ? $"id:{item.Id}" : $"idx:{index}";
    private bool IsItemLoading(DropdownMenuItem item, int index) =>
        item.Loading || _loadingKey == ItemLoadingKey(item, index);
    private static bool HasDisabledReason(DropdownMenuItem item) =>
        item.Disabled && !string.IsNullOrWhiteSpace(item.DisabledReason);
    private bool IsTriggerBusy => !_isOpen && _loadingKey is not null;
    private string RoleValue => Role == MenuRole.Listbox ? "listbox" : "menu";
    private string AlignValue => Align == MenuAlign.End ? "end" : "start";

    /// <summary>Text of the trigger, when it has no custom content.</summary>
    [Parameter]
    public string Text { get; set; } = string.Empty;

    /// <summary>Custom content of the trigger, such as an icon.</summary>
    [Parameter]
    public RenderFragment? Trigger { get; set; }

    /// <summary>Accessible name of the trigger, for an icon-only trigger.</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>Ids of the elements that name the trigger, when it has no visible text.</summary>
    [Parameter]
    public string? LabelledBy { get; set; }

    /// <summary>The entries of the menu.</summary>
    [Parameter]
    public IEnumerable<DropdownMenuItem> Items { get; set; } = [];

    /// <summary>The ARIA role of the popup: a menu of actions or a list of choices.</summary>
    [Parameter]
    public MenuRole Role { get; set; } = MenuRole.Menu;

    /// <summary>Where the popup opens relative to the trigger.</summary>
    [Parameter]
    public MenuAlign Align { get; set; } = MenuAlign.Start;

    /// <summary>Id of the chosen item, marked with <c>aria-selected</c> in a listbox.</summary>
    [Parameter]
    public string? SelectedId { get; set; }

    /// <summary>Disables the trigger, so the menu cannot be opened.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Shows a filter box above the entries, for a long list.</summary>
    [Parameter]
    public bool ShowFilter { get; set; }

    /// <summary>Accessible name of the filter box.</summary>
    [Parameter]
    public string? FilterLabel { get; set; }

    /// <summary>Placeholder of the filter box.</summary>
    [Parameter]
    public string? FilterPlaceholder { get; set; }

    /// <summary>Raised when an item is chosen.</summary>
    [Parameter]
    public EventCallback<DropdownMenuItem> OnSelect { get; set; }

    /// <summary>Raised when the menu opens or closes.</summary>
    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    /// <summary>Extra CSS classes.</summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>Extra HTML attributes of the wrapper.</summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    /// <summary>The entries the filter leaves visible.</summary>
    private List<DropdownMenuItem> VisibleItems
    {
        get
        {
            var items = Items?.ToList() ?? [];
            if (string.IsNullOrWhiteSpace(_filter))
            {
                return items;
            }

            var needle = _filter.Trim();
            return items
                .Where(item => !item.IsSeparator && Matches(item, needle))
                .ToList();
        }
    }

    private static bool Matches(DropdownMenuItem item, string needle) =>
        item.Text.Contains(needle, StringComparison.OrdinalIgnoreCase)
        || (item.Keywords?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false);

    private int FirstEnabled()
    {
        var items = VisibleItems;
        for (var i = 0; i < items.Count; i++)
        {
            if (!items[i].IsSeparator && !items[i].Disabled && !IsItemLoading(items[i], i))
            {
                return i;
            }
        }

        return -1;
    }

    private int LastEnabled()
    {
        var items = VisibleItems;
        for (var i = items.Count - 1; i >= 0; i--)
        {
            if (!items[i].IsSeparator && !items[i].Disabled && !IsItemLoading(items[i], i))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>The next enabled entry from <paramref name="from"/>, wrapping around.</summary>
    private int NextEnabled(int from, int step)
    {
        var items = VisibleItems;
        if (items.Count == 0)
        {
            return -1;
        }

        for (var i = 1; i <= items.Count; i++)
        {
            var index = ((from + (step * i)) % items.Count + items.Count) % items.Count;
            if (!items[index].IsSeparator && !items[index].Disabled && !IsItemLoading(items[index], index))
            {
                return index;
            }
        }

        return from;
    }

    private async Task OpenAsync(int activeIndex)
    {
        if (Disabled || _loadingKey is not null || _isOpen)
        {
            return;
        }

        if (!VisibleItems.Any(item => !item.IsSeparator))
        {
            return;
        }

        _isOpen = true;
        _activeIndex = activeIndex;
        _pendingFocus = true;

        if (OpenChanged.HasDelegate)
        {
            await OpenChanged.InvokeAsync(true);
        }
    }

    private async Task CloseAsync(bool returnFocus = false)
    {
        if (_disposed || !_isOpen)
        {
            return;
        }

        _isOpen = false;
        _activeIndex = -1;
        _filter = string.Empty;

        await UnwatchAsync();

        if (returnFocus)
        {
            await FocusAsync(TriggerId);
        }

        if (OpenChanged.HasDelegate)
        {
            await OpenChanged.InvokeAsync(false);
        }
    }

    private async Task OnTriggerClickAsync(MouseEventArgs e)
    {
        if (Disabled || IsTriggerBusy)
        {
            return;
        }

        // A click with Detail 0 comes from Enter or Space, which the key handler already took care of.
        if (e.Detail == 0)
        {
            return;
        }

        if (_isOpen)
        {
            await CloseAsync();
            return;
        }

        await OpenAsync(FirstEnabled());
    }

    private async Task OnTriggerKeyDownAsync(KeyboardEventArgs e)
    {
        if (Disabled || IsTriggerBusy)
        {
            return;
        }

        switch (e.Key)
        {
            case "ArrowDown":
                await OpenAsync(FirstEnabled());
                break;
            case "ArrowUp":
                await OpenAsync(LastEnabled());
                break;
            case "Enter":
            case " ":
                if (_isOpen)
                {
                    await CloseAsync(returnFocus: true);
                }
                else
                {
                    await OpenAsync(FirstEnabled());
                }
                break;
        }
    }

    private async Task OnMenuKeyDownAsync(KeyboardEventArgs e)
    {
        switch (e.Key)
        {
            case "ArrowDown":
                await SetActiveAsync(NextEnabled(_activeIndex, 1));
                break;
            case "ArrowUp":
                await SetActiveAsync(NextEnabled(_activeIndex, -1));
                break;
            case "Home":
                await SetActiveAsync(FirstEnabled());
                break;
            case "End":
                await SetActiveAsync(LastEnabled());
                break;
            case "Escape":
                await CloseAsync(returnFocus: true);
                break;
            case "Tab":
                // The focus moves on; the menu just closes.
                await CloseAsync();
                break;
        }
    }

    private async Task OnFilterKeyDownAsync(KeyboardEventArgs e)
    {
        switch (e.Key)
        {
            case "ArrowDown":
                await SetActiveAsync(FirstEnabled());
                break;
            case "ArrowUp":
                await SetActiveAsync(LastEnabled());
                break;
            case "Home":
                await SetActiveAsync(FirstEnabled());
                break;
            case "End":
                await SetActiveAsync(LastEnabled());
                break;
            case "Enter":
                await SelectActiveAsync();
                break;
            case "Escape":
                await CloseAsync(returnFocus: true);
                break;
        }
    }

    private void OnFilterInput(ChangeEventArgs e)
    {
        _filter = e.Value?.ToString() ?? string.Empty;
        _activeIndex = -1;
    }

    private async Task SetActiveAsync(int index)
    {
        if (index < 0)
        {
            return;
        }

        _activeIndex = index;
        await FocusAsync(ItemId(index));
    }

    private async Task SelectActiveAsync()
    {
        var items = VisibleItems;
        var index = _activeIndex >= 0 ? _activeIndex : FirstEnabled();
        if (index < 0 || index >= items.Count)
        {
            return;
        }

        await SelectAsync(items[index], index);
    }

    private async Task SelectAsync(DropdownMenuItem item, int index)
    {
        if (item.Disabled || item.IsSeparator || IsItemLoading(item, index))
        {
            return;
        }

        var key = ItemLoadingKey(item, index);

        // The action runs first, so a failure of the browser never swallows it.
        var clickTask = item.OnClick.HasDelegate ? item.OnClick.InvokeAsync() : Task.CompletedTask;
        var selectTask = OnSelect.HasDelegate ? OnSelect.InvokeAsync(item) : Task.CompletedTask;

        if (!clickTask.IsCompleted || !selectTask.IsCompleted)
        {
            _loadingKey = key;
            if (!_disposed)
            {
                StateHasChanged();
            }

            try
            {
                await Task.WhenAll(clickTask, selectTask);
                if (!_disposed)
                {
                    await CloseAsync(returnFocus: true);
                }
            }
            finally
            {
                if (_loadingKey == key)
                {
                    _loadingKey = null;
                }

                if (!_disposed)
                {
                    StateHasChanged();
                }
            }

            return;
        }

        await Task.WhenAll(clickTask, selectTask);
        if (!_disposed)
        {
            await CloseAsync(returnFocus: true);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_isOpen)
        {
            return;
        }

        if (!_watching)
        {
            _watching = true;
            try
            {
                _module ??= await TrazosModule.ImportAsync(JS);
                _reference ??= DotNetObjectReference.Create(this);
                await _module.InvokeVoidAsync("watchMenu", _trigger, _popup, AlignValue, _reference);
            }
            catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
            {
                // The menu still works, without the placement and the outside click.
            }
        }

        if (_pendingFocus)
        {
            _pendingFocus = false;
            await FocusTargetAsync();
        }
    }

    /// <summary>Moves the focus to the filter box or to the active entry.</summary>
    private async Task FocusTargetAsync()
    {
        if (ShowFilter)
        {
            await FocusAsync(FilterId);
            return;
        }

        if (_activeIndex >= 0)
        {
            await FocusAsync(ItemId(_activeIndex));
        }
    }

    /// <summary>Moves the focus to an element of the page, with the library's own JS module.</summary>
    private async Task FocusAsync(string id)
    {
        if (_disposed || _module is null)
        {
            return;
        }

        try
        {
            await _module.InvokeVoidAsync("focusById", id);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            // Without JavaScript the focus stays where it was.
        }
    }

    private async Task UnwatchAsync()
    {
        if (_disposed || !_watching)
        {
            return;
        }

        _watching = false;
        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.InvokeVoidAsync("unwatchMenu", _trigger);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            // The circuit is gone, and the listeners with it.
        }
    }

    /// <summary>Called by the browser when the user clicks outside the menu. Not meant for app code.</summary>
    [JSInvokable]
    public async Task CloseMenu()
    {
        await CloseAsync();
        await InvokeAsync(StateHasChanged);
    }

    public void Dispose()
    {
        _disposed = true;
        _reference?.Dispose();
        _reference = null;

        var module = _module;
        _module = null;
        if (module is not null)
        {
            _ = CleanupAsync(module);
        }

        GC.SuppressFinalize(this);
    }

    /// <summary>Removes the listeners of the menu and lets the module go.</summary>
    private async Task CleanupAsync(IJSObjectReference module)
    {
        try
        {
            if (_watching)
            {
                _watching = false;
                await module.InvokeVoidAsync("unwatchMenu", _trigger);
            }

            await module.DisposeAsync();
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            // The circuit is gone, and the listeners with it.
        }
    }
}
