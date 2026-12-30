using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Trazos.UI.Components;
using Trazos.UI.Extensions;
using Trazos.UI.Tests.Fixtures;

namespace Trazos.UI.Tests.Structure;

public class DrawerTests : BunitContext
{
    private readonly BunitJSModuleInterop _module;

    public DrawerTests()
    {
        Services.AddTrazosUI();
        _module = JSInterop.SetupModule("./_content/Trazos.UI/trazos.js");
        foreach (var identifier in new[] { "setBodyClass", "trapFocus", "releaseFocus" })
        {
            _module.SetupVoid(identifier, _ => true).SetVoidResult();
        }
    }

    private IRenderedComponent<Drawer> RenderDrawer(bool isOpen, Action<ComponentParameterCollectionBuilder<Drawer>>? more = null) =>
        Render<Drawer>(p =>
        {
            p.Add(x => x.IsOpen, isOpen)
                .Add(x => x.Title, "Menu")
                .AddChildContent("<a href=\"/a\">A</a>");
            more?.Invoke(p);
        });

    [Fact]
    public void A_closed_drawer_is_hidden_inert_and_not_a_dialog()
    {
        var panel = RenderDrawer(false).Find(".trazos-drawer");

        Assert.Equal("DIV", panel.TagName);
        Assert.Equal("true", panel.GetAttribute("aria-hidden"));
        Assert.True(panel.HasAttribute("inert"));
        Assert.False(panel.HasAttribute("role"));
        Assert.False(panel.HasAttribute("aria-modal"));
        Assert.DoesNotContain("open", panel.ClassList);
    }

    [Fact]
    public void An_open_drawer_is_a_modal_dialog_named_by_its_title()
    {
        var cut = RenderDrawer(true);
        var panel = cut.Find(".trazos-drawer");

        Assert.Equal("dialog", panel.GetAttribute("role"));
        Assert.Equal("true", panel.GetAttribute("aria-modal"));
        Assert.False(panel.HasAttribute("aria-hidden"));
        Assert.False(panel.HasAttribute("inert"));
        Assert.Equal("-1", panel.GetAttribute("tabindex"));
        var title = cut.Find("h2.trazos-drawer-title");
        Assert.Equal(title.Id, panel.GetAttribute("aria-labelledby"));
    }

    [Fact]
    public void A_custom_header_names_the_dialog_with_the_title_as_aria_label()
    {
        var cut = RenderDrawer(true, p => p.Add(x => x.Header, (RenderFragment)(b => b.AddMarkupContent(0, "<span>Brand</span>"))));
        var panel = cut.Find(".trazos-drawer");

        Assert.False(panel.HasAttribute("aria-labelledby"));
        Assert.Equal("Menu", panel.GetAttribute("aria-label"));
    }

    [Fact]
    public void AriaLabel_names_the_dialog_over_the_title()
    {
        var panel = RenderDrawer(true, p => p.Add(x => x.AriaLabel, "Filtros")).Find(".trazos-drawer");

        Assert.Equal("Filtros", panel.GetAttribute("aria-label"));
        Assert.False(panel.HasAttribute("aria-labelledby"));
    }

