using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Trazos.UI.Components;

/// <summary>A series with what the chart needs to draw it.</summary>
internal sealed record ChartSeriesEntry(ChartSeries Series, int Index, int? Slot, string Color, bool Hidden, bool Emphasized);

/// <summary>The point the pointer or the keyboard is on. <c>SeriesKey</c> is null for the whole category.</summary>
internal sealed record ChartActive(int Category, string? SeriesKey);

/// <summary>One line of the tooltip.</summary>
internal sealed record ChartTooltipRow(string Key, string Name, string Color, string Value, string? Note, bool Total = false);

/// <summary>
/// What <see cref="LineChart"/> and <see cref="BarChart"/> share: the data, the texts, the
/// legend, the keyboard, the tooltip and the table. Not meant to be derived from by apps.
/// </summary>
public abstract class ChartBase : ComponentBase
{
    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private bool _trazosLocalized;
    private readonly HashSet<string> _hidden = [];
    private List<ChartSeriesEntry> _entries = [];

    /// <summary>The texts of the registered <see cref="TrazosLocalization"/>.</summary>
    internal TrazosLocalization Localization { get; private set; } = TrazosLocalization.Default();

    /// <summary>Title of the chart, also its accessible name.</summary>
    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    /// <summary>Shows the title to screen readers only, such as inside a card that already names the chart.</summary>
    [Parameter]
    public bool HideTitle { get; set; }

    /// <summary>A line under the title.</summary>
    [Parameter]
    public string? Description { get; set; }

    /// <summary>What the chart says, for screen readers. Defaults to a summary of the series and the categories.</summary>
    [Parameter]
    public string? Summary { get; set; }

    /// <summary>The labels of the categories, such as the months.</summary>
    [Parameter]
    public IReadOnlyList<string> Categories { get; set; } = [];

    /// <summary>The series, each with one point per category.</summary>
    [Parameter]
    public IReadOnlyList<ChartSeries> Series { get; set; } = [];

    /// <summary>Writes a value in full, for the tooltip and the table. Defaults to the number of the culture.</summary>
    [Parameter]
    public Func<decimal, string>? ValueFormat { get; set; }

    /// <summary>Writes a value of the axis. Defaults to a compact number such as 12 M, with <see cref="AxisPrefix"/> and <see cref="AxisSuffix"/>.</summary>
    [Parameter]
    public Func<decimal, string>? AxisFormat { get; set; }

    /// <summary>Goes before the compact numbers of the axis, such as <c>"$ "</c>.</summary>
    [Parameter]
    public string? AxisPrefix { get; set; }

    /// <summary>Goes after the compact numbers of the axis, such as <c>" h"</c>.</summary>
    [Parameter]
    public string? AxisSuffix { get; set; }

    /// <summary>Keys of the series to highlight: they keep their colors and the rest turns gray.</summary>
    [Parameter]
    public IReadOnlyCollection<string>? EmphasizedKeys { get; set; }

    /// <summary>Height of the plot, in pixels.</summary>
    [Parameter]
    public int? Height { get; set; }

    /// <summary>Shows a placeholder while the data loads.</summary>
    [Parameter]
    public bool Loading { get; set; }

    /// <summary>Text of the empty state, when no series has a value.</summary>
    [Parameter]
    public string? EmptyText { get; set; }

    /// <summary>Extra content of the empty state, such as an action.</summary>
    [Parameter]
    public RenderFragment? EmptyContent { get; set; }

    /// <summary>Header of the column of categories in the table.</summary>
    [Parameter]
    public string? CategoryLabel { get; set; }

    /// <summary>Whether the table with the data shows. Bindable.</summary>
    [Parameter]
    public bool ShowTable { get; set; }

    [Parameter]
    public EventCallback<bool> ShowTableChanged { get; set; }

    /// <summary>Shows the button that shows and hides the table. Defaults to <see langword="true"/>.</summary>
    [Parameter]
    public bool ShowTableToggle { get; set; } = true;

    /// <summary>Raised on a click or Enter on a point or a bar.</summary>
    [Parameter]
    public EventCallback<ChartPointClick> OnPointClick { get; set; }

    /// <summary>Culture of the numbers. Defaults to the culture of the localization and then to the current culture.</summary>
    [Parameter]
    public CultureInfo? Culture { get; set; }

    /// <summary>Extra CSS classes.</summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>Extra HTML attributes of the root element.</summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    internal string Id { get; } = "trazos-chart-" + Guid.NewGuid().ToString("N")[..8];

