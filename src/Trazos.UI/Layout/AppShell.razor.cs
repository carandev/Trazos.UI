using System;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Trazos.UI.Layout;

public partial class AppShell : IDisposable
{

    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private TrazosLocalization Texts => _texts ??= TrazosLocalization.Resolve(TrazosServices);

    private TrazosLocalization? _texts;
    [Inject]
    private TrazosUIOptions Options { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    private bool _isDrawerOpen;

    /// <summary>Closes the mobile drawer whenever the route changes. Defaults to true; set false to manage it yourself.</summary>
    [Parameter]
    public bool CloseDrawerOnNavigation { get; set; } = true;

    [Parameter]
    public RenderFragment? Brand { get; set; }

    [Parameter]
    public RenderFragment? Sidebar { get; set; }

    [Parameter]
    public RenderFragment? TopBar { get; set; }

    /// <summary>Content of the context slot of the top bar, such as the active company switcher.</summary>
    [Parameter]
    public RenderFragment? Context { get; set; }

    /// <summary>
    /// Repeats the <see cref="Brand"/> at the top of the desktop sidebar. Off by default, so existing
    /// layouts do not change.
    /// </summary>
    [Parameter]
    public bool ShowBrandInSidebar { get; set; }

    /// <summary>Content of the user menu, at the right end of the top bar and at the end of the mobile drawer.</summary>
    [Parameter]
    public RenderFragment? UserMenu { get; set; }

    [Parameter]
    public RenderFragment? DrawerHeader { get; set; }

    [Parameter]
    public RenderFragment? DrawerContent { get; set; }

    [Parameter]
    public RenderFragment? Body { get; set; }

    [Parameter]
    public string ContainerClass { get; set; } = string.Empty;

    public void ToggleDrawer() => SetDrawerOpen(!_isDrawerOpen);

    /// <summary>
    /// Closes the mobile drawer. Safe to call from outside the shell, such as from a handler of
    /// NavigationManager.LocationChanged in the layout: the shell renders again by itself.
    /// </summary>
    public void CloseDrawer() => SetDrawerOpen(false);

    public void OpenDrawer() => SetDrawerOpen(true);

    /// <summary>
    /// Changes the drawer and renders the shell again. Without the render, a call from outside the
    /// shell (a layout closing the drawer after a navigation) changed the field but left the drawer
    /// open on screen, and the shell's own navigation handler then saw it closed and did nothing.
    /// </summary>
    private void SetDrawerOpen(bool open)
    {
        if (_isDrawerOpen == open)
        {
            return;
        }

        _isDrawerOpen = open;
        _ = InvokeAsync(StateHasChanged);
    }

    protected override void OnInitialized()
    {
        Navigation.LocationChanged += HandleLocationChanged;
    }

    private void HandleLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        if (!CloseDrawerOnNavigation || !_isDrawerOpen)
        {
            return;
        }

        _isDrawerOpen = false;
        InvokeAsync(StateHasChanged);
    }

    public void Dispose()
    {
        Navigation.LocationChanged -= HandleLocationChanged;
    }
}
