using System.Globalization;
using Microsoft.AspNetCore.Components;
using Trazos.UI.Components;
using Trazos.UI.Extensions;

namespace Trazos.UI.Tests.Forms;

public class DateInputCultureTests : BunitContext
{
    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");
    private static readonly CultureInfo UnitedStates = CultureInfo.GetCultureInfo("en-US");

    /// <summary>Registers the localization with a culture, the way an app does.</summary>
    private void UseCulture(CultureInfo culture, bool spanish = true)
    {
        var localization = spanish ? TrazosLocalization.Spanish() : TrazosLocalization.English();
        localization.Culture = culture;
        Services.AddTrazosUI(o => o.Localization = localization);
    }

    [Fact]
    public void Without_a_culture_the_field_keeps_the_native_picker()
    {
        var cut = Render<DateInput<DateOnly?>>(p => p.Add(x => x.Value, new DateOnly(2026, 11, 27)));

        var input = cut.Find("input");
        Assert.Equal("date", input.GetAttribute("type"));
        Assert.Equal("2026-11-27", input.GetAttribute("value"));
        Assert.Null(input.GetAttribute("placeholder"));
        Assert.Null(input.GetAttribute("inputmode"));
    }

    [Fact]
    public void A_culture_shows_the_date_the_way_the_culture_writes_it()
    {
        UseCulture(Colombia);

        var cut = Render<DateInput<DateOnly?>>(p => p.Add(x => x.Value, new DateOnly(2026, 11, 27)));

        var input = cut.Find("input");
        Assert.Equal("text", input.GetAttribute("type"));
        Assert.Equal("27/11/2026", input.GetAttribute("value"));
        Assert.Equal("numeric", input.GetAttribute("inputmode"));
        Assert.Equal("dd/mm/aaaa", input.GetAttribute("placeholder"));
    }

    [Fact]
    public async Task A_culture_parses_the_date_the_way_the_culture_writes_it()
    {
        UseCulture(Colombia);

        DateOnly? value = null;
        var cut = Render<DateInput<DateOnly?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, (DateOnly? v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "27/11/2026" });

