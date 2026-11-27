namespace Trazos.UI.Components;

/// <summary>
/// One state of a workflow: a key the app and the actions use, and the text
/// shown for it in the path.
/// </summary>
public sealed class WorkflowState
{
    /// <summary>Key of the state, such as <c>borrador</c>.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Text shown in the path, such as <c>Borrador</c>.</summary>
    public string Label { get; set; } = string.Empty;
}
