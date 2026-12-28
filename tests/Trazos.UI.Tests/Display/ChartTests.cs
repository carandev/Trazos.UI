using System.Globalization;
using AngleSharp.Dom;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Trazos.UI.Components;
using Trazos.UI.Extensions;

namespace Trazos.UI.Tests.Display;

public class ChartTests : BunitContext
{
    private static readonly string[] Months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"];

    private static readonly IReadOnlyList<ChartSeries> Payroll =
    [
        new("2025", "2025", [10m, 12m, 11m, 13m, 12m, 14m]),
        new("2026", "2026", [12m, 13m, null, 15m, new ChartPoint(9m, Partial: true, Note: "Month in progress")]),
    ];

    public ChartTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<LineChart> RenderLine(Action<ComponentParameterCollectionBuilder<LineChart>>? extra = null) =>
        Render<LineChart>(p =>
        {
            p.Add(x => x.Title, "Payroll cost")
                .Add(x => x.Categories, Months)
                .Add(x => x.Series, Payroll)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"));
            extra?.Invoke(p);
        });

    private static IElement SeriesGroup(IRenderedComponent<LineChart> cut, string key) =>
        cut.Find($"[data-series=\"{key}\"]");

    private static string AttributeOf(IElement element, string name) => element.GetAttribute(name) ?? string.Empty;

    [Fact]
    public void It_is_a_figure_named_by_its_title_with_a_summary_for_screen_readers()
    {
        var cut = RenderLine();

        var figure = cut.Find("figure.trazos-chart.trazos-chart-kind-line");
        var titleId = AttributeOf(figure, "aria-labelledby");
        Assert.Equal("Payroll cost", cut.Find($"#{titleId}").TextContent);

        var plot = cut.Find(".trazos-chart-plot");
        Assert.Equal("0", plot.GetAttribute("tabindex"));
        var summary = cut.Find($"#{AttributeOf(plot, "aria-describedby")}");
        Assert.Equal("2 series over 6 categories, from Jan to Jun. Use the arrow keys to move through the data.", summary.TextContent.Trim());
    }

    [Fact]
    public void It_cuts_the_line_at_a_null_value_and_dashes_the_segment_to_a_partial_point()
    {
        var cut = RenderLine();

        var paths = SeriesGroup(cut, "2026").QuerySelectorAll("path");
        Assert.Equal(2, paths.Length);
        Assert.Equal(2, AttributeOf(paths[0], "d").Split('L').Length);
        Assert.Contains("trazos-chart-line-partial", paths[1].ClassList);
        Assert.Single(SeriesGroup(cut, "2026").QuerySelectorAll(".trazos-chart-marker-partial"));
    }

    [Fact]
    public void It_keeps_the_colors_of_the_emphasized_series_and_mutes_the_rest()
    {
        var cut = RenderLine(p => p.Add(x => x.EmphasizedKeys, new[] { "2026" }));

        Assert.Contains("var(--trazos-chart-1)", AttributeOf(SeriesGroup(cut, "2026"), "style"));
        Assert.Contains("var(--trazos-chart-muted)", AttributeOf(SeriesGroup(cut, "2025"), "style"));
        Assert.Contains("trazos-chart-line-muted", SeriesGroup(cut, "2025").QuerySelector("path")!.ClassList);
    }

    [Fact]
    public void Hiding_a_series_keeps_the_colors_of_the_others_and_the_last_one_stays()
    {
        IReadOnlyList<ChartSeries> series =
        [
            ChartSeries.FromValues("a", "Alpha", [1m, 2m]),
            ChartSeries.FromValues("b", "Beta", [2m, 3m]),
            ChartSeries.FromValues("c", "Gamma", [3m, 4m]),
        ];
        var cut = Render<LineChart>(p => p
            .Add(x => x.Title, "Payroll cost")
            .Add(x => x.Categories, new[] { "Q1", "Q2" })
            .Add(x => x.Series, series));

        var alpha = cut.FindAll(".trazos-chart-legend-item").First(b => b.TextContent.Trim() == "Alpha");
        Assert.Equal("true", alpha.GetAttribute("aria-pressed"));
        alpha.Click();

        Assert.Empty(cut.FindAll("[data-series=\"a\"]"));
        Assert.Contains("var(--trazos-chart-3)", AttributeOf(cut.Find("[data-series=\"c\"]"), "style"));
        Assert.Equal("false", cut.FindAll(".trazos-chart-legend-item")[0].GetAttribute("aria-pressed"));

        cut.FindAll(".trazos-chart-legend-item")[1].Click();
        Assert.True(cut.FindAll(".trazos-chart-legend-item")[2].HasAttribute("disabled"));
    }

