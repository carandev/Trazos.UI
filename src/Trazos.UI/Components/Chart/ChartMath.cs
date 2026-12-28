using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Trazos.UI.Components;

/// <summary>
/// The math every chart shares: the ticks of the axis, the compact numbers of the axis, the
/// colors of the series and how many category labels fit. Mirrors <c>chartMath.ts</c> of the
/// React package, so both stacks draw the same chart from the same data.
/// </summary>
internal static partial class ChartMath
{
    /// <summary>Width used before the chart could measure its container.</summary>
    public const int DefaultWidth = 640;

    /// <summary>Height of the plot when the app sets none.</summary>
    public const int DefaultHeight = 280;

    /// <summary>Average width of one character of the axis labels, used to estimate how much text fits.</summary>
    public const double CharWidth = 6.6;

    /// <summary>The number of series colors. Past it a series is drawn muted.</summary>
    public const int SeriesColors = 5;

    /// <summary>Separation between the bars of a group and between stacked segments, in pixels.</summary>
    public const double BarGap = 2;

    /// <summary>Writes an SVG coordinate, always with a point.</summary>
    public static string Px(double value) =>
        Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Whether no series has a single value, so the chart shows its empty state.</summary>
    public static bool HasNoValues(IReadOnlyList<ChartSeries> series, int categories)
    {
        foreach (var item in series)
        {
            for (var i = 0; i < categories; i++)
            {
                if (item.PointAt(i).Value is not null) return false;
            }
        }

        return true;
    }

    /// <summary>A round step for an axis: 1, 2, 2.5 or 5 times a power of ten.</summary>
    public static double NiceStep(double rough)
    {
        if (!(rough > 0) || double.IsInfinity(rough)) return 1;
        var power = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        var fraction = rough / power;
        var nice = fraction <= 1 ? 1 : fraction <= 2 ? 2 : fraction <= 2.5 ? 2.5 : fraction <= 5 ? 5 : 10;
        return nice * power;
    }

    /// <summary>Removes the floating point noise of a tick, such as 0.30000000000000004.</summary>
    private static double Clean(double value)
    {
        if (value == 0) return 0;
        var digits = 12 - (int)Math.Floor(Math.Log10(Math.Abs(value))) - 1;
        var rounded = digits is >= 0 and <= 15 ? Math.Round(value, digits) : value;
        return rounded == 0 ? 0 : rounded;
    }

    /// <summary>
    /// The ticks of a value axis: round numbers that cover the domain, about <paramref name="count"/>
    /// of them. The first and the last tick are the ends of the axis.
    /// </summary>
    public static List<double> NiceTicks(double min, double max, int count)
    {
        if (min == max)
        {
            if (min == 0) max = 1;
            else if (min > 0) min = 0;
            else max = 0;
        }

        var step = NiceStep((max - min) / Math.Max(1, count));
        var first = Math.Floor(Clean(min / step)) * step;
        var last = Math.Ceiling(Clean(max / step)) * step;
        var total = (int)Math.Round((last - first) / step);
        var ticks = new List<double>(total + 1);
        for (var i = 0; i <= total; i++) ticks.Add(Clean(first + i * step));
        return ticks;
    }

    /// <summary>How many ticks fit along an axis of the given length.</summary>
    public static int TickCount(double length, double spacing) =>
        Math.Max(2, Math.Min(6, (int)Math.Floor(length / spacing)));

    /// <summary>Estimated width of a text of the axis, in pixels.</summary>
    public static double TextWidth(string text) => text.Length * CharWidth;

    /// <summary>Shortens a text to the width it has, with an ellipsis.</summary>
    public static string FitText(string text, double width)
    {
        var chars = (int)Math.Floor(width / CharWidth);
        if (text.Length <= chars) return text;
        if (chars <= 1) return "…";
        return string.Concat(text.AsSpan(0, chars - 1), "…");
    }

