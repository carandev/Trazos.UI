using System.Globalization;
using AngleSharp.Dom;
using Trazos.UI.Components;
using Trazos.UI.Extensions;
using Trazos.UI.Tests.Fixtures;

namespace Trazos.UI.Tests.Structure;

public class TimelineTests : BunitContext
{
    private static List<string> Titles(IRenderedComponent<TimelineHost> cut) =>
        cut.FindAll("li.trazos-timeline-item .trazos-timeline-title").Select(title => title.TextContent).ToList();

    private static IElement Event(IRenderedComponent<TimelineHost> cut, string title) =>
        cut.FindAll("li.trazos-timeline-item").First(item => item.QuerySelector(".trazos-timeline-title")!.TextContent == title);

    [Fact]
    public void It_is_an_ordered_list_of_the_events_newest_first()
    {
        var cut = Render<TimelineHost>();

        var list = cut.Find("ol.trazos-timeline-list");
        Assert.Equal("Work history", list.GetAttribute("aria-label"));
        Assert.Equal(["Salary change", "Position change", "Permanent contract", "Fixed-term contract"], Titles(cut));
    }

    [Fact]
    public void It_can_put_the_oldest_events_first()
    {
        var cut = Render<TimelineHost>(p => p.Add(x => x.Order, TimelineOrder.OldestFirst));

        Assert.Equal(["Fixed-term contract", "Permanent contract", "Position change", "Salary change"], Titles(cut));
    }

    [Fact]
    public void It_writes_a_date_a_range_and_an_open_range_with_machine_readable_times()
    {
        var cut = Render<TimelineHost>();

        Assert.Equal("01/07/2024", Event(cut, "Salary change").QuerySelector(".trazos-timeline-date")!.TextContent.Trim());
        Assert.Equal("09/02/2022 – present", Event(cut, "Permanent contract").QuerySelector(".trazos-timeline-date")!.TextContent.Trim());
        var range = Event(cut, "Fixed-term contract");
        Assert.Equal("01/03/2019 – 31/12/2021", range.QuerySelector(".trazos-timeline-date")!.TextContent.Trim());
        Assert.Equal("2021-12-31", range.QuerySelectorAll("time")[1].GetAttribute("datetime"));
    }

    [Fact]
    public void It_writes_an_open_range_in_Spanish_from_the_localization()
    {
        Services.AddTrazosUI(o => o.Localization = TrazosLocalization.Spanish());
        var cut = Render<TimelineHost>(p => p.Add(x => x.Culture, CultureInfo.GetCultureInfo("es-CO")));

        Assert.Equal("Desde 09/02/2022 hasta hoy", Event(cut, "Permanent contract").QuerySelector(".trazos-timeline-date")!.TextContent.Trim());
    }

    [Fact]
    public void It_groups_the_events_under_a_heading_per_year()
    {
        var cut = Render<TimelineHost>(p => p.Add(x => x.GroupByYear, true));

        Assert.Equal(["2024", "2022", "2019"], cut.FindAll("h3.trazos-timeline-year").Select(h => h.TextContent).ToArray());
        var group2022 = cut.FindAll("li.trazos-timeline-group")[1];
        Assert.Equal(2, group2022.QuerySelectorAll("li.trazos-timeline-item").Length);
        Assert.Equal("Work history", cut.Find("ol.trazos-timeline-groups").GetAttribute("aria-label"));
    }

    [Fact]
    public void It_shows_the_tone_the_icon_the_detail_and_marks_the_ongoing_event()
    {
        var cut = Render<TimelineHost>();

        var permanent = Event(cut, "Permanent contract");
        Assert.Contains("trazos-timeline-tone-olive", permanent.ClassList);
        Assert.Contains("trazos-timeline-item-ongoing", permanent.ClassList);
        Assert.Equal("Analyst", permanent.QuerySelector(".trazos-timeline-detail")!.TextContent);
        var marker = Event(cut, "Position change").QuerySelector(".trazos-timeline-marker")!;
        Assert.Equal("true", marker.GetAttribute("aria-hidden"));
        Assert.NotNull(marker.QuerySelector("[data-testid=icon]"));
        Assert.NotNull(Event(cut, "Salary change").QuerySelector(".trazos-timeline-dot"));
    }

    [Fact]
    public void It_takes_the_heading_level_and_the_date_format()
    {
        var cut = Render<TimelineHost>(p => p
            .Add(x => x.GroupByYear, true)
            .Add(x => x.HeadingLevel, 4)
            .Add(x => x.DateFormat, "MMM yyyy"));

        Assert.Equal(3, cut.FindAll("h4.trazos-timeline-year").Count);
        Assert.Equal("Mar 2019 – Dec 2021", Event(cut, "Fixed-term contract").QuerySelector(".trazos-timeline-date")!.TextContent.Trim());
    }

    [Fact]
    public void It_follows_events_that_come_and_go()
    {
        var cut = Render<TimelineHost>();
        cut.Render(p => p.Add(x => x.ShowPosition, false));

        Assert.Equal(["Salary change", "Permanent contract", "Fixed-term contract"], Titles(cut));
    }
}