    [Fact]
    public void It_shows_a_tooltip_with_every_series_of_the_category_under_the_pointer()
    {
        var cut = RenderLine();

        cut.FindAll("rect.trazos-chart-hit")[4].TriggerEvent("onmouseenter", new MouseEventArgs());

        var tooltip = cut.Find(".trazos-chart-tooltip");
        Assert.Equal("true", tooltip.GetAttribute("aria-hidden"));
        Assert.Equal("May", tooltip.QuerySelector(".trazos-chart-tooltip-title")!.TextContent);
        var rows = tooltip.QuerySelectorAll(".trazos-chart-tooltip-row");
        Assert.Equal("12", rows[0].QuerySelector(".trazos-chart-tooltip-value")!.TextContent);
        Assert.Equal("Month in progress", rows[1].QuerySelector(".trazos-chart-tooltip-note")!.TextContent);
        Assert.NotNull(cut.Find(".trazos-chart-guide"));

        cut.Find(".trazos-chart-plot").TriggerEvent("onmouseleave", new MouseEventArgs());
        Assert.Empty(cut.FindAll(".trazos-chart-tooltip"));
    }

    [Fact]
    public void It_moves_through_the_data_with_the_arrow_keys_and_reads_each_point()
    {
        var cut = RenderLine();
        var plot = () => cut.Find(".trazos-chart-plot");
        string Live() => cut.Find("[aria-live=\"polite\"]").TextContent;

        plot().KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        Assert.Equal("Jan: 2025 10; 2026 12", Live());

        plot().KeyDown(new KeyboardEventArgs { Key = "End" });
        Assert.Equal("Jun: 2025 14; 2026 —", Live());

        plot().KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
        plot().KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        plot().KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        Assert.Equal("May, 2026 9 (Month in progress)", Live());
    }

    [Fact]
    public void It_reports_the_point_of_Enter_and_of_a_click()
    {
        ChartPointClick? clicked = null;
        var cut = RenderLine(p => p.Add(x => x.OnPointClick, (ChartPointClick click) => clicked = click));

        var plot = () => cut.Find(".trazos-chart-plot");
        plot().KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        plot().KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        plot().KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        plot().KeyDown(new KeyboardEventArgs { Key = "Enter" });

        Assert.NotNull(clicked);
        Assert.Equal(1, clicked!.CategoryIndex);
        Assert.Equal("Feb", clicked.Category);
        Assert.Equal("2025", clicked.Series.Key);
        Assert.Equal(12m, clicked.Point.Value);

        var points = cut.FindAll("circle.trazos-chart-hit-point");
        Assert.Equal(10, points.Count);
        points[9].Click();
        Assert.Equal(4, clicked.CategoryIndex);
        Assert.Equal("2026", clicked.Series.Key);
        Assert.True(clicked.Point.Partial);
    }

    [Fact]
    public void It_shows_and_hides_a_table_with_the_same_data()
    {
        var shown = false;
        var cut = RenderLine(p => p.Add(x => x.ShowTableChanged, (bool value) => shown = value));
        var toggle = cut.Find(".trazos-chart-table-toggle");
        Assert.Equal("Show table", toggle.TextContent.Trim());
        Assert.Equal("false", toggle.GetAttribute("aria-expanded"));

        toggle.Click();

        Assert.True(shown);
        var table = cut.Find("table.trazos-chart-table");
        Assert.Equal(["Category", "2025", "2026"], table.QuerySelectorAll("thead th").Select(th => th.TextContent).ToArray());
        var may = table.QuerySelectorAll("tbody tr")[4];
        Assert.Equal("9", may.QuerySelectorAll("td")[1].ChildNodes[0].TextContent.Trim());
        Assert.Equal("Month in progress", may.QuerySelector(".trazos-chart-table-note")!.TextContent);
        Assert.Equal("—", table.QuerySelectorAll("tbody tr")[2].QuerySelectorAll("td")[1].TextContent.Trim());
        Assert.Equal("Hide table", cut.Find(".trazos-chart-table-toggle").TextContent.Trim());
    }

