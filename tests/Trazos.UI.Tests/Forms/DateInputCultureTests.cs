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
    public async Task The_limits_are_kept_when_the_date_is_typed()
    {
        UseCulture(Colombia);

        DateOnly? value = null;
        var cut = Render<DateInput<DateOnly?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.Min, new DateOnly(2026, 1, 1))
            .Add(x => x.Max, new DateOnly(2026, 12, 31))
            .Add(x => x.ValueChanged, (DateOnly? v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "01/01/2020" });
        Assert.Equal(new DateOnly(2026, 1, 1), value);

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "01/01/2030" });
        Assert.Equal(new DateOnly(2026, 12, 31), value);
    }
}
