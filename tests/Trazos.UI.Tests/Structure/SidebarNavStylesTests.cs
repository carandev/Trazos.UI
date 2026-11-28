using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Trazos.UI.Components;

namespace Trazos.UI.Tests.Structure;

/// <summary>
/// CSS isolation only scopes elements written in a component's own markup. SidebarNavItem renders its
/// link through NavLink, a child component, so a rule scoped to SidebarNavItem never reaches the
/// &lt;a&gt; (issue #35). These tests read the CSS bundle the build produces and check that a rule
/// actually matches the rendered link, scope attributes included.
/// </summary>
public class SidebarNavStylesTests : BunitContext
{
    private static string ScopedCssBundle()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Trazos.UI.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var bundle = Directory
            .GetFiles(Path.Combine(dir!.FullName, "src", "Trazos.UI", "obj"), "Trazos.UI.styles.css", SearchOption.AllDirectories)
            .Where(f => f.Replace('\\', '/').Contains("/scopedcss/bundle/"))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();
        Assert.NotNull(bundle);
        return File.ReadAllText(bundle!);
    }

    /// <summary>Selectors of the bundle rules whose body declares <paramref name="property"/>.</summary>
    private static IEnumerable<string> SelectorsDeclaring(string css, string property)
    {
        var withoutComments = Regex.Replace(css, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        foreach (Match rule in Regex.Matches(withoutComments, @"([^{}@]+)\{([^{}]*)\}"))
        {
            if (!Regex.IsMatch(rule.Groups[2].Value, $@"(^|[;\s]){property}\s*:"))
            {
                continue;
            }

            foreach (var selector in rule.Groups[1].Value.Split(','))
            {
                yield return selector.Trim();
            }
        }
    }

    private IRenderedComponent<SidebarNav> RenderNav(bool active = false) =>
        Render<SidebarNav>(p => p.Add(x => x.ChildContent, (RenderFragment)(b =>
        {
            b.OpenComponent<SidebarNavSection>(0);
            b.AddAttribute(1, "Title", "Nómina");
            b.AddAttribute(2, "ChildContent", (RenderFragment)(items =>
            {
                items.OpenComponent<SidebarNavItem>(0);
                items.AddAttribute(1, "Href", active ? "/" : "/employees");
                items.AddAttribute(2, "Match", Microsoft.AspNetCore.Components.Routing.NavLinkMatch.All);
                items.AddAttribute(3, "ChildContent", (RenderFragment)(t => t.AddContent(0, "Empleados")));
                items.CloseComponent();
            }));
            b.CloseComponent();
        })));

    [Fact]
    public void A_padding_rule_of_the_bundle_reaches_the_rendered_link()
    {
        var link = RenderNav().Find("a.trazos-sidebar-nav-item");
        var selectors = SelectorsDeclaring(ScopedCssBundle(), "padding")
            .Where(s => s.Contains(".trazos-sidebar-nav-item") && !s.Contains(':'))
            .ToList();

        Assert.NotEmpty(selectors);
        Assert.Contains(selectors, link.Matches);
    }

    [Fact]
    public void The_active_background_reaches_the_current_link()
    {
        var link = RenderNav(active: true).Find("a.trazos-sidebar-nav-item");
        Assert.Contains("is-active", link.ClassList);

        var selectors = SelectorsDeclaring(ScopedCssBundle(), "background(-color)?")
            .Where(s => s.Contains(".trazos-sidebar-nav-item.is-active"))
            .ToList();

        Assert.NotEmpty(selectors);
        Assert.Contains(selectors, link.Matches);
    }
}
