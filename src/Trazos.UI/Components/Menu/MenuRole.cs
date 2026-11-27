namespace Trazos.UI.Components;

/// <summary>
/// The ARIA role the popup of a <see cref="DropdownMenu"/> takes.
/// </summary>
public enum MenuRole
{
    /// <summary>
    /// A menu of actions: <c>role="menu"</c> with <c>role="menuitem"</c> entries. Used by
    /// <see cref="RowActions"/> and by every menu of commands.
    /// </summary>
    Menu,

    /// <summary>
    /// A list of choices: <c>role="listbox"</c> with <c>role="option"</c> entries, where one of
    /// them is selected. Used by <see cref="ContextSwitcher"/>.
    /// </summary>
    Listbox
}
