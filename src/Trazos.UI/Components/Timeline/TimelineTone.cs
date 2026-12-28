namespace Trazos.UI.Components;

/// <summary>Color of the marker of a <see cref="TimelineItem"/>.</summary>
public enum TimelineTone
{
    Neutral,
    Olive,
    Gold,
    Wine,
    Sky,
    Lavender,
}

/// <summary>The order of the events of a <see cref="Timeline"/>.</summary>
public enum TimelineOrder
{
    /// <summary>The most recent event first.</summary>
    NewestFirst,

    /// <summary>The oldest event first.</summary>
    OldestFirst,
}
