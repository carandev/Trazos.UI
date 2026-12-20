using Microsoft.AspNetCore.Components;
using Trazos.UI.Components;

namespace Trazos.UI.Tests.Structure;

public class LayoutPrimitivesTests : BunitContext
{
    [Fact]
    public void Stack_is_a_vertical_column_with_medium_gap_by_default()
    {
        var classes = Render<Stack>().Find("div").ClassList;

        Assert.Contains("trazos-stack-vertical", classes);
        Assert.Contains("trazos-stack-gap-md", classes);
        Assert.DoesNotContain("trazos-stack-wrap", classes);
    }

    [Fact]
    public void Stack_applies_direction_gap_alignment_and_wrap()
    {
        var classes = Render<Stack>(p => p
            .Add(x => x.Direction, StackDirection.Horizontal)
            .Add(x => x.Gap, SpaceSize.Xs)
            .Add(x => x.Align, StackAlign.Center)
            .Add(x => x.Justify, StackJustify.Between)
            .Add(x => x.Wrap, true)
            .AddUnmatched("data-x", "1")).Find("div[data-x]").ClassList;

        Assert.Superset(
            new HashSet<string>
            {
                "trazos-stack-horizontal", "trazos-stack-gap-xs", "trazos-stack-align-center",
                "trazos-stack-justify-between", "trazos-stack-wrap",
            },
            classes.ToHashSet());
    }

    [Fact]
    public void StackOnMobile_only_changes_horizontal_stacks()
    {
        Assert.Contains("trazos-stack-responsive", Render<Stack>(p => p
            .Add(x => x.Direction, StackDirection.Horizontal).Add(x => x.StackOnMobile, true)).Markup);
        Assert.Contains("trazos-stack-vertical", Render<Stack>(p => p.Add(x => x.StackOnMobile, true)).Markup);
    }

    [Fact]
    public void Grid_columns_fall_back_to_the_smaller_screen_and_keep_the_host_style()
    {
        var style = Render<Grid>(p => p
            .Add(x => x.Columns, 2).Add(x => x.ColumnsSm, 40).AddUnmatched("style", "color: red"))
            .Find(".trazos-grid").GetAttribute("style");

        Assert.Equal("--trazos-grid-cols: 2; --trazos-grid-cols-sm: 12; --trazos-grid-cols-lg: 12; color: red", style);
    }

    [Fact]
    public void Grid_with_a_minimum_width_fits_its_columns()
    {
        var grid = Render<Grid>(p => p.Add(x => x.MinItemWidth, "16rem")).Find(".trazos-grid");

        Assert.Contains("trazos-grid-auto", grid.ClassList);
        Assert.Equal("--trazos-grid-min: 16rem", grid.GetAttribute("style"));
    }

    [Fact]
    public void GridItem_spans_columns_per_screen()
    {
        var style = Render<GridItem>(p => p.Add(x => x.Span, 12).Add(x => x.SpanLg, 4))
            .Find(".trazos-grid-item").GetAttribute("style");

        Assert.Equal("--trazos-grid-span: 12; --trazos-grid-span-sm: 12; --trazos-grid-span-lg: 4", style);
    }

    [Fact]
    public void ActionListItem_is_a_link_a_button_or_plain_content()
    {
        var clicks = 0;
        Assert.Equal("/a", Render<ActionListItem>(p => p.Add(x => x.Href, "/a")).Find("li > a").GetAttribute("href"));
        Render<ActionListItem>(p => p.Add(x => x.OnClick, () => clicks++)).Find("li > button").Click();
        Assert.Equal(1, clicks);
        var plain = Render<ActionListItem>(p => p.AddChildContent("Text"));
        Assert.Empty(plain.FindAll("a, button"));
        Assert.Equal("Text", plain.Find("li > div").TextContent);
    }

    [Fact]
    public void A_disabled_link_row_is_a_disabled_button_and_trailing_stays_outside_the_action()
    {
        var cut = Render<ActionListItem>(p => p
            .Add(x => x.Href, "/a").Add(x => x.Disabled, true).Add(x => x.Selected, true)
            .Add(x => x.Trailing, "<i id='more'></i>"));

        Assert.Empty(cut.FindAll("a"));
        Assert.True(cut.Find("button").HasAttribute("disabled"));
        Assert.Equal("true", cut.Find("button").GetAttribute("aria-current"));
        Assert.NotNull(cut.Find("li > .trazos-action-list-trailing #more"));
    }

    [Fact]
    public void Blocks_inside_a_card_are_marked_to_keep_their_distance()
    {
        RenderFragment alert = b => { b.OpenComponent<Alert>(0); b.CloseComponent(); };

        Assert.NotNull(Render<Card>(p => p.Add(x => x.ChildContent, alert)).Find("[data-trazos-flow] > [data-trazos-block]"));
        // A filling card is a flex column: margins do not collapse there.
        Assert.Empty(Render<Card>(p => p.Add(x => x.ChildContent, alert).Add(x => x.Fill, true)).FindAll("[data-trazos-flow]"));
    }
}
