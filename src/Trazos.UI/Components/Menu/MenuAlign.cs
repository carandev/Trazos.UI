namespace Trazos.UI.Components;

/// <summary>
/// Where the popup of a <see cref="DropdownMenu"/> opens relative to its trigger.
/// </summary>
public enum MenuAlign
{
    /// <summary>The popup starts at the left edge of the trigger.</summary>
    Start,

    /// <summary>
    /// The popup ends at the right edge of the trigger, so a menu at the end of a row
    /// opens toward the left.
    /// </summary>
    End
}
