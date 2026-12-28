using System.Text.RegularExpressions;

namespace Trazos.UI.Tests.Structure;

/// <summary>
/// Contained tabs used to clip their content with overflow: hidden, so an open select, menu or
/// chart tooltip near the end of the panel was cut. The nav rounds its own corners instead.
/// </summary>
public partial class ContainedTabsStyleTests
{
    private static string ReadTabsCss()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Trazos.UI.slnx")))
        {
            dir = dir.Parent;
        }

        var root = dir?.FullName ?? throw new DirectoryNotFoundException("Could not locate Trazos.UI.slnx");
        return File.ReadAllText(Path.Combine(root, "src", "Trazos.UI", "Components", "Tabs", "Tabs.razor.css"));
    }

    [GeneratedRegex(@"\.trazos-tabs-contained \{([^}]*)\}")]
    private static partial Regex ContainedRule();

    [GeneratedRegex(@"\.trazos-tabs-contained \.trazos-tabs-nav \{[^}]*border-radius:")]
    private static partial Regex RoundedNav();

    [Fact]
    public void Contained_tabs_do_not_clip_what_opens_near_the_end_of_the_panel()
    {
        var css = ReadTabsCss();

        var rule = ContainedRule().Match(css);
        Assert.True(rule.Success);
        Assert.DoesNotMatch(@"overflow\s*:", rule.Groups[1].Value);
        Assert.Matches(RoundedNav(), css);
    }
}
