using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Trazos.UI.Extensions;
using Trazos.UI.Layout;

namespace Trazos.UI.Tests.Structure;

public class AppShellTests : BunitContext
{
    public AppShellTests()
    {
        Services.AddTrazosUI();
    }

    [Fact]
    public void Closes_the_drawer_when_the_route_changes()
    {
        var cut = Render<AppShell>(p => p.Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p>Page</p>"))));
        cut.Instance.OpenDrawer();
        cut.Render();
        Assert.Contains("open", cut.Find(".trazos-drawer").ClassList);

        Services.GetRequiredService<NavigationManager>().NavigateTo("/other");

        // The shell re-renders through InvokeAsync, so wait for that render instead of racing it.
        cut.WaitForAssertion(() => Assert.DoesNotContain("open", cut.Find(".trazos-drawer").ClassList));
    }

    [Fact]
    public void CloseDrawer_called_from_outside_closes_the_drawer_on_screen()
    {
        // A layout that closes the drawer itself after a navigation, before the shell's own handler runs.
        var cut = Render<AppShell>(p => p.Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p>Page</p>"))));
        cut.InvokeAsync(cut.Instance.OpenDrawer);
        cut.WaitForAssertion(() => Assert.Contains("open", cut.Find(".trazos-drawer").ClassList));

        cut.InvokeAsync(cut.Instance.CloseDrawer);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/other");

        cut.WaitForAssertion(() => Assert.DoesNotContain("open", cut.Find(".trazos-drawer").ClassList));
    }

    [Fact]
    public void The_open_mobile_drawer_is_named_navigation_menu()
    {
        var cut = Render<AppShell>(p => p
            .Add(x => x.Brand, (RenderFragment)(b => b.AddMarkupContent(0, "<span>App</span>")))
            .Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p>Page</p>"))));
        cut.InvokeAsync(cut.Instance.OpenDrawer);

        cut.WaitForAssertion(() =>
            Assert.Equal("Menú de navegación", cut.Find(".trazos-drawer").GetAttribute("aria-label")));
    }

    [Fact]
    public void Keeps_the_drawer_open_when_CloseDrawerOnNavigation_is_false()
    {
        var cut = Render<AppShell>(p => p
            .Add(x => x.CloseDrawerOnNavigation, false)
            .Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p>Page</p>"))));
        cut.Instance.OpenDrawer();
        cut.Render();

        Services.GetRequiredService<NavigationManager>().NavigateTo("/other");

        Assert.Contains("open", cut.Find(".trazos-drawer").ClassList);
    }

    [Fact]
    public void Renders_the_context_and_the_user_menu_in_the_top_bar()
    {
        var cut = Render<AppShell>(p => p
            .Add(x => x.Brand, (RenderFragment)(b => b.AddMarkupContent(0, "<span>Brand</span>")))
            .Add(x => x.Context, (RenderFragment)(b => b.AddMarkupContent(0, "<span>Company</span>")))
            .Add(x => x.UserMenu, (RenderFragment)(b => b.AddMarkupContent(0, "<button>Sign out</button>")))
            .Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p>Page</p>"))));

        var topbar = cut.Find("header.trazos-shell-topbar");
        Assert.NotNull(topbar.QuerySelector(".trazos-shell-topbar-left .trazos-shell-brand"));
        Assert.Equal("Company", topbar.QuerySelector(".trazos-shell-topbar-context")!.TextContent);
        Assert.Equal("Sign out", topbar.QuerySelector(".trazos-shell-topbar-user")!.TextContent);

        // Fixed positions: the brand on the left, the context in the middle, the user menu on the right.
        var sections = topbar.Children.Select(child => child.ClassName ?? "").ToList();
        Assert.Equal(["trazos-shell-topbar-left", "trazos-shell-topbar-context", "trazos-shell-topbar-right"], sections);
    }

    [Fact]
    public void Keeps_the_user_menu_on_the_right_of_the_top_bar_content()
    {
        var cut = Render<AppShell>(p => p
            .Add(x => x.TopBar, (RenderFragment)(b => b.AddMarkupContent(0, "<span>Tools</span>")))
            .Add(x => x.UserMenu, (RenderFragment)(b => b.AddMarkupContent(0, "<button>Sign out</button>")))
            .Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p>Page</p>"))));

        var right = cut.Find(".trazos-shell-topbar-right");
        Assert.Contains("Tools", right.TextContent);
        Assert.Equal("Sign out", right.QuerySelector(".trazos-shell-topbar-user")?.TextContent);
        Assert.Equal("trazos-shell-topbar-user", right.LastElementChild?.ClassName);
    }

    [Fact]
    public void Keeps_the_sidebar_without_a_brand_unless_asked()
    {
        var cut = Render<AppShell>(p => p
            .Add(x => x.Brand, (RenderFragment)(b => b.AddMarkupContent(0, "<span>Brand</span>")))
            .Add(x => x.Sidebar, (RenderFragment)(b => b.AddMarkupContent(0, "<nav>Menu</nav>")))
            .Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p>Page</p>"))));

        Assert.Empty(cut.FindAll("aside.trazos-shell-sidebar .trazos-shell-sidebar-brand"));
    }

    [Fact]
    public void Shows_the_brand_at_the_top_of_the_sidebar_when_asked()
    {
        var cut = Render<AppShell>(p => p
            .Add(x => x.ShowBrandInSidebar, true)
            .Add(x => x.Brand, (RenderFragment)(b => b.AddMarkupContent(0, "<span>Brand</span>")))
            .Add(x => x.Sidebar, (RenderFragment)(b => b.AddMarkupContent(0, "<nav>Menu</nav>")))
            .Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p>Page</p>"))));

        var sidebar = cut.Find("aside.trazos-shell-sidebar");
        Assert.Equal("Brand", sidebar.QuerySelector(".trazos-shell-sidebar-brand")?.TextContent);
        Assert.Equal("Menu", sidebar.QuerySelector("nav")?.TextContent);
    }

    [Fact]
    public void Puts_the_brand_and_the_user_menu_in_the_mobile_drawer()
    {
        var cut = Render<AppShell>(p => p
            .Add(x => x.Brand, (RenderFragment)(b => b.AddMarkupContent(0, "<span>Brand</span>")))
            .Add(x => x.UserMenu, (RenderFragment)(b => b.AddMarkupContent(0, "<button>Sign out</button>")))
            .Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p>Page</p>"))));

        var drawer = cut.Find(".trazos-drawer");
        Assert.Equal("Brand", drawer.QuerySelector(".trazos-drawer-header .trazos-shell-brand")?.TextContent);
        Assert.Equal("Sign out", drawer.QuerySelector(".trazos-shell-drawer-user")?.TextContent);
    }

    [Fact]
    public void Keeps_the_current_layout_when_the_new_slots_are_not_set()
    {
        var cut = Render<AppShell>(p => p
            .Add(x => x.Brand, (RenderFragment)(b => b.AddMarkupContent(0, "<span>Brand</span>")))
            .Add(x => x.TopBar, (RenderFragment)(b => b.AddMarkupContent(0, "<span>Tools</span>")))
            .Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p>Page</p>"))));

        var topbar = cut.Find("header.trazos-shell-topbar");
        Assert.Empty(cut.FindAll(".trazos-shell-topbar-context"));
        Assert.Empty(cut.FindAll(".trazos-shell-topbar-user"));
        Assert.Empty(cut.FindAll(".trazos-shell-drawer-user"));
        Assert.Equal(["trazos-shell-topbar-left", "trazos-shell-topbar-right"], topbar.Children.Select(child => child.ClassName ?? "").ToList());
        Assert.Equal("Tools", topbar.QuerySelector(".trazos-shell-topbar-right")?.TextContent);
    }
}