    [Fact]
    public void It_writes_the_axis_with_compact_numbers_the_prefix_and_the_localization()
    {
        Services.AddTrazosUI(o => o.Localization = TrazosLocalization.Spanish());
        var cut = Render<LineChart>(p => p
            .Add(x => x.Title, "Costo")
            .Add(x => x.Categories, new[] { "ene", "feb" })
            .Add(x => x.Series, new[] { ChartSeries.FromValues("a", "A", [4_000_000m, 10_000_000m]) })
            .Add(x => x.AxisPrefix, "$ ")
            .Add(x => x.Culture, CultureInfo.GetCultureInfo("es-CO")));

        var labels = cut.FindAll(".trazos-chart-grid .trazos-chart-axis-label").Select(t => t.TextContent).ToList();
        Assert.Contains("$ 0", labels);
        Assert.Contains("$ 2 M", labels);
        Assert.Contains("$ 10 M", labels);
        Assert.Equal("Ver tabla", cut.Find(".trazos-chart-table-toggle").TextContent.Trim());
    }

    [Fact]
    public void It_skips_category_labels_on_a_narrow_screen_instead_of_overlapping_them()
    {
        var twelve = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
        var cut = Render<LineChart>(p => p
            .Add(x => x.Title, "Payroll cost")
            .Add(x => x.Categories, twelve)
            .Add(x => x.Series, new[] { ChartSeries.FromValues("a", "A", twelve.Select((_, i) => (decimal?)i)) }));

        Assert.Equal(12, cut.FindAll(".trazos-chart-categories text").Count);

        cut.InvokeAsync(() => cut.Instance.SetWidth(200));

        var shown = cut.FindAll(".trazos-chart-categories text");
        Assert.True(shown.Count < 12);
        Assert.Equal("Jan", shown[0].TextContent);
        Assert.Equal("0 0 200 280", cut.Find("svg").GetAttribute("viewBox"));
    }

    [Fact]
    public void It_watches_its_width_in_the_browser()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("./_content/Trazos.UI/trazos.js");
        module.SetupVoid("watchChart", _ => true);

        RenderLine();

