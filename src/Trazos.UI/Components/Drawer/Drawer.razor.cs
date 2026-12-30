using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Trazos.UI.Internal;

namespace Trazos.UI.Components;

/// <summary>
/// A side panel over the page, for navigation on small screens. While open it is a modal dialog
/// for assistive technology (role="dialog" and aria-modal), it closes with Escape and keeps the
/// focus inside; while closed nothing in it can be seen, reached with Tab or read.
/// </summary>
public partial class Drawer : IAsyncDisposable
{
    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private bool _trazosLocalized;

    /// <summary>
    /// Loads the default texts from the registered <see cref="TrazosLocalization"/> before the first
    /// parameters are applied, so an explicit parameter always wins.
    /// </summary>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_trazosLocalized)
        {
            _trazosLocalized = true;
            var localization = TrazosLocalization.Resolve(TrazosServices);
            CloseButtonAriaLabel = localization.DrawerCloseLabel;
        }

        return base.SetParametersAsync(parameters);
    }
    private static int _instanceCounter;
    private readonly string _instanceId = $"trazos-drawer-{Interlocked.Increment(ref _instanceCounter)}";

    /// <summary>Whether the body lock and the focus trap are on, as last applied to the page.</summary>
    private bool _active;
    private IJSObjectReference? _module;
    private double _touchStartX;
    private bool _isDragging;
    private const string BodyClass = "trazos-drawer-open";

    [Parameter]
    public bool IsOpen { get; set; }

    [Parameter]
    public EventCallback<bool> IsOpenChanged { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    [Parameter]
    public string? Title { get; set; }

    [Parameter]
    public RenderFragment? Header { get; set; }

    /// <summary>
    /// Accessible name of the open dialog. Without it the dialog is named by <see cref="Title"/>:
    /// the visible title, or, when <see cref="Header"/> replaces it, the same text as aria-label.
    /// </summary>
    [Parameter]
    public string? AriaLabel { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public bool ShowCloseButton { get; set; } = true;

    [Parameter]
    public string CloseButtonAriaLabel { get; set; } = "Cerrar menú";

    /// <summary>Id of the panel, unique for every drawer of the page.</summary>
    private string DrawerId => _instanceId;

    /// <summary>Id of the title element, the one aria-labelledby points at.</summary>
    private string TitleId => $"{_instanceId}-title";

    /// <summary>Whether the built-in title is on screen.</summary>
    private bool ShowsTitle => Header is null && !string.IsNullOrEmpty(Title);

    /// <summary>The title id when the built-in title names the dialog.</summary>
    private string? TitleLabelledBy => string.IsNullOrEmpty(AriaLabel) && ShowsTitle ? TitleId : null;

    /// <summary>
    /// The name given as aria-label: <see cref="AriaLabel"/>, else <see cref="Title"/> when a
    /// custom <see cref="Header"/> hides it.
    /// </summary>
    private string? DialogAriaLabel =>
        !string.IsNullOrEmpty(AriaLabel) ? AriaLabel
        : Header is not null && !string.IsNullOrEmpty(Title) ? Title
        : null;

    public async Task CloseAsync()
    {
        IsOpen = false;
        await IsOpenChanged.InvokeAsync(false);
        await OnClose.InvokeAsync();
    }

    private async Task OnKeyDown(KeyboardEventArgs args)
    {
        if (IsOpen && args.Key == "Escape")
        {
            await CloseAsync();
        }
    }

    /// <summary>
    /// Keeps the page in step with the panel once it is rendered: while open, the body does not
    /// scroll and Tab stays inside the panel; on close the focus goes back to where it was.
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (IsOpen == _active)
        {
            return;
        }

        _active = IsOpen;
        await InvokeModuleAsync("setBodyClass", BodyClass, IsOpen);
        await InvokeModuleAsync(IsOpen ? "trapFocus" : "releaseFocus", DrawerId);
    }

    /// <summary>Calls the library's JS module. Best effort: without JavaScript (prerendering) nothing happens.</summary>
    private async Task InvokeModuleAsync(string identifier, params object?[] args)
    {
        try
        {
            if (_module is null)
            {
                // Resolved lazily: a static HtmlRenderer (emails, reports) has no JS runtime.
                if (TrazosServices.GetService<IJSRuntime>() is not { } js)
                {
                    return;
                }

                _module = await TrazosModule.ImportAsync(js);
            }

            await _module.InvokeVoidAsync(identifier, args);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
        {
            // Best effort: ignore prerendering, a gone circuit, an unconfigured test JS runtime, or a script error.
        }
    }

    private void OnTouchStart(TouchEventArgs e)
    {
        if (e.Touches.Length > 0)
        {
            _touchStartX = e.Touches[0].ClientX;
            _isDragging = true;
        }
    }

    private void OnTouchMove(TouchEventArgs e)
    {
        if (!_isDragging || IsOpen || e.Touches.Length == 0) return;

        var currentX = e.Touches[0].ClientX;
        var diff = currentX - _touchStartX;

        if (diff > 100)
        {
            IsOpen = true;
            _ = IsOpenChanged.InvokeAsync(true);
            _isDragging = false;
        }
    }

    private void OnTouchEnd(TouchEventArgs e)
    {
        _isDragging = false;
    }

    public async ValueTask DisposeAsync()
    {
        if (_active)
        {
            // Disposed while open (for example, the page navigated away): unlock the body and give
            // the focus back.
            _active = false;
            await InvokeModuleAsync("setBodyClass", BodyClass, false);
            await InvokeModuleAsync("releaseFocus", DrawerId);
        }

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
