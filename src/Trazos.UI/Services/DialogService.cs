using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Trazos.UI.Components;

namespace Trazos.UI.Services;

public class DialogService : IDialogService, IPromptDialogService
{
    private readonly TrazosLocalization _localization;

    public DialogService() : this(TrazosLocalization.Default())
    {
    }

    [ActivatorUtilitiesConstructor]
    public DialogService(TrazosLocalization localization)
    {
        _localization = localization ?? TrazosLocalization.Default();
    }
    public event Func<ConfirmDialogOptions, Task<bool>>? OnConfirmRequested;

    public event Func<PromptDialogOptions, Task<PromptResult>>? OnPromptRequested;

    public async Task<PromptResult> PromptAsync(PromptDialogOptions options)
    {
        if (OnPromptRequested != null)
        {
            return await OnPromptRequested.Invoke(options);
        }

        // Without a container there is nobody to answer, so it is a cancel.
        return PromptResult.Cancelled;
    }

    public async Task<bool> ConfirmAsync(ConfirmDialogOptions options)
    {
        if (OnConfirmRequested != null)
        {
            return await OnConfirmRequested.Invoke(options);
        }

        // Fallback: si no hay contenedor registrado, devuelve false por seguridad
        return false;
    }

    public Task<bool> ConfirmAsync(
        string message,
        string title = "Confirmar acción",
        string confirmText = "Confirmar",
        string cancelText = "Cancelar",
        ButtonVariant confirmVariant = ButtonVariant.Primary)
    {
        return ConfirmAsync(new ConfirmDialogOptions(
            Message: message,
            Title: title,
            ConfirmText: confirmText,
            CancelText: cancelText,
            ConfirmVariant: confirmVariant
        ));
    }

    public Task<bool> ConfirmDeleteAsync(
        string name,
        string? message = null,
        string? title = null,
        string? confirmText = null,
        string? cancelText = null,
        string? inputLabel = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return ConfirmAsync(new ConfirmDialogOptions(
            Message: message ?? string.Format(CultureInfo.CurrentCulture, _localization.ConfirmDeleteMessageFormat, name),
            Title: title ?? string.Format(CultureInfo.CurrentCulture, _localization.ConfirmDeleteTitleFormat, name),
            ConfirmText: confirmText ?? _localization.ConfirmDeleteButtonText,
            CancelText: cancelText ?? _localization.ConfirmCancelButtonText,
            ConfirmVariant: ButtonVariant.Wine)
        {
            RequiredText = name,
            InputLabel = inputLabel,
        });
    }
}
