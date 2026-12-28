using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Components;

namespace Trazos.UI.Components;

/// <summary>
/// Series over time as lines: a value of <see langword="null"/> cuts the line, a partial value is
/// reached with a dashed line and a hollow marker, and emphasized series keep their colors while
/// the rest turn gray. SVG only, no chart library.
/// </summary>
public partial class LineChart : ChartBase
{
    /// <summary>Starts the value axis at zero. Defaults to <see langword="true"/>; <see langword="false"/> fits the axis to the values.</summary>
    [Parameter]
    public bool IncludeZero { get; set; } = true;

    internal override string Kind => "line";

    internal override bool CategoriesAlongX => true;

    internal override int PlotHeight => Height ?? ChartMath.DefaultHeight;

    /// <summary>A run of the line between two gaps, solid or dashed.</summary>
    private sealed record LineRun(bool Dashed, List<(double X, double Y)> Points);

    private VerticalLayout BuildLayout()
    {
        var layout = new VerticalLayout(Width, PlotHeight, Domain(), Categories, FormatAxis);
        VerticalAxes = layout;
        return layout;
    }

    private ChartDomain Domain()
    {
        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;
        foreach (var entry in Visible)
        {
            for (var i = 0; i < Categories.Count; i++)
            {
                if (entry.Series.PointAt(i).Value is not decimal value) continue;
                min = Math.Min(min, (double)value);
                max = Math.Max(max, (double)value);
            }
        }

        if (min > max) return new ChartDomain(0, 1);
        if (IncludeZero) return new ChartDomain(Math.Min(0, min), Math.Max(0, max));
        if (min == max) return new ChartDomain(min - Math.Abs(min) * 0.1 - 1, max + Math.Abs(max) * 0.1 + 1);
        var pad = (max - min) * 0.05;
        return new ChartDomain(min - pad, max + pad);
    }

    /// <summary>Splits a series into runs: a gap cuts the line, and a segment that touches a partial point is dashed.</summary>
    private List<LineRun> Runs(ChartSeries series, VerticalLayout layout)
    {
        var runs = new List<LineRun>();
        LineRun? current = null;
        for (var i = 0; i < Categories.Count - 1; i++)
        {
            var from = series.PointAt(i);
            var to = series.PointAt(i + 1);
            if (from.Value is not decimal a || to.Value is not decimal b)
            {
                current = null;
                continue;
            }

            var dashed = from.Partial || to.Partial;
            var end = (layout.Center(i + 1), layout.Y((double)b));
            if (current is not null && current.Dashed == dashed)
            {
                current.Points.Add(end);
            }
            else
            {
                current = new LineRun(dashed, [(layout.Center(i), layout.Y((double)a)), end]);
                runs.Add(current);
            }
        }

        return runs;
    }

    private static string PathOf(List<(double X, double Y)> points)
    {
        var builder = new StringBuilder();
        for (var i = 0; i < points.Count; i++)
        {
            if (i > 0) builder.Append(' ');
            builder.Append(i == 0 ? 'M' : 'L')
                .Append(ChartMath.Px(Math.Round(points[i].X, 1)))
                .Append(' ')
                .Append(ChartMath.Px(Math.Round(points[i].Y, 1)));
        }

        return builder.ToString();
    }

    /// <summary>Drawing order: muted series below, emphasized ones on top.</summary>
    private IEnumerable<ChartSeriesEntry> Ordered() =>
        Visible.OrderBy(entry => entry.Emphasized ? 2 : entry.Slot is null ? 0 : 1);

    private string LineClass(ChartSeriesEntry entry, bool dashed)
    {
        var classes = new List<string> { "trazos-chart-line" };
        if (entry.Emphasized) classes.Add("trazos-chart-line-emphasized");
        if (entry.Slot is null) classes.Add("trazos-chart-line-muted");
        if (Active?.SeriesKey == entry.Series.Key) classes.Add("trazos-chart-line-active");
        if (dashed) classes.Add("trazos-chart-line-partial");
        return string.Join(' ', classes);
    }

    internal override IReadOnlyList<ChartTooltipRow> RowsAt(int category) =>
        Visible.Select(entry =>
        {
            var point = entry.Series.PointAt(category);
            return new ChartTooltipRow(entry.Series.Key, entry.Series.Name, entry.Color, PointText(point), PartialNote(point));
        }).ToList();

    internal override string TooltipStyleAt(int category) =>
        (VerticalAxes ?? BuildLayout()).TooltipStyle(Width, category);

    private void HoverCategory(int category) => SetActive(category, null);

    private async System.Threading.Tasks.Task ClickCategoryAsync(int category)
    {
        if (Visible.Count == 1) await PickAsync(category, null);
    }
}
