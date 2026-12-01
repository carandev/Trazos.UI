using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Trazos.UI.Internal;

namespace Trazos.UI.Components;

public partial class Card : IAsyncDisposable
{
    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private IJSObjectReference? _module;
    private bool _spaceGuardRegistered;
    [Parameter]
    public CardVariant Variant { get; set; } = CardVariant.Default;

    [Parameter]
    public string? Class { get; set; }

    /// <summary>Rendered above the header and body, such as a cover image. It keeps its own aspect ratio.</summary>
    [Parameter]
    public RenderFragment? Media { get; set; }

    [Parameter]
    public RenderFragment? Header { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public RenderFragment? Footer { get; set; }

    /// <summary>Makes the body fill the card height, so <c>margin-top: auto</c> pins a row to the bottom in an equal-height grid.</summary>
    [Parameter]
    public bool Fill { get; set; }

    /// <summary>
    /// Raised when the card is clicked or activated via Enter/Space.
    /// Cards with <see cref="OnClick"/> or <see cref="Selectable"/> render with <c>role="button"</c> and should not contain nested interactive elements such as buttons or links.
    /// </summary>
    [Parameter]
    public EventCallback<MouseEventArgs> OnClick { get; set; }

    /// <summary>Enables toggle selection semantics (<c>aria-pressed</c>) and keyboard operability.</summary>
    [Parameter]
    public bool Selectable { get; set; }

    /// <summary>Whether the card is currently selected (<c>aria-pressed="true"</c>).</summary>
    [Parameter]
    public bool Selected { get; set; }

    /// <summary>Disables click and keyboard activation (<c>aria-disabled="true"</c>, not focusable).</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Optional badge content (for example a count) positioned in the top-right corner.</summary>
    [Parameter]
    public RenderFragment? Badge { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private bool IsSelectable => Selectable || Selected;
    private bool HasAction => OnClick.HasDelegate || IsSelectable;
    private bool IsInteractive => HasAction && !Disabled;
    private string? AriaPressed => IsSelectable ? (Selected ? "true" : "false") : null;
    private string? AriaDisabled => Disabled ? "true" : null;

    private string VariantClass => Variant switch
    {
        CardVariant.Lavender => "lavender",
        CardVariant.Interactive => "interactive",
        CardVariant.Olive => "olive",
        CardVariant.Gold => "gold",
        CardVariant.Wine => "wine",
        CardVariant.Sky => "sky",
        _ => "default"
    };

    private Task HandleClickAsync(MouseEventArgs e)
    {
        if (Disabled || !OnClick.HasDelegate)
        {
            return Task.CompletedTask;
        }

        return OnClick.InvokeAsync(e);
    }

    private Task HandleKeyDownAsync(KeyboardEventArgs e)
    {
        if (IsInteractive && e.Key == "Enter" && !e.Repeat && OnClick.HasDelegate)
        {
            return OnClick.InvokeAsync(new MouseEventArgs());
        }

        return Task.CompletedTask;
    }

    private Task HandleKeyUpAsync(KeyboardEventArgs e)
    {
        if (IsInteractive && (e.Key is " " or "Spacebar") && OnClick.HasDelegate)
        {
            return OnClick.InvokeAsync(new MouseEventArgs());
        }

        return Task.CompletedTask;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!IsInteractive || _spaceGuardRegistered)
        {
            return;
        }

        _spaceGuardRegistered = true;
        try
        {
            if (TrazosServices.GetService<IJSRuntime>() is not { } js)
            {
                return;
            }

            _module ??= await TrazosModule.ImportAsync(js);
            if (_module is null)
            {
                return;
            }

            await _module.InvokeVoidAsync("registerCardSpaceGuard");
        }
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
        {
            // Best effort: ignore prerendering, a gone circuit, an unconfigured test JS runtime, or a script error.
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.DisposeAsync();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
        {
        }
    }
}
