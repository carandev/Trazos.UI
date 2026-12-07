using System.Text.RegularExpressions;

namespace Trazos.UI.Tests.Structure;

public partial class SafariCompatTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Trazos.UI.slnx")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new DirectoryNotFoundException("Could not locate Trazos.UI.slnx");
    }

    private static string ReadBundleScpCss()
    {
        var root = FindRepoRoot();
        var releasePath = Path.Combine(root, "src", "Trazos.UI", "obj", "Release", "net10.0", "scopedcss", "projectbundle", "Trazos.UI.bundle.scp.css");
        var debugPath = Path.Combine(root, "src", "Trazos.UI", "obj", "Debug", "net10.0", "scopedcss", "projectbundle", "Trazos.UI.bundle.scp.css");
        var path = File.Exists(releasePath) ? releasePath : debugPath;
        Assert.True(File.Exists(path), $"Expected Trazos.UI.bundle.scp.css at {releasePath} or {debugPath}");
        return File.ReadAllText(path);
    }

    [Fact]
    public void Bundle_scp_css_contains_safari_flex_gap_fallbacks_for_button_and_icon_button()
    {
        var css = ReadBundleScpCss();

        Assert.Contains("@supports not (inset: 0)", css, StringComparison.Ordinal);
        Assert.Matches(new Regex(@"\.trazos-btn\[b-[^\]]+\]\s*>\s*\*\s*\+\s*\*\s*\{[^}]*margin-left:\s*0\.5rem", RegexOptions.Singleline), css);
        Assert.Matches(new Regex(@"\.trazos-icon-btn\[b-[^\]]+\]\s*>\s*\*\s*\+\s*\*\s*\{[^}]*margin-left:\s*0;\s*margin-top:\s*0", RegexOptions.Singleline), css);
    }

    [Fact]
    public void Bundle_scp_css_contains_no_unguarded_safari_12_to_14_css_hazards()
    {
        var css = ReadBundleScpCss();

        foreach (Match m in Regex.Matches(css, @"(?<!selector\():has\("))
        {
            var preceding = css[..m.Index];
            var lastSupports = preceding.LastIndexOf("@supports selector(:has(*))", StringComparison.Ordinal);
            Assert.True(lastSupports >= 0, $"Unguarded :has( at index {m.Index}");
        }
        Assert.DoesNotMatch(new Regex(@"(?:^|[;\s{])(?:inset|padding-inline|margin-inline|inset-inline|inset-block)\s*:", RegexOptions.Multiline), css);

        if (css.Contains("@container", StringComparison.Ordinal))
        {
            Assert.Contains("@supports not (container-type: inline-size)", css, StringComparison.Ordinal);
        }

        foreach (Match m in Regex.Matches(css, @"([a-z-]+)\s*:\s*[^;}]*\b\d+(?:\.\d+)?(?:dvh|svh|lvh)\b"))
        {
            var prop = m.Groups[1].Value;
            Assert.Contains($"{prop}:", css[..m.Index], StringComparison.Ordinal);
        }
    }
}
