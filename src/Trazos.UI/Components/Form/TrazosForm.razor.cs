using Microsoft.Extensions.DependencyInjection;
using Trazos.UI.Internal;
using Microsoft.JSInterop;
using System.Threading.Tasks;
using System.Linq;
using System;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Trazos.UI.Components;

/// <summary>
/// Thin wrapper over <see cref="EditForm"/> that auto-wires <see cref="DataAnnotationsValidator"/>
/// and, by default, a <see cref="ValidationSummary"/>, so apps do not repeat that boilerplate on
/// every form. Trazos inputs (<c>TextInput</c>, <c>SelectInput</c>, ...) already read the cascaded
/// <see cref="EditContext"/> through <c>FormFieldBase</c>, so they keep working unchanged inside a
/// <c>TrazosForm</c> instead of a raw <see cref="EditForm"/>.
/// <para>
/// <see cref="EditForm"/> itself still requires exactly one of <see cref="Model"/> or
/// <see cref="EditContext"/> to be set, and <see cref="OnSubmit"/> is still mutually exclusive
/// with <see cref="OnValidSubmit"/>/<see cref="OnInvalidSubmit"/>; <c>TrazosForm</c> forwards the
/// parameters straight through and lets <see cref="EditForm"/> enforce those invariants itself.
/// </para>
/// </summary>
public partial class TrazosForm : IDisposable
{
    /// <summary>Forwarded to <see cref="EditForm.Model"/>.</summary>
    [Parameter]
    public object? Model { get; set; }

    /// <summary>Forwarded to <see cref="EditForm.EditContext"/>.</summary>
    [Parameter]
    public EditContext? EditContext { get; set; }

    [Parameter]
    public EventCallback<EditContext> OnValidSubmit { get; set; }

    [Parameter]
    public EventCallback<EditContext> OnInvalidSubmit { get; set; }

    [Parameter]
    public EventCallback<EditContext> OnSubmit { get; set; }

    /// <summary>Renders a <see cref="ValidationSummary"/> right after the validator, before <see cref="ChildContent"/>. Defaults to <c>true</c>.</summary>
    [Parameter]
    public bool ShowValidationSummary { get; set; } = true;

    /// <summary>The form's fields. Receives the <see cref="EditContext"/>, exactly like <see cref="EditForm.ChildContent"/>.</summary>
    [Parameter]
    public RenderFragment<EditContext>? ChildContent { get; set; }

    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Adds a headline with the number of fields that need attention ("Faltan 7 campos") above the
    /// validation summary. Off by default, so the built-in summary stays as it was.
    /// </summary>
    [Parameter]
    public bool ShowMissingFieldsCount { get; set; }

    /// <summary>Moves the focus to the first invalid field, in page order, after an invalid submit. Off by default.</summary>
    [Parameter]
    public bool FocusFirstInvalidField { get; set; }

    // Resolved only when the focus has to move, so apps that render the form without a JS runtime
    // (static HtmlRenderer, emails) keep working.
    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private readonly string _formId = $"trazos-form-{Guid.NewGuid():N}";

    private EditContext? _ownedEditContext;
    private object? _ownedModel;
    private EditContext? _subscribedEditContext;
    private bool _focusPending;
    private bool _isRendering;
    private bool _renderPending;
    private bool _disposed;

    private EditContext? EffectiveEditContext =>
        EditContext ?? _ownedEditContext;

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (EditContext is not null)
        {
            _ownedEditContext = null;
            _ownedModel = null;
        }
        else if (Model is not null && !ReferenceEquals(Model, _ownedModel))
        {
            _ownedModel = Model;
            _ownedEditContext = new EditContext(Model);
        }
        else if (Model is null)
        {
            _ownedModel = null;
            _ownedEditContext = null;
        }

        var effective = EffectiveEditContext;
        if (!ReferenceEquals(effective, _subscribedEditContext))
        {
            DetachEditContext();
            if (effective is not null)
            {
                effective.OnValidationStateChanged += HandleValidationStateChanged;
                _subscribedEditContext = effective;
            }
        }
    }

    private void BeginRender()
    {
        _isRendering = true;
        _renderPending = false;
    }

    private void HandleValidationStateChanged(object? sender, ValidationStateChangedEventArgs e)
    {
        if (_disposed || _isRendering || _renderPending)
        {
            return;
        }

        _renderPending = true;
        _ = InvokeAsync(() =>
        {
            if (_disposed)
            {
                return;
            }

            StateHasChanged();
        });
    }

    /// <inheritdoc />
    protected override void OnAfterRender(bool firstRender)
    {
        _isRendering = false;
    }

    private void DetachEditContext()
    {
        if (_subscribedEditContext is not null)
        {
            _subscribedEditContext.OnValidationStateChanged -= HandleValidationStateChanged;
            _subscribedEditContext = null;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the subscription to the edit context.</summary>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (disposing)
        {
            DetachEditContext();
        }
    }

    // EditForm rejects OnSubmit together with OnValidSubmit/OnInvalidSubmit, so the focus hook wraps
    // whichever one the app uses, and passes no delegate when the app passes none.
    private EventCallback<EditContext> InvalidSubmitCallback =>
        FocusFirstInvalidField && !OnSubmit.HasDelegate
            ? EventCallback.Factory.Create<EditContext>(this, HandleInvalidSubmitAsync)
            : OnInvalidSubmit;

    private EventCallback<EditContext> SubmitCallback =>
        FocusFirstInvalidField && OnSubmit.HasDelegate
            ? EventCallback.Factory.Create<EditContext>(this, HandleSubmitAsync)
            : OnSubmit;

    private async Task HandleInvalidSubmitAsync(EditContext context)
    {
        _focusPending = true;
        await OnInvalidSubmit.InvokeAsync(context);
    }

    private async Task HandleSubmitAsync(EditContext context)
    {
        await OnSubmit.InvokeAsync(context);
        _focusPending = context.GetValidationMessages().Any();
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_focusPending)
        {
            return;
        }

        _focusPending = false;
        try
        {
            if (TrazosServices.GetService<IJSRuntime>() is not { } js)
            {
                return;
            }

            await using var module = await TrazosModule.ImportAsync(js);
            if (module is null)
            {
                return;
            }

            await module.InvokeVoidAsync("focusFirstInvalid", _formId);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
        {
            // Focus is best effort: ignore prerendering, a gone circuit, an unconfigured test JS runtime, or a script error.
        }
    }
}
