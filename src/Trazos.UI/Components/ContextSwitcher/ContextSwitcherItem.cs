namespace Trazos.UI.Components;

/// <summary>
/// One context (a company, a branch, a project) of a <see cref="ContextSwitcher"/>.
/// </summary>
public sealed class ContextSwitcherItem
{
    /// <summary>Value reported when the context is chosen.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Text shown in the list and in the trigger.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Extra text under the label, such as the tax id of the company.</summary>
    public string? Description { get; set; }
}
