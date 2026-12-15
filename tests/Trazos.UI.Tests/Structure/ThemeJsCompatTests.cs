using System.Text.RegularExpressions;

namespace Trazos.UI.Tests.Structure;

public partial class ThemeJsCompatTests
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

    private static string ReadWwwrootJs(string fileName)
    {
        var path = Path.Combine(FindRepoRoot(), "src", "Trazos.UI", "wwwroot", fileName);
        Assert.True(File.Exists(path), $"Expected JS file at {path}");
        return File.ReadAllText(path);
    }

    [Theory]
    [InlineData("trazos-theme.js")]
    [InlineData("trazos.js")]
    public void Wwwroot_js_contains_no_es2020_plus_syntax_or_apis(string fileName)
    {
        var js = ReadWwwrootJs(fileName);

        Assert.DoesNotContain("?.", js, StringComparison.Ordinal);
        Assert.DoesNotContain("??=", js, StringComparison.Ordinal);
        Assert.DoesNotContain("||=", js, StringComparison.Ordinal);
        Assert.DoesNotContain("&&=", js, StringComparison.Ordinal);
        Assert.DoesNotContain("??", js, StringComparison.Ordinal);
        Assert.DoesNotContain("globalThis", js, StringComparison.Ordinal);
        Assert.DoesNotContain("Object.fromEntries", js, StringComparison.Ordinal);
    }

    [Fact]
    public void Trazos_theme_js_uses_es5_syntax_and_matchMedia_feature_detection()
    {
        var js = ReadWwwrootJs("trazos-theme.js");

        Assert.DoesNotContain("=>", js, StringComparison.Ordinal);
        Assert.DoesNotMatch(new Regex(@"\b(?:let|const)\s+"), js);
        Assert.Contains("typeof system.addEventListener === 'function'", js, StringComparison.Ordinal);
        Assert.Contains("typeof system.addListener === 'function'", js, StringComparison.Ordinal);
    }

    [Fact]
    public void Trazos_js_uses_matchMedia_feature_detection_for_add_and_remove_listener()
    {
        var js = ReadWwwrootJs("trazos.js");

        Assert.Contains("typeof media.addEventListener === 'function'", js, StringComparison.Ordinal);
        Assert.Contains("typeof media.addListener === 'function'", js, StringComparison.Ordinal);
        Assert.Contains("typeof media.removeEventListener === 'function'", js, StringComparison.Ordinal);
        Assert.Contains("typeof media.removeListener === 'function'", js, StringComparison.Ordinal);
    }
}
