using System;

namespace Trazos.UI.Components;

/// <summary>
/// A shortcut of the calendar of a <see cref="DateRangeInput{TValue}"/>, such as "Last 7 days".
/// <para>
/// <see cref="Range"/> receives today's date in the browser of the user, so a relative range is right
/// even when the server runs in another time zone. A range that falls outside the limits of the field
/// shows its button disabled.
/// </para>
/// </summary>
/// <param name="Label">Text of the button.</param>
/// <param name="Range">The two dates of the range for a given day.</param>
public sealed record DateRangePreset(string Label, Func<DateOnly, (DateOnly Start, DateOnly End)> Range)
{
    /// <summary>The range for a day, with its dates in order.</summary>
    internal (DateOnly Start, DateOnly End) Resolve(DateOnly today)
    {
        var (start, end) = Range(today);
        return end < start ? (end, start) : (start, end);
    }

    /// <summary>The last <paramref name="days"/> days, today included.</summary>
    public static DateRangePreset LastDays(string label, int days)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1);
        return new DateRangePreset(label, today => (today.AddDays(1 - days), today));
    }

    /// <summary>From the first to the last day of the current month.</summary>
    public static DateRangePreset ThisMonth(string label) => new(label, today => MonthOf(today));

    /// <summary>From the first to the last day of the previous month.</summary>
    public static DateRangePreset PreviousMonth(string label) => new(label, today => MonthOf(today.AddMonths(-1)));

    private static (DateOnly Start, DateOnly End) MonthOf(DateOnly day)
    {
        var first = new DateOnly(day.Year, day.Month, 1);
        return (first, first.AddMonths(1).AddDays(-1));
    }
}
