using Microsoft.AspNetCore.Components;

namespace Trazos.UI.Components;

/// <summary>
/// One action of a workflow: the button that moves the work to another state.
/// </summary>
public sealed class WorkflowAction
{
    /// <summary>Text of the button, such as <c>Approve</c>.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Key of the state the action leads to, such as <c>aprobado</c>.</summary>
    public string Target { get; set; } = string.Empty;

    /// <summary>Draws the button in the danger style, such as "Reject".</summary>
    public bool Danger { get; set; }

    /// <summary>Shows the button but does not let the user choose it.</summary>
    public bool Disabled { get; set; }

    /// <summary>
    /// Keys of the states the action is allowed from. When it is empty the action
    /// is allowed from every state.
    /// </summary>
    public IReadOnlyList<string>? AllowedFrom { get; set; }

    /// <summary>Runs when the action is chosen.</summary>
    public EventCallback OnClick { get; set; }
}
