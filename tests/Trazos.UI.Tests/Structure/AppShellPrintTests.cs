using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Microsoft.AspNetCore.Components;
using Trazos.UI.Components;
using Trazos.UI.Extensions;
using Trazos.UI.Layout;

namespace Trazos.UI.Tests.Structure;

public class AppShellPrintTests : BunitContext
{
    public AppShellPrintTests()
    {
        Services.AddTrazosUI();
    }
    private static DirectoryInfo RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Trazos.UI.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return dir!;
    }

    private static string ScopedCssBundle()
    {
        var bundle = Directory
            .GetFiles(Path.Combine(RepoRoot().FullName, "src", "Trazos.UI", "obj"), "Trazos.UI.styles.css", SearchOption.AllDirectories)
            .Where(f => f.Replace('\\', '/').Contains("/scopedcss/bundle/"))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();
        Assert.NotNull(bundle);
        return File.ReadAllText(bundle!);
    }

    /// <summary>Extracts the concatenated body of all @media print { ... } blocks.</summary>
    private static string PrintMediaBlocks(string css)
    {
        var withoutComments = Regex.Replace(css, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        var result = new System.Text.StringBuilder();
        foreach (Match match in Regex.Matches(withoutComments, @"@media\s+print\s*\{"))
        {
            var start = match.Index + match.Length;
            var depth = 1;
            var i = start;
            while (i < withoutComments.Length && depth > 0)
            {
                if (withoutComments[i] == '{') depth++;
                else if (withoutComments[i] == '}') depth--;
                i++;
            }

            if (depth == 0)
            {
                result.AppendLine(withoutComments[start..(i - 1)]);
            }
        }

        return result.ToString();
    }

    private static IEnumerable<(string Selector, string Body)> RulesIn(string css)
    {
        foreach (Match rule in Regex.Matches(css, @"([^{}@]+)\{([^{}]*)\}"))
        {
            var body = rule.Groups[2].Value;
            foreach (var selector in rule.Groups[1].Value.Split(','))
            {
                yield return (selector.Trim(), body);
            }
        }
    }

    private static void AssertPrintRuleMatches(string printCss, IElement element, string propertyPattern, string valuePattern)
    {
        var matchingSelectors = RulesIn(printCss)
            .Where(r => Regex.IsMatch(r.Body, $@"(^|[;\s]){propertyPattern}\s*:\s*{valuePattern}", RegexOptions.IgnoreCase))
            .Select(r => r.Selector)
            .Where(element.Matches)
            .ToList();

        Assert.True(
            matchingSelectors.Count > 0,
            $"Expected an @media print rule matching '{element.TagName}.{string.Join('.', element.ClassList)}' with {propertyPattern}: {valuePattern}");
    }

    private IRenderedComponent<AppShell> RenderShell() =>
        Render<AppShell>(p => p
            .Add(x => x.Brand, (RenderFragment)(b => b.AddContent(0, "Trazos")))
            .Add(x => x.Sidebar, (RenderFragment)(b => b.AddContent(0, "Nav")))
            .Add(x => x.TopBar, (RenderFragment)(b => b.AddContent(0, "Tools")))
            .Add(x => x.Body, (RenderFragment)(b => b.AddContent(0, "Payslip"))));

    [Fact]
    public void Print_media_hides_appshell_chrome_and_matches_rendered_elements()
    {
        var cut = RenderShell();
        var printCss = PrintMediaBlocks(ScopedCssBundle());
        Assert.False(string.IsNullOrWhiteSpace(printCss), "Expected @media print rules in Trazos.UI.styles.css.");

        AssertPrintRuleMatches(printCss, cut.Find(".trazos-shell-sidebar"), "display", @"none\s*!important");
        AssertPrintRuleMatches(printCss, cut.Find(".trazos-shell-topbar"), "display", @"none\s*!important");
        AssertPrintRuleMatches(printCss, cut.Find(".trazos-hamburger-btn"), "display", @"none\s*!important");
    }

    [Fact]
    public void Print_media_expands_main_content_without_clipping_or_offsets()
    {
        var cut = RenderShell();
        var printCss = PrintMediaBlocks(ScopedCssBundle());

        var shell = cut.Find(".trazos-app-shell");
        AssertPrintRuleMatches(printCss, shell, "display", "block");
        AssertPrintRuleMatches(printCss, shell, "height", "auto");
        AssertPrintRuleMatches(printCss, shell, "overflow", "visible");

        var wrapper = cut.Find(".trazos-shell-main-wrapper");
        AssertPrintRuleMatches(printCss, wrapper, "display", "block");
        AssertPrintRuleMatches(printCss, wrapper, "width", @"100%");
        AssertPrintRuleMatches(printCss, wrapper, "overflow", "visible");
        AssertPrintRuleMatches(printCss, wrapper, "height", "auto");

        var content = cut.Find(".trazos-shell-content");
        AssertPrintRuleMatches(printCss, content, "padding", "0");
        AssertPrintRuleMatches(printCss, content, "margin", "0");
        AssertPrintRuleMatches(printCss, content, "overflow", "visible");
        AssertPrintRuleMatches(printCss, content, "height", "auto");

        var container = cut.Find(".trazos-shell-container");
        AssertPrintRuleMatches(printCss, container, "max-width", "none");
        AssertPrintRuleMatches(printCss, container, "width", @"100%");
        AssertPrintRuleMatches(printCss, container, "margin", "0");
    }

    [Fact]
    public void Scoped_print_media_hides_drawer_backdrop_touch_area_and_skip_link()
    {
        var printCss = PrintMediaBlocks(ScopedCssBundle());

        var drawer = Render<Drawer>(p => p.Add(x => x.IsOpen, true).AddChildContent("Nav"));
        AssertPrintRuleMatches(printCss, drawer.Find(".trazos-drawer"), "display", @"none\s*!important");
        AssertPrintRuleMatches(printCss, drawer.Find(".trazos-drawer-overlay"), "display", @"none\s*!important");
        AssertPrintRuleMatches(printCss, drawer.Find(".trazos-touch-area"), "display", @"none\s*!important");

        var skip = Render<SkipLink>();
        AssertPrintRuleMatches(printCss, skip.Find(".trazos-skip-link"), "display", @"none\s*!important");
    }
}
