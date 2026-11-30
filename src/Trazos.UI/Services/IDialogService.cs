using System;
using System.Threading.Tasks;
using Trazos.UI.Components;

namespace Trazos.UI.Services;

public record ConfirmDialogOptions(
    string Message,
    string Title = "Confirmar acción",
    string ConfirmText = "Confirmar",
    string CancelText = "Cancelar",
    ButtonVariant ConfirmVariant = ButtonVariant.Primary,
    string Size = "small"
)
{
    /// <summary>
    /// When non-empty, the user must type this exact text (ordinal match, ignoring surrounding whitespace)
    /// before the confirm button is enabled.
    /// </summary>
    public string? RequiredText { get; init; }

    /// <summary>
    /// Custom label for the confirmation input; when <see langword="null"/> or whitespace,
    /// <see cref="TrazosLocalization.ConfirmTypeTextLabelFormat"/> is used.
    /// </summary>
    public string? InputLabel { get; init; }
}

public interface IDialogService
{
    event Func<ConfirmDialogOptions, Task<bool>>? OnConfirmRequested;

    Task<bool> ConfirmAsync(ConfirmDialogOptions options);

    Task<bool> ConfirmAsync(
        string message,
        string title = "Confirmar acción",
        string confirmText = "Confirmar",
        string cancelText = "Cancelar",
        ButtonVariant confirmVariant = ButtonVariant.Primary);

    /// <summary>
    /// Shows a destructive confirmation dialog where the user must type <paramref name="name"/>
    /// (case-sensitive ordinal match, ignoring surrounding whitespace) before confirming.
    /// </summary>
    Task<bool> ConfirmDeleteAsync(
        string name,
        string? message = null,
        string? title = null,
        string? confirmText = null,
        string? cancelText = null,
        string? inputLabel = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return ConfirmAsync(new ConfirmDialogOptions(
            Message: message ?? string.Empty,
            Title: title ?? string.Empty,
            ConfirmText: confirmText ?? string.Empty,
            CancelText: cancelText ?? string.Empty,
            ConfirmVariant: ButtonVariant.Wine)
        {
            RequiredText = name,
            InputLabel = inputLabel,
        });
    }
}
