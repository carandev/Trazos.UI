using Microsoft.Extensions.DependencyInjection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Trazos.UI.Internal;

namespace Trazos.UI.Components;

/// <summary>
/// A dialog over the page: a title, a body and footer actions. It is a modal
/// window for assistive technology (role="dialog" and aria-modal), it closes
/// with Escape and it takes the focus when it opens.
/// </summary>
public partial class Modal : IAsyncDisposable
{
    private static int _instanceCounter;

    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;


    private bool _trazosLocalized;
    private bool _focused;
    private IJSObjectReference? _module;

    private readonly string _instanceId = $"trazos-modal-{Interlocked.Increment(ref _instanceCounter)}";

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
            CloseLabel = localization.ModalCloseLabel;
        }

        return base.SetParametersAsync(parameters);
    }

    [Parameter]
    public bool IsOpen { get; set; }

    [Parameter]
    public EventCallback<bool> IsOpenChanged { get; set; }

    [Parameter]
    public string Title { get; set; } = string.Empty;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public RenderFragment? Footer { get; set; }

    [Parameter]
    public string Size { get; set; } = "medium";

    [Parameter]
    public bool ShowCloseButton { get; set; } = true;

    /// <summary>Accessible name of the close button.</summary>
    [Parameter]
    public string CloseLabel { get; set; } = "Cerrar";

    [Parameter]
    public bool CloseOnBackdropClick { get; set; } = true;

    [Parameter]
    public EventCallback OnClose { get; set; }

    /// <summary>Id of the dialog element, unique for every modal of the page.</summary>
    private string DialogId => _instanceId;

    /// <summary>Id of the title element, the one aria-labelledby points at.</summary>
    private string TitleId => $"{_instanceId}-title";

    private bool HasTitle => !string.IsNullOrEmpty(Title);

    /// <summary>The title id, or nothing when the dialog has no title to be named with.</summary>
    private string? TitleLabelledBy => HasTitle ? TitleId : null;

    private string SizeClass => Size.ToLower() switch
    {
        "small" => "modal-small",
        "large" => "modal-large",
        _ => "modal-medium"
    };

    private async Task OnBackdropClick()
    {
        if (CloseOnBackdropClick)
        {
            await Close();
            return;
        }

        // The click moved the focus out of the dialog; take it back, so Escape still closes it.
        await FocusDialogAsync();
    }

    private async Task OnKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Escape")
        {
            await Close();
        }
    }

    public async Task Close()
    {
        IsOpen = false;
        await IsOpenChanged.InvokeAsync(false);
        await OnClose.InvokeAsync();
    }

    public async Task Open()
    {
        IsOpen = true;
        await IsOpenChanged.InvokeAsync(true);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!IsOpen)
        {
            if (_focused)
            {
                _focused = false;
                await InvokeFocusAsync("releaseFocus");
            }

            return;
        }

        if (_focused)
        {
            return;
        }

        _focused = true;
        await InvokeFocusAsync("trapFocus");
    }

    /// <summary>
    /// Moves the focus into the dialog with the library's own JS module, the same one the
    /// skip link uses. Without JavaScript (prerendering) the focus stays where it was.
    /// </summary>
    private Task FocusDialogAsync() => InvokeFocusAsync("focusById");

    /// <summary>
    /// Calls one of the focus helpers of the library's JS module with the dialog id: trapFocus when the
    /// modal opens (keeps Tab inside it), releaseFocus when it closes (gives the focus back), focusById
    /// to bring the focus back into an open dialog.
    /// </summary>
    private async Task InvokeFocusAsync(string identifier)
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

            await _module.InvokeVoidAsync(identifier, DialogId);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            // Focus is best effort: ignore prerendering (InvalidOperationException), a gone circuit,
            // a cancelled call or a script error, but let any other failure surface.
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_focused)
        {
            // Disposed while open (for example, the page navigated away): release the focus trap
            // and give the focus back.
            _focused = false;
            await InvokeFocusAsync("releaseFocus");
        }

        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The circuit is gone, and the module with it.
        }
    }
}