        Assert.Equal(new DateOnly(2026, 11, 27), value);
    }

    [Fact]
    public void The_placeholder_letters_follow_the_language_of_the_localization()
    {
        UseCulture(Colombia, spanish: false);

        var cut = Render<DateInput<DateOnly?>>(p => p.Add(x => x.Value, new DateOnly(2026, 11, 27)));

        Assert.Equal("dd/mm/yyyy", cut.Find("input").GetAttribute("placeholder"));
    }

    [Fact]
    public async Task A_culture_reads_a_day_or_a_month_with_one_digit()
    {
        UseCulture(Colombia);

        DateOnly? value = null;
        var cut = Render<DateInput<DateOnly?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, (DateOnly? v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "1/12/2026" });

        Assert.Equal(new DateOnly(2026, 12, 1), value);
    }

    [Fact]
    public void The_culture_parameter_wins_over_the_culture_of_the_localization()
    {
        UseCulture(Colombia);

        var cut = Render<DateInput<DateOnly?>>(p => p
            .Add(x => x.Value, new DateOnly(2026, 11, 27))
            .Add(x => x.Culture, UnitedStates));

        Assert.Equal("11/27/2026", cut.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void Native_keeps_the_picker_even_with_a_culture()
    {
        UseCulture(Colombia);

        var cut = Render<DateInput<DateOnly?>>(p => p
            .Add(x => x.Value, new DateOnly(2026, 11, 27))
            .Add(x => x.Native, true));

        var input = cut.Find("input");
        Assert.Equal("date", input.GetAttribute("type"));
        Assert.Equal("2026-11-27", input.GetAttribute("value"));
        Assert.Null(input.GetAttribute("placeholder"));
    }

    [Fact]
    public async Task Native_parses_the_iso_date_as_before()
    {
        UseCulture(Colombia);

        DateOnly? value = null;
        var cut = Render<DateInput<DateOnly?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.Native, true)
            .Add(x => x.ValueChanged, (DateOnly? v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "2026-11-27" });

        Assert.Equal(new DateOnly(2026, 11, 27), value);
    }

    [Fact]
    public async Task The_month_variant_shows_the_month_and_the_year_of_the_culture()
    {
        UseCulture(Colombia);

        DateOnly? value = new DateOnly(2026, 11, 1);
        var cut = Render<DateInput<DateOnly?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.MonthOnly, true)
            .Add(x => x.ValueChanged, (DateOnly? v) => value = v));

        var input = cut.Find("input");
        Assert.Equal("text", input.GetAttribute("type"));
        Assert.Equal("11/2026", input.GetAttribute("value"));
        Assert.Equal("mm/aaaa", input.GetAttribute("placeholder"));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "12/2026" });

        Assert.Equal(new DateOnly(2026, 12, 1), value);
    }

    [Fact]
    public async Task Text_that_is_not_a_date_of_the_culture_shows_the_invalid_date_message()
    {
        UseCulture(Colombia);

        DateOnly? value = null;
        var cut = Render<DateInput<DateOnly?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, (DateOnly? v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "27/11/26" });

        Assert.Null(value);
        Assert.Equal("Ingresa una fecha válida.", cut.Find(".trazos-input-error").TextContent);
    }

    [Fact]
    public async Task A_typed_date_out_of_the_limits_is_kept_with_an_error_that_names_the_limit()
    {
        UseCulture(Colombia);

        DateOnly? value = null;
        var cut = Render<DateInput<DateOnly?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.Min, new DateOnly(2026, 1, 1))
            .Add(x => x.Max, new DateOnly(2026, 12, 31))
            .Add(x => x.ValueChanged, (DateOnly? v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "01/01/2020" });
        Assert.Null(value);
        Assert.Equal("Ingresa una fecha igual o posterior a 01/01/2026.", cut.Find(".trazos-input-error").TextContent);

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "01/01/2030" });
        Assert.Null(value);
        Assert.Equal("Ingresa una fecha igual o anterior a 31/12/2026.", cut.Find(".trazos-input-error").TextContent);

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "15/06/2026" });
        Assert.Equal(new DateOnly(2026, 6, 15), value);
        Assert.Empty(cut.FindAll(".trazos-input-error"));
    }

    [Fact]
    public async Task A_typed_day_that_the_field_does_not_allow_shows_an_error()
    {
        UseCulture(Colombia);

        DateOnly? value = null;
        var cut = Render<DateInput<DateOnly?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.IsDateDisabled, (DateOnly d) => d.DayOfWeek == DayOfWeek.Sunday)
            .Add(x => x.ValueChanged, (DateOnly? v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "29/11/2026" });

        Assert.Null(value);
        Assert.Equal("Esta fecha no está disponible.", cut.Find(".trazos-input-error").TextContent);
    }

    [Fact]
    public async Task The_native_field_also_keeps_its_limits()
    {
        DateOnly? value = null;
        var cut = Render<DateInput<DateOnly?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.Max, new DateOnly(2026, 12, 31))
            .Add(x => x.ValueChanged, (DateOnly? v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "2030-01-01" });

        Assert.Null(value);
        Assert.NotEmpty(cut.FindAll(".trazos-input-error"));
    }

    [Theory]
    [InlineData("27112026")]
    [InlineData("27-11-2026")]
    [InlineData("27.11.2026")]
    [InlineData("27 11 2026")]
    [InlineData(" 27/11/2026 ")]
    public async Task A_culture_reads_the_date_with_other_separators_or_none(string text)
    {
        UseCulture(Colombia);

        DateOnly? value = null;
        var cut = Render<DateInput<DateOnly?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, (DateOnly? v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = text });

        Assert.Equal(new DateOnly(2026, 11, 27), value);
    }

    [Theory]
    [InlineData("2711202")]
    [InlineData("27/11/2026x")]
    [InlineData("31/02/2026")]
    [InlineData("27/11")]
    public async Task Text_that_is_not_a_whole_date_is_rejected(string text)
    {
        UseCulture(Colombia);

        DateOnly? value = null;
        var cut = Render<DateInput<DateOnly?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, (DateOnly? v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = text });

        Assert.Null(value);
        Assert.Equal("Ingresa una fecha válida.", cut.Find(".trazos-input-error").TextContent);
    }

    [Fact]
    public async Task Digits_follow_the_order_of_the_culture()
    {
        UseCulture(UnitedStates, spanish: false);

        DateOnly? value = null;
        var cut = Render<DateInput<DateOnly?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, (DateOnly? v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "11272026" });

        Assert.Equal(new DateOnly(2026, 11, 27), value);
    }

    [Fact]
    public void The_text_box_carries_the_pattern_of_its_separators()
    {
        UseCulture(Colombia);

        Assert.Equal("dd/MM/yyyy", Render<DateInput<DateOnly?>>().Find("input").GetAttribute("data-trazos-date-mask"));
        Assert.Equal("MM/yyyy", Render<DateInput<DateOnly?>>(p => p.Add(x => x.MonthOnly, true)).Find("input").GetAttribute("data-trazos-date-mask"));
        Assert.Null(Render<DateInput<DateOnly?>>(p => p.Add(x => x.Native, true)).Find("input").GetAttribute("data-trazos-date-mask"));
        Assert.Null(Render<DateInput<DateOnly?>>(p => p.Add(x => x.ReadOnly, true)).Find("input").GetAttribute("data-trazos-date-mask"));
    }

    [Fact]
    public async Task The_script_of_the_separators_loads_the_first_time_the_field_gets_the_focus()
    {
        UseCulture(Colombia);
        var module = JSInterop.SetupModule("./_content/Trazos.UI/trazos.js");
        module.SetupVoid("watchDateMasks").SetVoidResult();

        var cut = Render<DateInput<DateOnly?>>();
        Assert.Empty(JSInterop.Invocations);

        await cut.Find("input").FocusInAsync(new());

        Assert.Single(module.Invocations, i => i.Identifier == "watchDateMasks");
        // Once loaded the field stops listening, so later focus changes cost nothing.
        await Assert.ThrowsAsync<MissingEventHandlerException>(() => cut.Find("input").FocusInAsync(new()));
    }

    [Fact]
    public void The_calendar_button_can_be_hidden()
    {
        UseCulture(Colombia);

        var cut = Render<DateInput<DateOnly?>>(p => p.Add(x => x.ShowCalendarButton, false));

        Assert.Empty(cut.FindAll(".trazos-date-trigger"));
    }
}
