using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Trazos.UI.Services;

namespace Trazos.UI.Components;

public partial class ConfirmDialogContainer : IDisposable
{
    private static readonly ConfirmDialogOptions ConfirmDefaults = new(string.Empty);
    private static readonly PromptDialogOptions PromptDefaults = new(string.Empty);

    private bool _isOpen;
    private ConfirmDialogOptions? _currentOptions;
    private TaskCompletionSource<bool>? _tcs;
    private readonly string _confirmFieldId = $"trazos-confirm-input-{Guid.NewGuid():N}";
    private readonly string _confirmMessageId = $"trazos-confirm-msg-{Guid.NewGuid():N}";
    private string? _confirmInputText;

    private PromptDialogOptions? _prompt;
    private TaskCompletionSource<PromptResult>? _promptTcs;
    private IPromptDialogService? _promptService;
    private readonly string _promptFieldId = $"trazos-prompt-{Guid.NewGuid():N}";
    private string? _promptText;
    private string? _promptError;

    [Inject]
    private IServiceProvider ServiceProvider { get; set; } = default!;

    protected override void OnInitialized()
    {
        DialogService.OnConfirmRequested += HandleConfirmRequestedAsync;
        // Optional, so apps that registered only IDialogService keep working.
        _promptService = ServiceProvider.GetService(typeof(IPromptDialogService)) as IPromptDialogService;
        if (_promptService != null)
        {
            _promptService.OnPromptRequested += HandlePromptRequestedAsync;
        }
    }

    private Task<PromptResult> HandlePromptRequestedAsync(PromptDialogOptions options)
    {
        _promptTcs?.TrySetResult(PromptResult.Cancelled);
        _prompt = options;
        _promptText = options.InitialText;
        _promptError = null;
        _promptTcs = new TaskCompletionSource<PromptResult>();
        _ = InvokeAsync(StateHasChanged);
        return _promptTcs.Task;
    }

    private void OnPromptTextChanged(string? text)
    {
        _promptText = text;
        if (_promptError != null)
        {
            _promptError = Validate(text);
        }
    }

    private string? Validate(string? text)
    {
        if (_prompt is null)
        {
            return null;
        }

        var trimmed = text?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return _prompt.Required ? PromptRequiredMessage : null;
        }