    /// <summary>The measured width of the chart, in pixels.</summary>
    internal int Width { get; private set; } = ChartMath.DefaultWidth;

    internal ChartActive? Active { get; private set; }

    /// <summary>The axes of the last render, when the categories go along the bottom.</summary>
    internal VerticalLayout? VerticalAxes { get; set; }

    /// <summary>The axes of the last render, when the categories go on the left.</summary>
    internal HorizontalLayout? HorizontalAxes { get; set; }

    /// <summary>The text of the live region, set by the keyboard only.</summary>
    internal string Announcement { get; private set; } = string.Empty;

    internal CultureInfo FormatCulture => Culture ?? Localization.Culture ?? CultureInfo.CurrentCulture;

    internal IReadOnlyList<ChartSeriesEntry> Entries => _entries;

    internal IReadOnlyList<ChartSeriesEntry> Visible => _entries.Where(entry => !entry.Hidden).ToList();

    internal bool IsEmpty => Series.Count == 0 || ChartMath.HasNoValues(Series, Categories.Count);

    internal bool HasClick => OnPointClick.HasDelegate;

    internal string SummaryText => Summary ?? ChartMath.Fill(
        Localization.ChartSummaryFormat,
        Series.Count.ToString(CultureInfo.InvariantCulture),
        Categories.Count.ToString(CultureInfo.InvariantCulture),
        Categories.Count > 0 ? Categories[0] : string.Empty,
        Categories.Count > 0 ? Categories[^1] : string.Empty);

    /// <summary><c>line</c> or <c>bar</c>, for the class of the root and the swatches of the legend.</summary>
    internal abstract string Kind { get; }

    /// <summary>The arrow keys that move between categories: left and right, or up and down.</summary>
    internal abstract bool CategoriesAlongX { get; }

    /// <summary>The height of the plot, in pixels.</summary>
    internal abstract int PlotHeight { get; }

    /// <summary>The lines of the tooltip of a category.</summary>
    internal abstract IReadOnlyList<ChartTooltipRow> RowsAt(int category);

    /// <summary>Where the tooltip of a category goes.</summary>
    internal abstract string TooltipStyleAt(int category);

    /// <summary>The keys of the series the keyboard can stop on at a category.</summary>
    internal IReadOnlyList<string> SeriesAt(int category) =>
        Visible.Where(entry => entry.Series.PointAt(category).Value is not null).Select(entry => entry.Series.Key).ToList();

    /// <summary>
    /// Loads the default texts from the registered <see cref="TrazosLocalization"/> before the first
    /// parameters are applied, so an explicit parameter always wins.
    /// </summary>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_trazosLocalized)
        {
            _trazosLocalized = true;
            Localization = TrazosLocalization.Resolve(TrazosServices);
        }

