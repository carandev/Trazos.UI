using System;
using Microsoft.AspNetCore.Components;

namespace Trazos.UI.Components;

/// <summary>
/// One event of a <see cref="Timeline"/>. It renders nothing by itself: the timeline reads its
/// parameters, sorts the events by date and draws them.
/// </summary>
public partial class TimelineItem : ComponentBase, IDisposable
{
    [CascadingParameter]
    internal Timeline? ParentTimeline { get; set; }

    /// <summary>The date of the event, or the start of its range.</summary>
    [Parameter, EditorRequired]
    public DateOnly Start { get; set; }

    /// <summary>The end of the range.</summary>
    [Parameter]
    public DateOnly? End { get; set; }

    /// <summary>The event has not ended: "Since 09/02/2022 to date". Wins over <see cref="End"/>.</summary>
    [Parameter]
    public bool Ongoing { get; set; }

    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    /// <summary>Color of the marker. Defaults to <see cref="TimelineTone.Neutral"/>.</summary>
    [Parameter]
    public TimelineTone Tone { get; set; } = TimelineTone.Neutral;

    /// <summary>Replaces the dot of the marker.</summary>
    [Parameter]
    public RenderFragment? Icon { get; set; }

    /// <summary>The detail of the event.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    // The state the parent renders from this item. RenderFragment parameters are compared by
    // presence only: Blazor hands over a new delegate on every render, so comparing them by
    // reference would notify the parent on each of its own renders and loop forever.
    private (DateOnly Start, DateOnly? End, bool Ongoing, string Title, TimelineTone Tone, bool HasIcon, bool HasDetail)? _state;

    protected override void OnInitialized()
    {
        ParentTimeline?.AddItem(this);
    }

    protected override void OnParametersSet()
    {
        var current = (Start, End, Ongoing, Title, Tone, Icon is not null, ChildContent is not null);
        var previous = _state;
        _state = current;

        // The first pass is covered by AddItem, which already re-renders the parent.
        if (previous is not null && previous != current)
        {
            ParentTimeline?.NotifyItemChanged();
        }
    }

    public void Dispose()
    {
        ParentTimeline?.RemoveItem(this);
    }
}