        return _prompt.MinLength > 0 && trimmed.Length < _prompt.MinLength
            ? string.Format(System.Globalization.CultureInfo.CurrentCulture, PromptMinLengthMessage, _prompt.MinLength)
            : null;
    }

    private void ConfirmPrompt()
    {
        _promptError = Validate(_promptText);
        if (_promptError != null)
        {
            return;
        }

        var text = _promptText?.Trim();
        _prompt = null;
        _promptTcs?.TrySetResult(new PromptResult(true, string.IsNullOrEmpty(text) ? null : text));
    }

    private void CancelPrompt()
    {
        _prompt = null;
        _promptTcs?.TrySetResult(PromptResult.Cancelled);
    }

    private string ResolveDialogText(string? value, string builtInDefault, Func<TrazosLocalization, string> selector) =>
        string.Equals(value, builtInDefault, StringComparison.Ordinal)
            ? selector(TrazosLocalization.Resolve(ServiceProvider))
            : value ?? string.Empty;

    private string PromptTitle => ResolveDialogText(_prompt?.Title, PromptDefaults.Title, l => l.PromptDialogTitle);
    private string PromptInputLabel => ResolveDialogText(_prompt?.InputLabel, PromptDefaults.InputLabel, l => l.PromptDialogInputLabel);
    private string PromptConfirmText => ResolveDialogText(_prompt?.ConfirmText, PromptDefaults.ConfirmText, l => l.PromptDialogConfirmText);
    private string PromptCancelText => ResolveDialogText(_prompt?.CancelText, PromptDefaults.CancelText, l => l.PromptDialogCancelText);
    private string PromptRequiredMessage => ResolveDialogText(_prompt?.RequiredMessage, PromptDefaults.RequiredMessage, l => l.PromptDialogRequiredMessage);
    private string PromptMinLengthMessage => ResolveDialogText(_prompt?.MinLengthMessage, PromptDefaults.MinLengthMessage, l => l.PromptDialogMinLengthMessage);

    private bool RequiresTypedConfirmation => !string.IsNullOrEmpty(_currentOptions?.RequiredText);

    private bool CanConfirm =>
        !RequiresTypedConfirmation ||
        string.Equals(_confirmInputText?.Trim(), _currentOptions!.RequiredText!.Trim(), StringComparison.Ordinal);

    private string ConfirmTitle =>
        string.IsNullOrEmpty(_currentOptions?.Title)
            ? RequiresTypedConfirmation
                ? string.Format(CultureInfo.CurrentCulture, TrazosLocalization.Resolve(ServiceProvider).ConfirmDeleteTitleFormat, _currentOptions?.RequiredText)
                : string.Empty
            : ResolveDialogText(_currentOptions.Title, ConfirmDefaults.Title, l => l.ConfirmDialogTitle);

    private string ConfirmMessage =>
        !string.IsNullOrEmpty(_currentOptions?.Message)
            ? _currentOptions.Message
            : RequiresTypedConfirmation
                ? string.Format(CultureInfo.CurrentCulture, TrazosLocalization.Resolve(ServiceProvider).ConfirmDeleteMessageFormat, _currentOptions?.RequiredText)
                : string.Empty;

    private string ConfirmButtonText =>
        string.IsNullOrEmpty(_currentOptions?.ConfirmText)
            ? RequiresTypedConfirmation
                ? TrazosLocalization.Resolve(ServiceProvider).ConfirmDeleteButtonText
                : string.Empty
            : ResolveDialogText(_currentOptions.ConfirmText, ConfirmDefaults.ConfirmText, l => l.ConfirmDialogConfirmText);

    private string CancelButtonText =>
        string.IsNullOrEmpty(_currentOptions?.CancelText)
            ? RequiresTypedConfirmation
                ? TrazosLocalization.Resolve(ServiceProvider).ConfirmCancelButtonText
                : string.Empty
            : ResolveDialogText(_currentOptions.CancelText, ConfirmDefaults.CancelText, l => l.ConfirmDialogCancelText);

    private string ConfirmInputLabel
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(_currentOptions?.InputLabel))
            {
                return _currentOptions.InputLabel;
            }

            var localization = TrazosLocalization.Resolve(ServiceProvider);
            return string.Format(CultureInfo.CurrentCulture, localization.ConfirmTypeTextLabelFormat, _currentOptions?.RequiredText);
        }
    }

    private Task<bool> HandleConfirmRequestedAsync(ConfirmDialogOptions options)
    {
        _currentOptions = options;
        _confirmInputText = null;
        _isOpen = true;
        _tcs = new TaskCompletionSource<bool>();
        StateHasChanged();
        return _tcs.Task;
    }

    private void OnConfirmInputChanged(string? text)
    {
        _confirmInputText = text;
    }

    private void OnConfirmKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter" && CanConfirm)
        {
            Confirm();
        }
    }

    private void Confirm()
    {
        if (!CanConfirm)
        {
            return;
        }

        _isOpen = false;
        _tcs?.TrySetResult(true);
        _currentOptions = null;
        _confirmInputText = null;
    }

    private void Cancel()
    {
        _isOpen = false;
        _tcs?.TrySetResult(false);
        _currentOptions = null;
        _confirmInputText = null;
    }

    public void Dispose()
    {
        DialogService.OnConfirmRequested -= HandleConfirmRequestedAsync;
        if (_promptService != null)
        {
            _promptService.OnPromptRequested -= HandlePromptRequestedAsync;
        }

        _promptTcs?.TrySetResult(PromptResult.Cancelled);
    }
}
