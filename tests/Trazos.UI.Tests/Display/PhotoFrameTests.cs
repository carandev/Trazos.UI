using Trazos.UI.Components;

namespace Trazos.UI.Tests.Display;

public class PhotoFrameTests : BunitContext
{
    [Fact]
    public void By_default_the_frame_keeps_the_natural_size()
    {
        var cut = Render<PhotoFrame>(p => p.Add(x => x.Src, "me.jpg").Add(x => x.Alt, "Portrait"));

        Assert.DoesNotContain("trazos-photo-frame-fit", cut.Find("figure").ClassList);
    }

    [Theory]
    [InlineData(PhotoFrameFit.Contain, "trazos-photo-frame-contain")]
    [InlineData(PhotoFrameFit.Cover, "trazos-photo-frame-cover")]
    [InlineData(PhotoFrameFit.Fill, "trazos-photo-frame-fill")]
    public void Fit_fills_the_container_with_the_chosen_mode(PhotoFrameFit fit, string expected)
    {
        var cut = Render<PhotoFrame>(p => p
            .Add(x => x.Src, "me.jpg").Add(x => x.Alt, "Portrait").Add(x => x.Fit, fit));

        var classes = cut.Find("figure").ClassList;
        Assert.Contains("trazos-photo-frame-fit", classes);
        Assert.Contains(expected, classes);
    }
}