    [Fact]
    public void AriaLabel_names_a_dialog_with_a_custom_header_and_no_title()
    {
        var cut = Render<Drawer>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.AriaLabel, "Filtros")
            .Add(x => x.Header, (RenderFragment)(b => b.AddMarkupContent(0, "<span>Brand</span>"))));

        Assert.Equal("Filtros", cut.Find(".trazos-drawer").GetAttribute("aria-label"));
    }

    [Fact]
    public void A_closed_drawer_has_no_name()
    {
        var panel = RenderDrawer(false, p => p.Add(x => x.AriaLabel, "Filtros")).Find(".trazos-drawer");

        Assert.False(panel.HasAttribute("aria-label"));
    }

    [Fact]
    public void Opening_locks_the_body_and_traps_the_focus_and_closing_undoes_both()
    {
        var cut = RenderDrawer(true);
        var id = cut.Find(".trazos-drawer").Id;

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(id, Assert.Single(_module.Invocations, i => i.Identifier == "trapFocus").Arguments[0]);
            var locked = Assert.Single(_module.Invocations, i => i.Identifier == "setBodyClass");
            Assert.Equal(["trazos-drawer-open", true], locked.Arguments);
        });

        cut.Render(p => p.Add(x => x.IsOpen, false));

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(id, Assert.Single(_module.Invocations, i => i.Identifier == "releaseFocus").Arguments[0]);
            Assert.Contains(_module.Invocations, i => i.Identifier == "setBodyClass" && Equals(i.Arguments[1], false));
        });
    }

    [Fact]
    public void Does_not_use_eval()
    {
        RenderDrawer(true);

        Assert.DoesNotContain(JSInterop.Invocations, i => i.Identifier == "eval");
    }

    [Fact]
    public void Escape_closes_the_drawer()
    {
        var changes = new List<bool>();
        var closed = 0;
        var cut = RenderDrawer(true, p => p
            .Add(x => x.IsOpenChanged, (bool open) => changes.Add(open))
            .Add(x => x.OnClose, () => closed++));

        cut.Find(".trazos-drawer").KeyDown(new KeyboardEventArgs { Key = "Enter" });
        Assert.Empty(changes);

        cut.Find(".trazos-drawer").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.Equal([false], changes);
        Assert.Equal(1, closed);
        Assert.Equal("true", cut.Find(".trazos-drawer").GetAttribute("aria-hidden"));
    }

    [Fact]
    public async Task Disposing_an_open_drawer_unlocks_the_body_and_gives_the_focus_back()
    {
        var cut = RenderDrawer(true);
        cut.WaitForAssertion(() => Assert.Contains(_module.Invocations, i => i.Identifier == "trapFocus"));

        await cut.Instance.DisposeAsync();

        Assert.Contains(_module.Invocations, i => i.Identifier == "releaseFocus");
        Assert.Contains(_module.Invocations, i => i.Identifier == "setBodyClass" && Equals(i.Arguments[1], false));
    }

    [Fact]
    public void Renders_without_a_configured_JS_runtime()
    {
        using var ctx = new BunitContext();
        ctx.Services.AddTrazosUI();

        var cut = ctx.Render<Drawer>(p => p.Add(x => x.IsOpen, true).Add(x => x.Title, "Menu"));

        Assert.Equal("dialog", cut.Find(".trazos-drawer").GetAttribute("role"));
    }

    [Theory]
    [InlineData("src/Trazos.UI/Components/Drawer/Drawer.razor.css", ".trazos-drawer.open")]
    [InlineData("packages/react/src/components/Drawer/Drawer.css", ".trazos-drawer.trazos-drawer-is-open")]
    public void The_closed_panel_is_hidden_once_it_has_slid_out(string path, string openSelector)
    {
        var css = File.ReadAllText(RepoPaths.File(path));

        var closed = Rule(css, ".trazos-drawer");
        Assert.Contains("visibility: hidden", closed);
        Assert.Contains("visibility 0s linear 0.3s", closed);

        var open = Rule(css, openSelector);
        Assert.Contains("visibility: visible", open);
        Assert.Contains("visibility 0s;", open);
    }

    /// <summary>The declarations of every rule whose selector, on its own line, is exactly the given one.</summary>
    private static string Rule(string css, string selector)
    {
        var declarations = new List<string>();
        var marker = "\n" + selector + " {";
        for (var start = css.IndexOf(marker, StringComparison.Ordinal); start >= 0; start = css.IndexOf(marker, start + 1, StringComparison.Ordinal))
        {
            var open = css.IndexOf('{', start);
            declarations.Add(css[(open + 1)..css.IndexOf('}', open)]);
        }

        Assert.NotEmpty(declarations);
        return string.Join("\n", declarations);
    }
}