    /// <summary>Every how many categories a label shows, so labels never overlap.</summary>
    public static int LabelStep(IReadOnlyList<string> labels, double band)
    {
        if (band <= 0) return Math.Max(1, labels.Count);
        var widest = labels.Count == 0 ? 0 : labels.Max(TextWidth);
        return Math.Max(1, (int)Math.Ceiling((widest + 8) / band));
    }

    /// <summary>
    /// The color slot of each series: its position among the series while nothing is emphasized,
    /// or its position among the emphasized ones. Hiding a series never moves the others because
    /// the slot comes from the full list. <see langword="null"/> means muted.
    /// </summary>
    public static List<int?> ColorSlots(IReadOnlyList<ChartSeries> series, IReadOnlyCollection<string>? emphasized)
    {
        var keys = emphasized is null ? new HashSet<string>() : new HashSet<string>(emphasized);
        var anyEmphasized = series.Any(item => keys.Contains(item.Key));
        var rank = 0;
        var slots = new List<int?>(series.Count);
        for (var index = 0; index < series.Count; index++)
        {
            if (!anyEmphasized)
            {
                slots.Add(index < SeriesColors ? index : null);
                continue;
            }

            if (!keys.Contains(series[index].Key))
            {
                slots.Add(null);
                continue;
            }

            slots.Add(rank < SeriesColors ? rank : null);
            rank++;
        }

        return slots;
    }

    /// <summary>The CSS color of a slot.</summary>
    public static string SlotColor(int? slot) =>
        slot is int value ? $"var(--trazos-chart-{(value + 1).ToString(CultureInfo.InvariantCulture)})" : "var(--trazos-chart-muted)";

    /// <summary>Fills a format such as "{0} mil" with values, leaving unknown slots as they are.</summary>
    public static string Fill(string format, params string[] values) =>
        SlotPattern().Replace(format, match =>
        {
            var index = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            return index < values.Length ? values[index] : match.Value;
        });

    [GeneratedRegex(@"\{(\d+)\}")]
    private static partial Regex SlotPattern();

    /// <summary>A short number for an axis: 12 M, 500 mil, 2,5 K, with the texts of the localization.</summary>
    public static string Compact(decimal value, CultureInfo culture, TrazosLocalization localization)
    {
        var abs = Math.Abs(value);
        (decimal Size, string Format)[] units =
        [
            (1_000_000_000m, localization.ChartBillionsFormat),
            (1_000_000m, localization.ChartMillionsFormat),
            (1_000m, localization.ChartThousandsFormat),
        ];

        foreach (var (size, format) in units)
        {
            if (abs < size) continue;
            var scaled = value / size;
            var digits = Math.Abs(scaled) < 10 ? 2 : Math.Abs(scaled) < 100 ? 1 : 0;
            return Fill(format, TrazosFormat.Number(scaled, culture, maximumDecimals: digits));
        }

        return TrazosFormat.Number(value, culture, maximumDecimals: 2);
    }

    /// <summary>A percent of the 100 % stacked bars, such as 40 %.</summary>
    public static string Percent(decimal value, CultureInfo culture, int digits = 0)
    {
        var format = (NumberFormatInfo)culture.NumberFormat.Clone();
        format.PercentDecimalDigits = digits;
        var text = Math.Round(value / 100m, digits + 2).ToString("P", format);
        // "P" always writes the digits; trailing zeros of the decimals go, as in Intl.
        if (digits > 0)
        {
            var separator = format.PercentDecimalSeparator;
            text = TrailingZeros(separator).Replace(text, "$2");
        }

        return text;
    }

    private static Regex TrailingZeros(string separator) =>
        new($"{Regex.Escape(separator)}(0+)(\\D|$)");

    /// <summary>Maps a value of the domain to a pixel between <paramref name="from"/> (the low end) and <paramref name="to"/>.</summary>
    public static double Scale(double value, IReadOnlyList<double> ticks, double from, double to)
    {
        var low = ticks.Count > 0 ? ticks[0] : 0;
        var high = ticks.Count > 0 ? ticks[^1] : 1;
        if (high == low) return from;
        return from + (value - low) / (high - low) * (to - from);
    }
}
