using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Components;

namespace Trazos.UI.Components;

/// <summary>
/// Bars to compare and to show composition: grouped, stacked or stacked to 100 %, vertical or
/// horizontal, with an optional reference line. The value axis always starts at zero. SVG only,
/// no chart library.
/// </summary>
public partial class BarChart : ChartBase
{
    /// <summary>Bars side by side, stacked, or stacked to 100 %. Defaults to <see cref="BarChartMode.Grouped"/>.</summary>
    [Parameter]
    public BarChartMode Mode { get; set; } = BarChartMode.Grouped;

    /// <summary>Vertical bars, or horizontal rows for rankings with long names.</summary>
    [Parameter]
    public ChartOrientation Orientation { get; set; } = ChartOrientation.Vertical;

    /// <summary>Draws a dashed reference line at this value, such as a cap. In <see cref="BarChartMode.StackedPercent"/> it is a percent.</summary>
    [Parameter]
    public decimal? ReferenceValue { get; set; }

    /// <summary>The label of the reference line.</summary>
    [Parameter]
    public string? ReferenceLabel { get; set; }

    internal override string Kind => "bar";

    internal override bool CategoriesAlongX => !IsHorizontal;

    private bool IsHorizontal => Orientation == ChartOrientation.Horizontal;

    private bool IsPercent => Mode == BarChartMode.StackedPercent;

    private double TopExtra => IsHorizontal && ReferenceValue is not null && !string.IsNullOrEmpty(ReferenceLabel) ? 16 : 0;

    internal override int PlotHeight
    {
        get
        {
            if (Height is int height) return height;
            if (!IsHorizontal) return ChartMath.DefaultHeight;
            var rowHeight = Mode == BarChartMode.Grouped ? Math.Max(28, Visible.Count * 14 + 10) : 32;
            return (int)(8 + TopExtra + 24 + Math.Max(1, Categories.Count) * rowHeight);
        }
    }

    /// <summary>One bar or segment, along the value axis and across the band.</summary>
    private sealed record BarSegment(int Category, ChartSeriesEntry Entry, double From, double To, double Offset, double Thickness, bool Stacked, bool Partial);

    /// <summary>A bar ready to draw.</summary>
    private sealed record BarRect(BarSegment Segment, double X, double Y, double Width, double Height);

    private string FormatBarAxis(double value) =>
        IsPercent ? ChartMath.Percent(ToDecimal(value), FormatCulture) : FormatAxis(value);

    private void BuildLayout()
    {
        if (IsHorizontal)
        {
            VerticalAxes = null;
            HorizontalAxes = new HorizontalLayout(Width, PlotHeight, Domain(), Categories, FormatBarAxis, TopExtra);
        }
        else
        {
            HorizontalAxes = null;
            VerticalAxes = new VerticalLayout(Width, PlotHeight, Domain(), Categories, FormatBarAxis);
        }
    }

    private double Band => VerticalAxes?.Band ?? HorizontalAxes?.Band ?? 0;

    private double Center(int index) => VerticalAxes?.Center(index) ?? HorizontalAxes?.Center(index) ?? 0;

    private double ValueAt(double value) => VerticalAxes?.Y(value) ?? HorizontalAxes?.X(value) ?? 0;

    private static double PositiveTotal(IReadOnlyList<ChartSeriesEntry> visible, int category) =>
        visible.Sum(entry => entry.Series.PointAt(category).Value is decimal value && value > 0 ? (double)value : 0);

    private ChartDomain Domain()
    {
        var visible = Visible;
        double min = 0, max = 0;
        if (IsPercent)
        {
            max = 100;
        }
        else
        {
            for (var i = 0; i < Categories.Count; i++)
            {
                if (Mode == BarChartMode.Stacked)
                {
                    max = Math.Max(max, PositiveTotal(visible, i));
                    continue;
                }

                foreach (var entry in visible)
                {
                    if (entry.Series.PointAt(i).Value is not decimal value) continue;
                    min = Math.Min(min, (double)value);
                    max = Math.Max(max, (double)value);
                }
            }
        }

        if (ReferenceValue is decimal reference)
        {
            min = Math.Min(min, (double)reference);
            max = Math.Max(max, (double)reference);
        }

        return new ChartDomain(min, max);
    }

