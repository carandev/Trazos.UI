namespace Trazos.UI.Components;

/// <summary>Direction of the children of a <see cref="Stack"/>.</summary>
public enum StackDirection
{
    /// <summary>One below the other.</summary>
    Vertical,

    /// <summary>One beside the other.</summary>
    Horizontal,
}

/// <summary>Alignment of the children of a <see cref="Stack"/> across its direction.</summary>
public enum StackAlign
{
    /// <summary>Children take the full cross size.</summary>
    Stretch,

    /// <summary>At the start.</summary>
    Start,

    /// <summary>Centered.</summary>
    Center,

    /// <summary>At the end.</summary>
    End,

    /// <summary>On the baseline of their text.</summary>
    Baseline,
}

/// <summary>Distribution of the children of a <see cref="Stack"/> along its direction.</summary>
public enum StackJustify
{
    /// <summary>At the start.</summary>
    Start,

    /// <summary>Centered.</summary>
    Center,

    /// <summary>At the end.</summary>
    End,

    /// <summary>First and last at the edges, with the free space between children.</summary>
    Between,
}
