using Trazos.UI.Components;

namespace Trazos.UI.Tests.Structure;

public class PageHeaderTests : BunitContext
{
    [Fact]
    public void The_back_href_renders_a_link_above_the_title()
    {
        var cut = Render<PageHeader>(p => p
            .Add(x => x.Title, "Ada Lovelace")
            .Add(x => x.BackHref, "/employees")
            .Add(x => x.BackLabel, "Employees"));

        var back = cut.Find("a.trazos-page-header-back");
        Assert.Equal("/employees", back.GetAttribute("href"));
        Assert.Contains("Employees", back.TextContent);

        // The link sits above the header row, where the title is.
        Assert.Contains("trazos-page-header-row", back.NextElementSibling!.ClassList);
        Assert.Contains("Ada Lovelace", cut.Find(".trazos-page-header-title").TextContent);
    }

    [Fact]
    public void The_on_back_callback_renders_a_button_in_the_same_place()
    {
        var pressed = 0;
        var cut = Render<PageHeader>(p => p
            .Add(x => x.Title, "Ada Lovelace")
            .Add(x => x.OnBack, () => pressed++));

        var back = cut.Find("button.trazos-page-header-back");
        Assert.Contains("Back", back.TextContent);
        Assert.Contains("trazos-page-header-row", back.NextElementSibling!.ClassList);

        back.Click();
        Assert.Equal(1, pressed);
    }

    [Fact]
    public void The_back_label_is_used_by_the_back_button()
    {
        var cut = Render<PageHeader>(p => p
            .Add(x => x.Title, "Ada Lovelace")
            .Add(x => x.BackLabel, "Volver")
            .Add(x => x.OnBack, () => { }));

        Assert.Contains("Volver", cut.Find("button.trazos-page-header-back").TextContent);
    }

    [Fact]
    public void Without_a_back_href_or_an_on_back_callback_there_is_no_back_control()
    {
        var cut = Render<PageHeader>(p => p.Add(x => x.Title, "Ada Lovelace"));

        Assert.Empty(cut.FindAll(".trazos-page-header-back"));
    }

    [Fact]
    public void The_back_href_wins_over_the_on_back_callback()
    {
        var cut = Render<PageHeader>(p => p
            .Add(x => x.Title, "Ada Lovelace")
            .Add(x => x.BackHref, "/employees")
            .Add(x => x.OnBack, () => { }));

        Assert.Single(cut.FindAll("a.trazos-page-header-back"));
        Assert.Empty(cut.FindAll("button.trazos-page-header-back"));
    }
}
