using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using Trazos.UI.Internal;

namespace Trazos.UI.Components;

public partial class Tabs : ComponentBase, IAsyncDisposable
{
    private readonly List<TabItem> _tabs = [];
    private readonly string _id = "trazos-tabs-" + Guid.NewGuid().ToString("N")[..8];

    /// <summary>The tab the query string points to, when it matches one.</summary>
    private int? _queryIndex;
    private bool _queryApplied;
    private bool _listensToLocation;
    private bool _hasInitializedParams;
    private string? _lastParentActiveKey;
    private bool _disposed;
    private bool _defaultsApplied;

    /// <summary>The tab last scrolled into view with <see cref="TabsOverflow.Scroll"/>; -1 before the first.</summary>
    private int _scrolledIndex = -1;
    private IJSObjectReference? _module;

    // Resolved only with BindToQuery, so tabs keep rendering without a NavigationManager
    // (static HtmlRenderer, emails).
    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private NavigationManager Navigation => TrazosServices.GetRequiredService<NavigationManager>();

    /// <summary>
    /// Applies the app-wide default of <see cref="TrazosUIOptions.TabsOverflow"/> before the first
    /// parameters, so an explicit <see cref="Overflow"/> always wins.
    /// </summary>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_defaultsApplied)
        {
            _defaultsApplied = true;
            Overflow = TrazosServices.GetService<TrazosUIOptions>()?.TabsOverflow ?? TabsOverflow.Wrap;
        }

