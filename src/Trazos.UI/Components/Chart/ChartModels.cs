using System;
using System.Collections.Generic;
using System.Linq;

namespace Trazos.UI.Components;

/// <summary>One value of a chart series.</summary>
/// <param name="Value">The value. <see langword="null"/> leaves a gap: a line is cut there and no bar is drawn.</param>
/// <param name="Partial">
/// The value is not final yet, such as the month in progress. The line reaches it dashed with a
/// hollow marker, and a bar is drawn lighter.
/// </param>
/// <param name="Note">Explains a partial value in the tooltip and the table.</param>
public sealed record ChartPoint(decimal? Value, bool Partial = false, string? Note = null)
{
    /// <summary>A point with no value.</summary>
    public static ChartPoint Empty { get; } = new((decimal?)null);

    /// <summary>Lets a plain number stand for a point: <c>Points = [10m, 12m]</c>.</summary>
    public static implicit operator ChartPoint(decimal value) => new(value);
}

/// <summary>One series of a chart.</summary>
/// <param name="Key">Stable key: the color, the emphasis and the hidden state follow it.</param>
/// <param name="Name">The name of the legend, the tooltip and the table.</param>
/// <param name="Points">One point per category, in the order of the categories. Missing or null points are gaps.</param>
public sealed record ChartSeries(string Key, string Name, IReadOnlyList<ChartPoint?> Points)
{
    /// <summary>A series from plain values, where <see langword="null"/> is a gap.</summary>
    public static ChartSeries FromValues(string key, string name, IEnumerable<decimal?> values) =>
        new(key, name, values.Select(value => (ChartPoint?)new ChartPoint(value)).ToList());

    /// <summary>The point at a category; missing points are empty.</summary>
    internal ChartPoint PointAt(int index) =>
        index >= 0 && index < Points.Count && Points[index] is { } point ? point : ChartPoint.Empty;
}

/// <summary>What a click or Enter on a point or a bar reports.</summary>
/// <param name="CategoryIndex">Position of the category.</param>
/// <param name="Category">Label of the category.</param>
/// <param name="Series">The series of the point.</param>
/// <param name="Point">The point.</param>
public sealed record ChartPointClick(int CategoryIndex, string Category, ChartSeries Series, ChartPoint Point);

/// <summary>How a <see cref="BarChart"/> lays out the series of a category.</summary>
public enum BarChartMode
{
    /// <summary>Side by side.</summary>
    Grouped,

    /// <summary>One on top of the other.</summary>
    Stacked,

    /// <summary>Stacked to 100 %: the share of each series.</summary>
    StackedPercent,
}

/// <summary>The direction of the bars of a <see cref="BarChart"/>.</summary>
public enum ChartOrientation
{
    /// <summary>Vertical bars, categories along the bottom.</summary>
    Vertical,

    /// <summary>Horizontal rows, categories on the left. Suits rankings with long names.</summary>
    Horizontal,
}
