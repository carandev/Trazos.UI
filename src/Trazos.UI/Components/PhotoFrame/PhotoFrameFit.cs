namespace Trazos.UI.Components;

/// <summary>How the image of a <see cref="PhotoFrame"/> adapts to the space around it.</summary>
public enum PhotoFrameFit
{
    /// <summary>The frame takes the size of the image, which keeps its own proportions.</summary>
    Auto,

    /// <summary>The frame fills its container and the whole image shows, with empty space if needed.</summary>
    Contain,

    /// <summary>The frame fills its container and the image covers it, cropping what does not fit.</summary>
    Cover,

    /// <summary>The frame fills its container and the image stretches to it, without keeping its proportions.</summary>
    Fill,
}
