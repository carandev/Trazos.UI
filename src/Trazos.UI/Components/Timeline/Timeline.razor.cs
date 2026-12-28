using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Trazos.UI.Internal;

namespace Trazos.UI.Components;

/// <summary>
/// The history of a person or a record as dated events: contracts, changes of position and salary,
/// leaves. Each event has a date or a range, a title, a tone and a detail. It is an ordered list,
/// sorted by date and optionally grouped by year. Not for the steps of a process: use
/// <c>Stepper</c> or <see cref="WorkflowStatus"/>.
/// </summary>
public partial class Timeline : ComponentBase
{
    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private bool _trazosLocalized;
    private TrazosLocalization _localization = TrazosLocalization.Default();
    private readonly List<TimelineItem> _items = [];

    /// <summary><see cref="TimelineItem"/> components, in any order.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Newest events first (the default) or oldest first.</summary>
    [Parameter]
    public TimelineOrder Order { get; set; } = TimelineOrder.NewestFirst;

    /// <summary>Groups the events under a heading per year of their start.</summary>
    [Parameter]
    public bool GroupByYear { get; set; }

    /// <summary>Level of the year headings, from 2 to 6. Defaults to 3.</summary>
    [Parameter]
    public int HeadingLevel { get; set; } = 3;

    /// <summary>Accessible name of the list, such as "Work history".</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>A .NET date format such as <c>"MMM yyyy"</c>. Defaults to the short date of the culture with two digits for the day and the month.</summary>
    [Parameter]
    public string? DateFormat { get; set; }

    /// <summary>Culture of the dates. Defaults to the culture of the localization and then to the current culture.</summary>
    [Parameter]
    public CultureInfo? Culture { get; set; }

    /// <summary>Dates of an event with a start and an end. {0} = start, {1} = end.</summary>
    [Parameter]
    public string? RangeFormat { get; set; }

    /// <summary>Dates of an event that has not ended. {0} = start.</summary>
    [Parameter]
    public string? OngoingFormat { get; set; }

    [Parameter]
    public string? Class { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    /// <summary>
    /// Loads the default texts and the culture from the registered <see cref="TrazosLocalization"/>
    /// before the first parameters are applied, so an explicit parameter always wins.
    /// </summary>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_trazosLocalized)
        {
            _trazosLocalized = true;
            _localization = TrazosLocalization.Resolve(TrazosServices);
        }

        return base.SetParametersAsync(parameters);
    }

    internal void AddItem(TimelineItem item)
    {
        if (_items.Contains(item)) return;
        _items.Add(item);
        StateHasChanged();
    }

    internal void RemoveItem(TimelineItem item)
    {
        if (_items.Remove(item)) StateHasChanged();
    }

    internal void NotifyItemChanged() => StateHasChanged();

    private CultureInfo DateCulture => Culture ?? _localization.Culture ?? CultureInfo.CurrentCulture;

    // Built in code to choose the tag, so its scoped CSS rule has to use ::deep.
    private RenderFragment YearHeading(int year) => builder =>
    {
        builder.OpenElement(0, $"h{Math.Clamp(HeadingLevel, 2, 6).ToString(CultureInfo.InvariantCulture)}");
        builder.AddAttribute(1, "class", "trazos-timeline-year");
        builder.AddContent(2, year.ToString(CultureInfo.InvariantCulture));
        builder.CloseElement();
    };

    /// <summary>The events sorted by their start; events of the same day keep the order they were written in.</summary>
    private List<TimelineItem> Sorted()
    {
        var indexed = _items.Select((item, position) => (item, position));
        var sorted = Order == TimelineOrder.OldestFirst
            ? indexed.OrderBy(pair => pair.item.Start).ThenBy(pair => pair.position)
            : indexed.OrderByDescending(pair => pair.item.Start).ThenBy(pair => pair.position);
        return sorted.Select(pair => pair.item).ToList();
    }

    private List<(int Year, List<TimelineItem> Items)> Groups()
    {
        var groups = new List<(int Year, List<TimelineItem> Items)>();
        foreach (var item in Sorted())
        {
            if (groups.Count > 0 && groups[^1].Year == item.Start.Year)
            {
                groups[^1].Items.Add(item);
            }
            else
            {
                groups.Add((item.Start.Year, [item]));
            }
        }

        return groups;
    }

    private string FormatDate(DateOnly date)
    {
        var culture = DateCulture;
        var format = DateFormat ?? DatePatterns.TwoDigits(culture.DateTimeFormat.ShortDatePattern);
        return date.ToString(format, culture);
    }

    private static string IsoDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>The pieces of a format: literal text, or the index of a slot such as {0}.</summary>
    private static IEnumerable<(string? Text, int Slot)> Pieces(string format)
    {
        var index = 0;
        while (index < format.Length)
        {
            var open = format.IndexOf('{', index);
            var close = open < 0 ? -1 : format.IndexOf('}', open);
            if (open < 0 || close < 0)
            {
                yield return (format[index..], -1);
                yield break;
            }

            if (open > index) yield return (format[index..open], -1);
            if (int.TryParse(format.AsSpan(open + 1, close - open - 1), NumberStyles.None, CultureInfo.InvariantCulture, out var slot))
            {
                yield return (null, slot);
            }
            else
            {
                yield return (format[open..(close + 1)], -1);
            }

            index = close + 1;
        }
    }

    private static string ToneClass(TimelineTone tone) => tone switch
    {
        TimelineTone.Olive => "olive",
        TimelineTone.Gold => "gold",
        TimelineTone.Wine => "wine",
        TimelineTone.Sky => "sky",
        TimelineTone.Lavender => "lavender",
        _ => "neutral",
    };
}
