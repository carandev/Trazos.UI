using System;
using System.Collections.Generic;
using System.Linq;

namespace Trazos.UI.Components;

/// <summary>The low and high end of the values a chart shows.</summary>
internal readonly record struct ChartDomain(double Min, double Max);

/// <summary>
/// Categories along the x axis and values along the y axis, for a measured width. Mirrors
/// <c>verticalLayout</c> of <c>layout.ts</c>.
/// </summary>
internal sealed class VerticalLayout
{
    public double X0 { get; }
    public double X1 { get; }
    public double Y0 { get; }
    public double Y1 { get; }

    /// <summary>Width of the band of one category.</summary>
    public double Band { get; }
    public IReadOnlyList<double> Ticks { get; }
    public IReadOnlyList<string> TickLabels { get; }

    /// <summary>Every how many categories a label shows.</summary>
    public int Step { get; }

    /// <summary>The category labels, shortened to the width they have.</summary>
    public IReadOnlyList<string> Labels { get; }

    public VerticalLayout(double width, double height, ChartDomain domain, IReadOnlyList<string> categories, Func<double, string> formatAxis)
    {
        Y0 = 12;
        Y1 = Math.Max(Y0 + 20, height - 28);
        Ticks = ChartMath.NiceTicks(domain.Min, domain.Max, ChartMath.TickCount(Y1 - Y0, 48));
        TickLabels = Ticks.Select(formatAxis).ToList();
        X0 = Math.Max(28, Math.Ceiling(TickLabels.Max(ChartMath.TextWidth) + 10));
        X1 = Math.Max(X0 + 20, width - 12);
        Band = (X1 - X0) / Math.Max(1, categories.Count);
        Step = ChartMath.LabelStep(categories, Band);
        var room = Band * Step - 4;
        Labels = categories.Select(label => ChartMath.FitText(label, room)).ToList();
    }

    public double Center(int index) => X0 + Band * (index + 0.5);

    public double Y(double value) => ChartMath.Scale(value, Ticks, Y1, Y0);

    /// <summary>Puts the tooltip beside a category, on the side with more room.</summary>
    public string TooltipStyle(double width, int index)
    {
        var x = Center(index);
        return x <= width / 2
            ? $"left:{ChartMath.Px(Math.Round(x + 12))}px;top:{ChartMath.Px(Y0)}px;max-width:{ChartMath.Px(Math.Round(width - x - 24))}px"
            : $"right:{ChartMath.Px(Math.Round(width - x + 12))}px;top:{ChartMath.Px(Y0)}px;max-width:{ChartMath.Px(Math.Round(x - 24))}px";
    }
}

/// <summary>
/// Categories along the y axis and values along the x axis, for a measured width. Mirrors
/// <c>horizontalLayout</c> of <c>layout.ts</c>.
/// </summary>
internal sealed class HorizontalLayout
{
    public double X0 { get; }
    public double X1 { get; }
    public double Y0 { get; }
    public double Y1 { get; }

    /// <summary>Height of the band of one category.</summary>
    public double Band { get; }
    public IReadOnlyList<double> Ticks { get; }
    public IReadOnlyList<string> TickLabels { get; }
    public IReadOnlyList<string> Labels { get; }

    public HorizontalLayout(double width, double height, ChartDomain domain, IReadOnlyList<string> categories, Func<double, string> formatAxis, double topExtra)
    {
        Y0 = 8 + topExtra;
        Y1 = Math.Max(Y0 + 20, height - 24);
        var widestCategory = categories.Count == 0 ? 0 : categories.Max(ChartMath.TextWidth);
        X0 = Math.Round(Math.Max(40, Math.Min(widestCategory + 12, width * 0.4)), MidpointRounding.AwayFromZero);
        var roughLabel = Math.Max(ChartMath.TextWidth(formatAxis(domain.Max)), ChartMath.TextWidth(formatAxis(domain.Min)));
        var roughRight = Math.Max(16, roughLabel / 2 + 4);
        Ticks = ChartMath.NiceTicks(domain.Min, domain.Max, ChartMath.TickCount(width - X0 - roughRight, roughLabel + 24));
        TickLabels = Ticks.Select(formatAxis).ToList();
        var right = Math.Max(16, ChartMath.TextWidth(TickLabels.Count > 0 ? TickLabels[^1] : string.Empty) / 2 + 4);
        X1 = Math.Max(X0 + 20, width - right);
        Band = (Y1 - Y0) / Math.Max(1, categories.Count);
        var room = X0 - 10;
        Labels = categories.Select(label => ChartMath.FitText(label, room)).ToList();
    }

    public double Center(int index) => Y0 + Band * (index + 0.5);

    public double X(double value) => ChartMath.Scale(value, Ticks, X0, X1);

    /// <summary>Puts the tooltip under or over a row, on the side with more room.</summary>
    public string TooltipStyle(double width, double height, int index)
    {
        var y = Center(index);
        var offset = Math.Round(Band / 2 + 4);
        var left = X0 + 8;
        var maxWidth = Math.Round(width - left - 16);
        return y <= height / 2
            ? $"left:{ChartMath.Px(left)}px;top:{ChartMath.Px(Math.Round(y + offset))}px;max-width:{ChartMath.Px(maxWidth)}px"
            : $"left:{ChartMath.Px(left)}px;bottom:{ChartMath.Px(Math.Round(height - y + offset))}px;max-width:{ChartMath.Px(maxWidth)}px";
    }
}