        return base.SetParametersAsync(parameters);
    }

    protected override void OnParametersSet()
    {
        _hidden.RemoveWhere(key => Series.All(series => series.Key != key));
        BuildEntries();
    }

    private void BuildEntries()
    {
        var slots = ChartMath.ColorSlots(Series, EmphasizedKeys);
        var emphasized = EmphasizedKeys is null ? new HashSet<string>() : new HashSet<string>(EmphasizedKeys);
        _entries = Series
            .Select((series, index) => new ChartSeriesEntry(
                series,
                index,
                slots[index],
                ChartMath.SlotColor(slots[index]),
                _hidden.Contains(series.Key),
                emphasized.Contains(series.Key)))
            .ToList();
    }

    internal string FormatValue(decimal value) =>
        ValueFormat is not null ? ValueFormat(value) : TrazosFormat.Number(value, FormatCulture, maximumDecimals: 2);

    internal string FormatAxis(double value)
    {
        var number = ToDecimal(value);
        return AxisFormat is not null
            ? AxisFormat(number)
            : string.Concat(AxisPrefix, ChartMath.Compact(number, FormatCulture, Localization), AxisSuffix);
    }

    internal static decimal ToDecimal(double value) =>
        value is > (double)decimal.MaxValue or < (double)decimal.MinValue || double.IsNaN(value) ? 0 : (decimal)value;

    internal string PointText(ChartPoint point) => point.Value is decimal value ? FormatValue(value) : "—";

    internal string? PartialNote(ChartPoint point) => point.Partial ? point.Note ?? Localization.ChartPartialText : null;

    internal void SetActive(int category, string? seriesKey)
    {
        if (Active is { } current && current.Category == category && current.SeriesKey == seriesKey) return;
        Active = new ChartActive(category, seriesKey);
        StateHasChanged();
    }

    internal void ClearActive()
    {
        if (Active is null) return;
        Active = null;
        StateHasChanged();
    }

    internal void ToggleSeries(string key)
    {
        if (!_hidden.Remove(key))
        {
            // The last visible series stays: a chart with nothing to draw says nothing.
            if (Series.Count(series => !_hidden.Contains(series.Key)) <= 1) return;
            _hidden.Add(key);
        }

        BuildEntries();
        StateHasChanged();
    }

    internal async Task ToggleTableAsync()
    {
        ShowTable = !ShowTable;
        await ShowTableChanged.InvokeAsync(ShowTable);
        StateHasChanged();
    }

    /// <summary>Reports a point: the series given, or the first visible one with a value.</summary>
    internal async Task PickAsync(int category, string? seriesKey)
    {
        if (!OnPointClick.HasDelegate) return;
        var visible = Visible;
        var entry = seriesKey is not null
            ? visible.FirstOrDefault(item => item.Series.Key == seriesKey)
            : visible.FirstOrDefault(item => item.Series.PointAt(category).Value is not null);
        if (entry is null) return;
        var point = entry.Series.PointAt(category);
        if (point.Value is null) return;
        var label = category < Categories.Count ? Categories[category] : string.Empty;
        await OnPointClick.InvokeAsync(new ChartPointClick(category, label, entry.Series, point));
    }

    private static string RowText(ChartTooltipRow row) =>
        row.Note is null ? $"{row.Name} {row.Value}" : $"{row.Name} {row.Value} ({row.Note})";

    private string CategoryText(int category) => category < Categories.Count ? Categories[category] : string.Empty;

    private void MoveTo(int category)
    {
        var keys = SeriesAt(category);
        var seriesKey = Active?.SeriesKey is { } key && keys.Contains(key) ? key : null;
        Active = new ChartActive(category, seriesKey);
        Announcement = $"{CategoryText(category)}: {string.Join("; ", RowsAt(category).Select(RowText))}";
    }

    /// <summary>Moves through the data with the keyboard, the same way as the React charts.</summary>
    internal async Task HandleKeyAsync(string key)
    {
        var count = Categories.Count;
        if (count == 0) return;
        var nextCategory = CategoriesAlongX ? "ArrowRight" : "ArrowDown";
        var previousCategory = CategoriesAlongX ? "ArrowLeft" : "ArrowUp";
        var nextSeries = CategoriesAlongX ? "ArrowDown" : "ArrowRight";
        var previousSeries = CategoriesAlongX ? "ArrowUp" : "ArrowLeft";
        var current = Active?.Category;

        if (key == nextCategory)
        {
            MoveTo(current is int at ? Math.Min(count - 1, at + 1) : 0);
        }
        else if (key == previousCategory)
        {
            MoveTo(current is int at ? Math.Max(0, at - 1) : count - 1);
        }
        else if (key == "Home")
        {
            MoveTo(0);
        }
        else if (key == "End")
        {
            MoveTo(count - 1);
        }
        else if (key == nextSeries || key == previousSeries)
        {
            var category = current ?? 0;
            var keys = SeriesAt(category);
            if (keys.Count == 0)
            {
                MoveTo(category);
            }
            else
            {
                var at = Active?.SeriesKey is { } activeKey ? IndexOf(keys, activeKey) : -1;
                var step = key == nextSeries ? 1 : -1;
                var index = at < 0 ? (step > 0 ? 0 : keys.Count - 1) : (at + step + keys.Count) % keys.Count;
                var seriesKey = keys[index];
                Active = new ChartActive(category, seriesKey);
                var row = RowsAt(category).FirstOrDefault(item => item.Key == seriesKey);
                Announcement = $"{CategoryText(category)}, {(row is null ? string.Empty : RowText(row))}";
            }
        }
        else if (key is "Enter" or " ")
        {
            if (Active is { } active) await PickAsync(active.Category, active.SeriesKey);
            return;
        }
        else if (key == "Escape")
        {
            ClearActive();
            return;
        }
        else
        {
            return;
        }

        StateHasChanged();
    }

    private static int IndexOf(IReadOnlyList<string> keys, string key)
    {
        for (var i = 0; i < keys.Count; i++)
        {
            if (keys[i] == key) return i;
        }

        return -1;
    }

    /// <summary>Called by the browser when the width of the chart changes. Not meant for app code.</summary>
    [JSInvokable]
    public void SetWidth(int width)
    {
        if (width <= 0 || width == Width) return;
        Width = width;
        StateHasChanged();
    }
}
