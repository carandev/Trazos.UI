using Trazos.UI.Components;

namespace Trazos.UI.Tests.Display;

public class SectionHeadingSizeTests : BunitContext
{
    [Fact]
    public void Keeps_the_large_size_by_default()
    {
        var cut = Render<SectionHeading>(p => p.Add(x => x.Title, "Resumen"));

        Assert.Equal("trazos-section-heading", cut.Find("div").ClassName.Trim());
    }

    [Theory]
    [InlineData(SectionHeadingSize.Medium, "trazos-section-heading-medium")]
    [InlineData(SectionHeadingSize.Small, "trazos-section-heading-small")]
    public void A_smaller_size_sits_below_the_page_title(SectionHeadingSize size, string sizeClass)
    {
        var cut = Render<SectionHeading>(p => p.Add(x => x.Title, "Resumen").Add(x => x.Size, size).Add(x => x.Level, 3));

        Assert.Contains(sizeClass, cut.Find("div.trazos-section-heading").ClassList);
        Assert.Equal("Resumen", cut.Find("h3").TextContent.Trim());
    }
}
