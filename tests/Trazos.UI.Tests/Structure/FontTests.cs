using System.Text.Json;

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
    public void Static_web_assets_manifest_includes_bundled_font_and_ofl_license()
    {
        var root = FindRepoRoot();
        var objDir = Path.Combine(root, "src", "Trazos.UI", "obj");
        var manifestPath = Directory
            .EnumerateFiles(objDir, "staticwebassets.build.json", SearchOption.AllDirectories)
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();

        Assert.True(manifestPath is not null && File.Exists(manifestPath),
            $"Expected staticwebassets.build.json under {objDir}");

        using var doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var assets = doc.RootElement.GetProperty("Assets").EnumerateArray().ToList();

        static string NormalizeRelativePath(JsonElement asset) =>
            (asset.GetProperty("RelativePath").GetString() ?? "").Replace("#[.{fingerprint}]?", "");

        var fontAsset = assets.FirstOrDefault(a =>
            NormalizeRelativePath(a) == "fonts/plus-jakarta-sans-latin.woff2"
            && a.GetProperty("AssetRole").GetString() == "Primary");
        Assert.True(fontAsset.ValueKind == JsonValueKind.Object,
            "fonts/plus-jakarta-sans-latin.woff2 is missing from staticwebassets.build.json");
        var fontIdentity = fontAsset.GetProperty("Identity").GetString()!;
        Assert.True(File.Exists(fontIdentity), $"Font asset file missing: {fontIdentity}");
        Assert.True(new FileInfo(fontIdentity).Length > 0, "Font file must not be empty");

        var oflAsset = assets.FirstOrDefault(a =>
            NormalizeRelativePath(a) == "fonts/OFL.txt"
            && a.GetProperty("AssetRole").GetString() == "Primary");
        Assert.True(oflAsset.ValueKind == JsonValueKind.Object,
            "fonts/OFL.txt is missing from staticwebassets.build.json");
        var oflIdentity = oflAsset.GetProperty("Identity").GetString()!;
        Assert.True(File.Exists(oflIdentity), $"License asset file missing: {oflIdentity}");
        Assert.Contains("SIL OPEN FONT LICENSE", File.ReadAllText(oflIdentity));
    }
}