        return base.SetParametersAsync(parameters);
    }

    [Parameter]
    public TabsVariant Variant { get; set; } = TabsVariant.Underline;

    /// <summary>
    /// What the row of buttons does when it does not fit: <see cref="TabsOverflow.Wrap"/> onto more rows, or
    /// <see cref="TabsOverflow.Scroll"/> sideways on one row, with the active tab kept in view.
    /// Defaults to <see cref="TrazosUIOptions.TabsOverflow"/>.
    /// </summary>
    [Parameter]
    public TabsOverflow Overflow { get; set; }

    [Parameter]
    public int ActiveIndex { get; set; } = 0;

    [Parameter]
    public EventCallback<int> ActiveIndexChanged { get; set; }

    [Parameter]
    public string? ActiveKey { get; set; }

    [Parameter]
    public EventCallback<string?> ActiveKeyChanged { get; set; }

    /// <summary>
    /// Keeps the active tab in the query string of the URL, so Back and Forward restore it.
    /// Off by default: without it the component never touches the URL.
    /// </summary>
    [Parameter]
    public bool BindToQuery { get; set; }

    /// <summary>Name of the query parameter that holds the active tab. Defaults to "tab".</summary>
    [Parameter]
    public string QueryParameter { get; set; } = "tab";

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    public TabItem? ActiveTab
    {
        get
        {
            if (_tabs.Count == 0) return null;

            // The query string wins while it points to one of the tabs.
            if (_queryIndex is int queryIndex && queryIndex >= 0 && queryIndex < _tabs.Count)
            {
                return _tabs[queryIndex];
            }

            if (!string.IsNullOrEmpty(ActiveKey))
            {
                var match = _tabs.FirstOrDefault(t => string.Equals(t.Key, ActiveKey, StringComparison.OrdinalIgnoreCase));
                if (match != null) return match;
            }

            if (ActiveIndex >= 0 && ActiveIndex < _tabs.Count)
            {
                return _tabs[ActiveIndex];
            }

            return _tabs.FirstOrDefault();
        }
    }

    /// <summary>Id of the row of buttons, the element scrolled with <see cref="TabsOverflow.Scroll"/>.</summary>
    private string NavId => $"{_id}-nav";

    private string? OverflowClass => Overflow == TabsOverflow.Scroll ? "trazos-tabs-scroll" : null;

    private string VariantClass => Variant switch
    {
        TabsVariant.Pills => "pills",
        TabsVariant.Contained => "contained",
        _ => "underline"
    };

    /// <summary>The name of the query parameter, with the default when the app leaves it empty.</summary>
    private string QueryParameterName => string.IsNullOrWhiteSpace(QueryParameter) ? "tab" : QueryParameter;

    internal void AddTab(TabItem tab)
    {
        if (!_tabs.Contains(tab))
        {
            _tabs.Add(tab);
            StateHasChanged();
        }
    }

    internal void RemoveTab(TabItem tab)
    {
        if (_tabs.Remove(tab))
        {
            StateHasChanged();
        }
    }

    internal void NotifyTabChanged()
    {
        StateHasChanged();
    }

    protected override void OnParametersSet()
    {
        if (BindToQuery && !_listensToLocation)
        {
            Navigation.LocationChanged += HandleLocationChanged;
            _listensToLocation = true;
        }
        else if (!BindToQuery && _listensToLocation)
        {
            Navigation.LocationChanged -= HandleLocationChanged;
            _listensToLocation = false;
        }

        if (!_hasInitializedParams)
        {
            _hasInitializedParams = true;
            _lastParentActiveKey = ActiveKey;
            return;
        }

        if (!string.Equals(ActiveKey, _lastParentActiveKey, StringComparison.Ordinal))
        {
            _lastParentActiveKey = ActiveKey;
            if (BindToQuery && _queryApplied)
            {
                if (!string.IsNullOrEmpty(ActiveKey))
                {
                    var index = _tabs.FindIndex(t => string.Equals(t.Key, ActiveKey, StringComparison.OrdinalIgnoreCase));
                    if (index >= 0 && index != _queryIndex)
                    {
                        _queryIndex = index;
                        ActiveIndex = index;
                        WriteQuery(_tabs[index], index);
                    }
                }
                else
                {
                    _queryIndex = null;
                }
            }
        }
    }

    /// <summary>
    /// Reads the query string once the tabs are known, so the tab of the URL is the active one.
    /// The tabs register themselves while the first render runs, so the query is read afterwards.
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await ScrollActiveIntoViewAsync();

        if (!BindToQuery || _queryApplied || _tabs.Count == 0) return;
        _queryApplied = true;

        var resolved = ResolveFromUri(Navigation.Uri);
        if (resolved is null) return;

        await ApplySelectionAsync(resolved.Value);
        StateHasChanged();
    }

    /// <summary>
    /// With <see cref="TabsOverflow.Scroll"/>, scrolls the row so the active tab is in view, once per change
    /// of tab. Only the row moves, never the page. Best effort: without JavaScript nothing happens.
    /// </summary>
    private async Task ScrollActiveIntoViewAsync()
    {
        var active = ActiveTab is { } tab ? _tabs.IndexOf(tab) : -1;
        if (Overflow != TabsOverflow.Scroll || active < 0 || active == _scrolledIndex) return;
        _scrolledIndex = active;

        try
        {
            if (_module is null)
            {
                // Resolved lazily: a static HtmlRenderer (emails, reports) has no JS runtime.
                if (TrazosServices.GetService<IJSRuntime>() is not { } js) return;
                _module = await TrazosModule.ImportAsync(js);
            }

            await _module.InvokeVoidAsync("scrollActiveTabIntoView", NavId);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
        {
            // Best effort: ignore prerendering, a gone circuit, an unconfigured test JS runtime, or a script error.
        }
    }

    private async Task SelectTabAsync(TabItem tab, int index)
    {
        if (tab.Disabled) return;

        if (BindToQuery)
        {
            _queryIndex = index;
            WriteQuery(tab, index);
        }

        ActiveIndex = index;
        if (ActiveIndexChanged.HasDelegate)
        {
            await ActiveIndexChanged.InvokeAsync(index);
        }

        if (!string.IsNullOrEmpty(tab.Key))
        {
            ActiveKey = tab.Key;
            if (ActiveKeyChanged.HasDelegate)
            {
                await ActiveKeyChanged.InvokeAsync(tab.Key);
            }
        }

        StateHasChanged();
    }

    private bool IsTabActive(TabItem tab, int index)
    {
        if (_queryIndex is int queryIndex)
        {
            return index == queryIndex;
        }

        if (!string.IsNullOrEmpty(ActiveKey) && !string.IsNullOrEmpty(tab.Key))
        {
            return string.Equals(tab.Key, ActiveKey, StringComparison.OrdinalIgnoreCase);
        }

        return index == ActiveIndex || (ActiveTab == tab);
    }

    /// <summary>The tab the query string points to, or null when it points to none of them.</summary>
    private TabSelection? ResolveFromUri(string? uri)
    {
        if (_tabs.Count == 0) return null;

        var value = ReadQueryValue(uri, QueryParameterName);
        if (string.IsNullOrEmpty(value)) return null;

        for (var i = 0; i < _tabs.Count; i++)
        {
            var key = _tabs[i].Key;
            if (!string.IsNullOrEmpty(key) && string.Equals(key, value, StringComparison.OrdinalIgnoreCase))
            {
                return new TabSelection(i, key);
            }
        }

        // Tabs without a key are addressed by their position.
        if (_tabs.All(t => string.IsNullOrEmpty(t.Key))
            && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index)
            && index >= 0 && index < _tabs.Count)
        {
            return new TabSelection(index, null);
        }

        return null;
    }

    private async Task ApplySelectionAsync(TabSelection selection)
    {
        _queryIndex = selection.Index;

        ActiveIndex = selection.Index;
        if (ActiveIndexChanged.HasDelegate)
        {
            await ActiveIndexChanged.InvokeAsync(selection.Index);
        }

        ActiveKey = selection.Key;
        if (selection.Key != null && ActiveKeyChanged.HasDelegate)
        {
            await ActiveKeyChanged.InvokeAsync(selection.Key);
        }
    }

    /// <summary>Writes the selected tab to the query string, replacing the history entry.</summary>
    private void WriteQuery(TabItem tab, int index)
    {
        var value = !string.IsNullOrEmpty(tab.Key) ? tab.Key : index.ToString(CultureInfo.InvariantCulture);
        var uri = Navigation.GetUriWithQueryParameter(QueryParameterName, value);
        Navigation.NavigateTo(uri, replace: true);
    }

    private void HandleLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        if (!BindToQuery || _disposed) return;

        _ = InvokeAsync(async () =>
        {
            var resolved = ResolveFromUri(e.Location);
            if (resolved is not null && resolved.Value.Index == _queryIndex) return;

            if (resolved is null)
            {
                // The URL no longer points to a tab: the parameters of the app decide again.
                _queryIndex = null;
            }
            else
            {
                await ApplySelectionAsync(resolved.Value);
            }

            StateHasChanged();
        });
    }

    /// <summary>Reads a value of the query string of a URI.</summary>
    private static string? ReadQueryValue(string? uri, string name)
    {
        if (string.IsNullOrEmpty(uri)) return null;

        var queryStart = uri.IndexOf('?');
        if (queryStart < 0) return null;

        var queryEnd = uri.IndexOf('#', queryStart);
        var query = queryEnd < 0 ? uri[(queryStart + 1)..] : uri[(queryStart + 1)..queryEnd];

        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf('=');
            var rawName = separator < 0 ? pair : pair[..separator];
            if (!string.Equals(Uri.UnescapeDataString(rawName.Replace('+', ' ')), name, StringComparison.Ordinal)) continue;

            var rawValue = separator < 0 ? "" : pair[(separator + 1)..];
            return Uri.UnescapeDataString(rawValue.Replace('+', ' '));
        }

        return null;
    }

    private string GetTabHeaderId(TabItem tab, int index) => $"{_id}-tab-{tab.Key ?? index.ToString()}";
    private string GetTabPanelId(TabItem tab, int index) => $"{_id}-panel-{tab.Key ?? index.ToString()}";
    private string GetActiveHeaderId() => ActiveTab != null ? GetTabHeaderId(ActiveTab, _tabs.IndexOf(ActiveTab)) : string.Empty;
    private string GetActivePanelId() => ActiveTab != null ? GetTabPanelId(ActiveTab, _tabs.IndexOf(ActiveTab)) : string.Empty;

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_listensToLocation)
        {
            Navigation.LocationChanged -= HandleLocationChanged;
            _listensToLocation = false;
        }

        if (_module is null) return;

        try
        {
            await _module.DisposeAsync();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
        {
        }
    }

    /// <summary>The tab the query string points to: its position and its key, when it has one.</summary>
    private readonly record struct TabSelection(int Index, string? Key);
}
