namespace Trazos.UI.Components;

/// <summary>What the row of tab buttons does when it does not fit the width of the tabs.</summary>
public enum TabsOverflow
{
    /// <summary>The buttons wrap onto more rows. The default.</summary>
    Wrap,

    /// <summary>
    /// The buttons stay on one row that scrolls sideways, and the active tab is scrolled into
    /// view. Suits phones, where six tabs would otherwise take three rows.
    /// </summary>
    Scroll,
}
