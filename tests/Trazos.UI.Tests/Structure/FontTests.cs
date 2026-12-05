namespace Trazos.UI.Tests.Structure;

public class FontTests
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

    [Fact]
    public void Generated_trazos_css_contains_plus_jakarta_sans_font_face_and_body_font_rule()
    {
        var root = FindRepoRoot();
        var cssPath = Path.Combine(root, "src", "Trazos.UI", "wwwroot", "trazos.css");
        Assert.True(File.Exists(cssPath), $"Expected generated CSS at {cssPath}");

        var css = File.ReadAllText(cssPath);
        Assert.Contains("@font-face", css);
        Assert.Contains("font-family: 'Plus Jakarta Sans'", css);
        Assert.Contains("url('./fonts/plus-jakarta-sans-latin.woff2')", css);
        Assert.Contains(":where(body)", css);
        Assert.Contains("var(--trazos-font-ui, var(--trazos-font-sans))", css);
    }

    [Fact]
    public void Bundled_font_and_ofl_license_exist_in_wwwroot_fonts()
    {
        var root = FindRepoRoot();
        var fontsDir = Path.Combine(root, "src", "Trazos.UI", "wwwroot", "fonts");
        var woff2Path = Path.Combine(fontsDir, "plus-jakarta-sans-latin.woff2");
        var oflPath = Path.Combine(fontsDir, "OFL.txt");

        Assert.True(File.Exists(woff2Path), $"Expected font file at {woff2Path}");
        Assert.True(new FileInfo(woff2Path).Length > 0, "Font file must not be empty");
        Assert.True(File.Exists(oflPath), $"Expected license file at {oflPath}");
        Assert.Contains("SIL OPEN FONT LICENSE", File.ReadAllText(oflPath));
    }
}