        Assert.Single(module.Invocations, invocation => invocation.Identifier == "watchChart");
    }

    [Fact]
    public void It_shows_the_empty_state_when_no_series_has_a_value_and_a_placeholder_while_loading()
    {
        var empty = Render<LineChart>(p => p
            .Add(x => x.Title, "Payroll cost")
            .Add(x => x.Categories, Months)
            .Add(x => x.Series, new[] { new ChartSeries("a", "A", [null]) }));
        Assert.Equal("No data to show.", empty.Find(".trazos-empty-state-title").TextContent);
        Assert.Empty(empty.FindAll(".trazos-chart-table-toggle"));

        var loading = RenderLine(p => p.Add(x => x.Loading, true));
        Assert.NotNull(loading.Find(".trazos-skeleton"));
        Assert.Empty(loading.FindAll("svg"));
    }

    [Fact]
    public void It_can_hide_the_title_and_keep_it_as_the_accessible_name()
    {
        var cut = RenderLine(p => p.Add(x => x.HideTitle, true));

        var titleId = AttributeOf(cut.Find("figure"), "aria-labelledby");
        var title = cut.Find($"#{titleId}");
        Assert.Contains("trazos-visually-hidden", title.ClassList);
        Assert.Equal("Payroll cost", title.TextContent);
    }

    private static readonly IReadOnlyList<ChartSeries> Contracts =
    [
        ChartSeries.FromValues("started", "Started", [8m, 12m, 10m]),
        ChartSeries.FromValues("ended", "Ended", [5m, 7m, 9m]),
    ];

    private static readonly string[] Years = ["2024", "2025", "2026"];

    [Fact]
    public void The_kind_of_the_chart_is_a_class_that_no_mark_uses()
    {
        // .trazos-chart-line and .trazos-chart-bar style the marks; on the root,
        // every SVG text inherited the stroke of a line.
        var line = RenderLine().Find("figure");
        var bar = RenderBar().Find("figure");

        Assert.Contains("trazos-chart-kind-line", line.ClassList);
        Assert.DoesNotContain("trazos-chart-line", line.ClassList);
        Assert.Contains("trazos-chart-kind-bar", bar.ClassList);
        Assert.DoesNotContain("trazos-chart-bar", bar.ClassList);
    }

    private IRenderedComponent<BarChart> RenderBar(Action<ComponentParameterCollectionBuilder<BarChart>>? extra = null) =>
        Render<BarChart>(p =>
        {
            p.Add(x => x.Title, "Contracts")
                .Add(x => x.Categories, Years)
                .Add(x => x.Series, Contracts)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"));
            extra?.Invoke(p);
        });

    private static double Number(IElement element, string name) =>
        double.Parse(element.GetAttribute(name)!, CultureInfo.InvariantCulture);

    [Fact]
    public void Bars_go_side_by_side_from_zero()
    {
        var cut = RenderBar();

        var bars = cut.FindAll("rect.trazos-chart-bar");
        Assert.Equal(6, bars.Count);
        Assert.True(Number(bars[1], "x") - Number(bars[0], "x") > Number(bars[0], "width"));
        Assert.NotNull(cut.Find(".trazos-chart-baseline"));
    }

    [Fact]
    public void Stacked_bars_leave_a_gap_and_add_the_total_to_the_tooltip()
    {
        var cut = RenderBar(p => p.Add(x => x.Mode, BarChartMode.Stacked));

        var started = cut.FindAll("rect.trazos-chart-bar").First(b => b.GetAttribute("data-series") == "started");
        var ended = cut.FindAll("rect.trazos-chart-bar").First(b => b.GetAttribute("data-series") == "ended");
        Assert.Equal(2, Number(started, "y") - (Number(ended, "y") + Number(ended, "height")), 2);

        started.TriggerEvent("onmouseenter", new MouseEventArgs());
        var total = cut.Find(".trazos-chart-tooltip-row-total");
        Assert.Equal("Total", total.QuerySelector(".trazos-chart-tooltip-name")!.TextContent);
        Assert.Equal("13", total.QuerySelector(".trazos-chart-tooltip-value")!.TextContent);
    }

    [Fact]
    public void Bars_stacked_to_100_percent_show_percents_on_the_axis_and_in_the_tooltip()
    {
        var cut = RenderBar(p => p.Add(x => x.Mode, BarChartMode.StackedPercent));

        var labels = cut.FindAll(".trazos-chart-grid .trazos-chart-axis-label").Select(t => t.TextContent).ToList();
        Assert.Equal("100%", labels[^1].Replace(" ", string.Empty, StringComparison.Ordinal));

        cut.Find("rect.trazos-chart-bar").TriggerEvent("onmouseenter", new MouseEventArgs());
        var value = cut.Find(".trazos-chart-tooltip-value").TextContent.Replace(" ", string.Empty, StringComparison.Ordinal);
        Assert.Equal("8(61.5%)", value);
    }

    [Fact]
    public void Horizontal_bars_put_the_names_on_the_left_and_draw_the_reference_line()
    {
        var cut = Render<BarChart>(p => p
            .Add(x => x.Title, "Contracts")
            .Add(x => x.Orientation, ChartOrientation.Horizontal)
            .Add(x => x.Categories, new[] { "The department of human resources and payroll", "Sales" })
            .Add(x => x.Series, new[] { ChartSeries.FromValues("a", "A", [30m, 45m]) })
            .Add(x => x.ReferenceValue, 40m)
            .Add(x => x.ReferenceLabel, "Cap 40"));

        var names = cut.FindAll(".trazos-chart-categories text").Select(t => t.TextContent).ToList();
        Assert.Equal("Sales", names[1]);
        Assert.EndsWith("…", names[0], StringComparison.Ordinal);
        Assert.Equal("Cap 40", cut.Find(".trazos-chart-reference-label").TextContent);
        Assert.NotNull(cut.Find(".trazos-chart-reference-line"));
    }

    [Fact]
    public void Horizontal_bars_move_between_categories_with_up_and_down()
    {
        var cut = RenderBar(p => p.Add(x => x.Orientation, ChartOrientation.Horizontal));
        var plot = () => cut.Find(".trazos-chart-plot");
        string Live() => cut.Find("[aria-live=\"polite\"]").TextContent;

        plot().KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        plot().KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        Assert.Equal("2025: Started 12; Ended 7", Live());

        plot().KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        Assert.Equal("2025, Started 12", Live());
        Assert.Single(cut.FindAll(".trazos-chart-bar-focused"));
    }

    [Fact]
    public void Partial_bars_are_drawn_lighter()
    {
        var cut = Render<BarChart>(p => p
            .Add(x => x.Title, "Contracts")
            .Add(x => x.Categories, Years)
            .Add(x => x.Series, new[] { new ChartSeries("a", "A", [1m, 2m, new ChartPoint(1m, Partial: true)]) }));

        Assert.Single(cut.FindAll(".trazos-chart-bar-partial"));
    }
}
