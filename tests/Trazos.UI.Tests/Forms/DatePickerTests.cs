using System.Globalization;
using Microsoft.AspNetCore.Components.Web;
using Trazos.UI.Components;
using Trazos.UI.Extensions;

namespace Trazos.UI.Tests.Forms;

public class DatePickerTests : BunitContext
{
    private DateOnly? _value;

    public DatePickerTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var localization = TrazosLocalization.Spanish();
        localization.Culture = CultureInfo.GetCultureInfo("es-CO");
        Services.AddTrazosUI(o => o.Localization = localization);
    }

    private IRenderedComponent<DateInput<DateOnly?>> Open(Action<ComponentParameterCollectionBuilder<DateInput<DateOnly?>>>? extra = null)
    {
        var cut = Render<DateInput<DateOnly?>>(p =>
        {
            p.Add(x => x.Id, "start").Add(x => x.Label, "Inicio").Add(x => x.Value, new DateOnly(2026, 11, 27))
                .Add(x => x.FirstDayOfWeek, DayOfWeek.Monday).Add(x => x.ValueChanged, (DateOnly? v) => _value = v);
            extra?.Invoke(p);
        });
        cut.Find(".trazos-date-trigger").Click();
        return cut;
    }

    private static string Focused(IRenderedComponent<DateInput<DateOnly?>> cut) =>
        cut.Find(".trazos-date-picker-cell[tabindex='0']").Id!.Split('-')[^1];

    [Fact]
    public void Only_an_editable_culture_field_has_the_calendar_button()
    {
        Assert.Single(Render<DateInput<DateOnly?>>().FindAll(".trazos-date-trigger"));
        Assert.Empty(Render<DateInput<DateOnly?>>(p => p.Add(x => x.Native, true)).FindAll(".trazos-date-trigger"));
        Assert.Empty(Render<DateInput<DateOnly?>>(p => p.Add(x => x.ReadOnly, true)).FindAll(".trazos-date-trigger"));
        Assert.True(Render<DateInput<DateOnly?>>(p => p.Add(x => x.Disabled, true)).Find(".trazos-date-trigger").HasAttribute("disabled"));
    }

    [Fact]
    public void It_opens_on_the_month_of_the_value_in_the_culture()
    {
        var cut = Open();

        Assert.Equal("Elegir fecha: Inicio", cut.Find("[role='dialog']").GetAttribute("aria-label"));
        Assert.Equal("Noviembre 2026", cut.Find(".trazos-date-picker-title").TextContent);
        Assert.Equal("lunes", cut.Find("th").GetAttribute("abbr"));
        Assert.Equal(30, cut.FindAll(".trazos-date-picker-cell").Count);
        // November 2026 starts on a Sunday, the last column of a week that starts on Monday.
        Assert.Equal(6, cut.FindAll("tbody tr:first-child td:empty").Count);
        Assert.Equal("27", cut.Find("[aria-selected='true']").TextContent.Trim());
    }

    [Fact]
    public void Picking_a_day_binds_it_writes_it_in_the_culture_and_closes()
    {
        var cut = Open();

        cut.Find("#start-picker-20261103").Click();

        Assert.Equal(new DateOnly(2026, 11, 3), _value);
        Assert.Equal("03/11/2026", cut.Find("input").GetAttribute("value"));
        Assert.Empty(cut.FindAll("[role='dialog']"));
    }

    [Theory]
    [InlineData("ArrowRight", false, "20261128")]
    [InlineData("ArrowUp", false, "20261120")]
    [InlineData("Home", false, "20261123")]
    [InlineData("End", false, "20261129")]
    [InlineData("PageDown", false, "20261227")]
    [InlineData("PageUp", true, "20251127")]
    public void The_keyboard_moves_the_focused_day(string key, bool shift, string expected)
    {
        var cut = Open();

        cut.Find("[role='dialog']").KeyDown(new KeyboardEventArgs { Key = key, ShiftKey = shift });

        Assert.Equal(expected, Focused(cut));
    }

    [Fact]
    public void Escape_closes_without_changing_the_value()
    {
        var cut = Open();

        cut.Find("[role='dialog']").KeyDown("Escape");

        Assert.Empty(cut.FindAll("[role='dialog']"));
        Assert.Null(_value);
    }

    [Fact]
    public void Days_out_of_range_cannot_be_picked_or_reached()
    {
        var cut = Open(p => p.Add(x => x.Min, new DateOnly(2026, 11, 26)).Add(x => x.Max, new DateOnly(2026, 11, 28)));

        var day = cut.Find("#start-picker-20261110");
        Assert.Equal("true", day.GetAttribute("aria-disabled"));
        day.Click();
        Assert.Null(_value);

        cut.Find("[role='dialog']").KeyDown("PageDown");
        Assert.Equal("20261128", Focused(cut));
    }

    [Fact]
    public void Month_mode_picks_the_first_day_of_a_month()
    {
        var cut = Open(p => p.Add(x => x.MonthOnly, true));

        Assert.Equal(12, cut.FindAll(".trazos-date-picker-cell").Count);
        cut.Find("#start-picker-20260201").Click();

        Assert.Equal(new DateOnly(2026, 2, 1), _value);
    }

    [Fact]
    public async Task Picking_replaces_invalid_text_and_its_error()
    {
        var cut = Open();
        await cut.Find("input").ChangeAsync(new() { Value = "abc" });
        Assert.NotEmpty(cut.FindAll(".trazos-input-error"));

        cut.Find("#start-picker-20261127").Click();

        Assert.Empty(cut.FindAll(".trazos-input-error"));
        Assert.Equal("27/11/2026", cut.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void The_title_opens_the_months_and_a_month_opens_its_days()
    {
        var cut = Open();

        cut.Find(".trazos-date-picker-title-button").Click();
        Assert.Equal("2026", cut.Find(".trazos-date-picker-title").TextContent.Trim());
        // The focus goes to the month of the focused day, which is named by its first day.
        Assert.Equal("start-picker-20261101", JSInterop.Invocations.Last(i => i.Identifier == "focusById").Arguments[0]);
        Assert.Equal(12, cut.FindAll(".trazos-date-picker-cell").Count);
        Assert.Equal("true", cut.Find("#start-picker-20261101").ParentElement!.GetAttribute("aria-selected"));

        cut.Find("#start-picker-20260301").Click();

        Assert.Equal("Marzo 2026", cut.Find(".trazos-date-picker-title").TextContent.Trim());
        Assert.Equal("20260327", Focused(cut));
        Assert.Null(_value);
    }

    [Fact]
    public void The_months_open_a_page_of_years_and_a_year_opens_its_months()
    {
        var cut = Open();

        cut.Find(".trazos-date-picker-title-button").Click();
        cut.Find(".trazos-date-picker-title-button").Click();
        Assert.Equal("2016–2027", cut.Find(".trazos-date-picker-title").TextContent.Trim());
        Assert.Empty(cut.FindAll(".trazos-date-picker-title-button"));
        Assert.Equal("y2026", Focused(cut));

        cut.Find("[role='dialog']").KeyDown("PageUp");
        Assert.Equal("2004–2015", cut.Find(".trazos-date-picker-title").TextContent.Trim());
        Assert.Equal("y2014", Focused(cut));

        cut.Find("#start-picker-y2010").Click();
        Assert.Equal("2010", cut.Find(".trazos-date-picker-title").TextContent.Trim());
        Assert.Equal("20101101", Focused(cut));
    }

    [Fact]
    public void Years_and_months_out_of_range_are_disabled()
    {
        var cut = Open(p => p.Add(x => x.Min, new DateOnly(2026, 3, 15)).Add(x => x.Max, new DateOnly(2027, 2, 1)));

        cut.Find(".trazos-date-picker-title-button").Click();
        Assert.Equal("true", cut.Find("#start-picker-20260201").GetAttribute("aria-disabled"));
        Assert.Null(cut.Find("#start-picker-20260301").GetAttribute("aria-disabled"));

        cut.Find(".trazos-date-picker-title-button").Click();
        Assert.Equal("true", cut.Find("#start-picker-y2025").GetAttribute("aria-disabled"));
        Assert.Null(cut.Find("#start-picker-y2027").GetAttribute("aria-disabled"));
    }

    [Fact]
    public void Days_that_the_field_does_not_allow_are_disabled()
    {
        var cut = Open(p => p.Add(x => x.IsDateDisabled, (DateOnly d) => d.DayOfWeek == DayOfWeek.Sunday));

        var sunday = cut.Find("#start-picker-20261129");
        Assert.Equal("true", sunday.GetAttribute("aria-disabled"));
        sunday.Click();

        Assert.Null(_value);
        Assert.NotEmpty(cut.FindAll("[role='dialog']"));
    }

    [Fact]
    public void Today_is_the_day_of_the_browser()
    {
        var module = JSInterop.SetupModule("./_content/Trazos.UI/trazos.js");
        module.Setup<string?>("localToday").SetResult("2031-05-10");

        var cut = Render<DateInput<DateOnly?>>(p => p.Add(x => x.Id, "start"));
        cut.Find(".trazos-date-trigger").Click();

        Assert.Equal("Mayo 2031", cut.Find(".trazos-date-picker-title").TextContent.Trim());
        Assert.Equal("date", cut.Find("#start-picker-20310510").GetAttribute("aria-current"));
    }
}