    private List<BarSegment> Segments()
    {
        var visible = Visible;
        var band = Band;
        var result = new List<BarSegment>();
        for (var i = 0; i < Categories.Count; i++)
        {
            if (Mode == BarChartMode.Grouped)
            {
                var k = Math.Max(1, visible.Count);
                var group = Math.Min(band * 0.76, k * 40 + (k - 1) * ChartMath.BarGap);
                var thickness = Math.Max(1, (group - ChartMath.BarGap * (k - 1)) / k);
                for (var j = 0; j < visible.Count; j++)
                {
                    var point = visible[j].Series.PointAt(i);
                    if (point.Value is not decimal value) continue;
                    result.Add(new BarSegment(i, visible[j], 0, (double)value,
                        Center(i) - group / 2 + j * (thickness + ChartMath.BarGap), thickness, false, point.Partial));
                }

                continue;
            }

            var barThickness = Math.Min(band * 0.6, 48);
            var total = PositiveTotal(visible, i);
            double sum = 0;
            foreach (var entry in visible)
            {
                var point = entry.Series.PointAt(i);
                if (point.Value is not decimal raw || raw <= 0) continue;
                var value = IsPercent ? (total == 0 ? 0 : (double)raw / total * 100) : (double)raw;
                result.Add(new BarSegment(i, entry, sum, sum + value, Center(i) - barThickness / 2, barThickness, sum > 0, point.Partial));
                sum += value;
            }
        }

        return result;
    }

    private IEnumerable<BarRect> Rects() =>
        Segments().Select(segment =>
        {
            var a = ValueAt(segment.From);
            var b = ValueAt(segment.To);
            var start = Math.Min(a, b);
            var size = Math.Max(1, Math.Abs(b - a));
            if (segment.Stacked && size > ChartMath.BarGap * 2)
            {
                // Leaves the gap on the side of the segment below.
                if (IsHorizontal) start += ChartMath.BarGap;
                size -= ChartMath.BarGap;
            }

            return IsHorizontal
                ? new BarRect(segment, start, segment.Offset, size, segment.Thickness)
                : new BarRect(segment, segment.Offset, start, segment.Thickness, size);
        });

    private string BarClass(BarSegment segment)
    {
        var classes = new List<string> { "trazos-chart-bar" };
        if (segment.Partial) classes.Add("trazos-chart-bar-partial");
        var isActive = Active?.Category == segment.Category;
        if (isActive) classes.Add("trazos-chart-bar-active");
        if (isActive && Active?.SeriesKey == segment.Entry.Series.Key) classes.Add("trazos-chart-bar-focused");
        if (HasClick) classes.Add("trazos-chart-bar-clickable");
        return string.Join(' ', classes);
    }

    private string ReferenceAnchor(double at)
    {
        var half = string.IsNullOrEmpty(ReferenceLabel) ? 0 : ChartMath.TextWidth(ReferenceLabel) / 2;
        if (at + half > Width - 4) return "end";
        return HorizontalAxes is { } layout && at - half < layout.X0 ? "start" : "middle";
    }

    internal override IReadOnlyList<ChartTooltipRow> RowsAt(int category)
    {
        var visible = Visible;
        var total = PositiveTotal(visible, category);
        var rows = visible.Select(entry =>
        {
            var point = entry.Series.PointAt(category);
            var value = PointText(point);
            if (IsPercent && point.Value is decimal raw && total > 0)
            {
                var share = ToDecimal(Math.Max(0, (double)raw) / total * 100);
                value = $"{value} ({ChartMath.Percent(share, FormatCulture, 1)})";
            }

            return new ChartTooltipRow(entry.Series.Key, entry.Series.Name, entry.Color, value, PartialNote(point));
        }).ToList();

        if (Mode != BarChartMode.Grouped && visible.Count > 1)
        {
            rows.Add(new ChartTooltipRow("__total", Localization.ChartTotalText, string.Empty, FormatValue(ToDecimal(total)), null, true));
        }

        return rows;
    }

    internal override string TooltipStyleAt(int category)
    {
        if (VerticalAxes is null && HorizontalAxes is null) BuildLayout();
        return HorizontalAxes is { } horizontal
            ? horizontal.TooltipStyle(Width, PlotHeight, category)
            : VerticalAxes!.TooltipStyle(Width, category);
    }
}
