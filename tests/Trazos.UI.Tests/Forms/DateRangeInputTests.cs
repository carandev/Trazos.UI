using System.Globalization;
using Microsoft.AspNetCore.Components;
using Trazos.UI.Components;
using Trazos.UI.Extensions;

namespace Trazos.UI.Tests.Forms;

public class DateRangeInputTests : BunitContext
{
    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");

    private void UseCulture(CultureInfo culture)
    {
        var localization = TrazosLocalization.Default();
        localization.Culture = culture;
        Services.AddTrazosUI(o => o.Localization = localization);
    }

    [Fact]
    public void It_shows_one_label_for_the_two_dates()
    {
        var cut = Render<DateRangeInput<DateOnly?>>(p => p.Add(x => x.Label, "Vacations"));

        Assert.Single(cut.FindAll("legend"));
        Assert.Equal("Vacations", cut.Find("legend").TextContent.Trim());
        Assert.Equal(2, cut.FindAll("input").Count);
    }

    [Fact]
    public void It_shows_one_error_when_the_end_date_is_before_the_start_date()
    {
        var cut = Render<DateRangeInput<DateOnly?>>(p => p
            .Add(x => x.Start, new DateOnly(2026, 11, 27))
            .Add(x => x.End, new DateOnly(2026, 11, 1)));

        var errors = cut.FindAll(".trazos-input-error");
        Assert.Single(errors);
        Assert.Equal("The end date must be on or after the start date.", errors[0].TextContent);
    }

    [Fact]
    public void It_shows_no_error_when_the_dates_are_in_order()
    {
        var cut = Render<DateRangeInput<DateOnly?>>(p => p
            .Add(x => x.Start, new DateOnly(2026, 11, 1))
            .Add(x => x.End, new DateOnly(2026, 11, 27)));

        Assert.Empty(cut.FindAll(".trazos-input-error"));
    }

    [Fact]
    public void The_error_names_the_group_for_the_screen_readers()
    {
        var cut = Render<DateRangeInput<DateOnly?>>(p => p
            .Add(x => x.Start, new DateOnly(2026, 11, 27))
            .Add(x => x.End, new DateOnly(2026, 11, 1)));

        var error = cut.Find(".trazos-input-error");
        Assert.Equal("alert", error.GetAttribute("role"));
        Assert.Equal(error.GetAttribute("id"), cut.Find("fieldset").GetAttribute("aria-describedby"));
    }

    [Fact]
    public async Task It_binds_both_dates()
    {
        DateOnly? start = null;
        DateOnly? end = null;
        var cut = Render<DateRangeInput<DateOnly?>>(p => p
            .Add(x => x.Start, start)
            .Add(x => x.StartChanged, (DateOnly? v) => start = v)
            .Add(x => x.End, end)
            .Add(x => x.EndChanged, (DateOnly? v) => end = v));

        var inputs = cut.FindAll("input");
        await inputs[0].ChangeAsync(new ChangeEventArgs { Value = "2026-11-27" });
        Assert.Equal(new DateOnly(2026, 11, 27), start);

        await cut.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "2026-12-01" });
        Assert.Equal(new DateOnly(2026, 12, 1), end);
    }

    [Fact]
    public void The_dates_read_the_culture_of_the_app()
    {
        UseCulture(Colombia);

        var cut = Render<DateRangeInput<DateOnly?>>(p => p
            .Add(x => x.Start, new DateOnly(2026, 11, 27))
            .Add(x => x.End, new DateOnly(2026, 12, 1)));

        var inputs = cut.FindAll("input");
        Assert.Equal("27/11/2026", inputs[0].GetAttribute("value"));
        Assert.Equal("01/12/2026", inputs[1].GetAttribute("value"));
    }

    [Fact]
    public void Inside_a_form_the_same_message_of_the_model_is_shown_once()
    {
        var model = new VacationRangeModel();
        var cut = Render<VacationRangeForm>(p => p.Add(x => x.Model, model));

        cut.Find("form").Submit();

        var errors = cut.FindAll(".trazos-input-error");
        Assert.Single(errors);
        Assert.Equal("Enter the period.", errors[0].TextContent);
    }

    [Fact]
    public async Task Inside_a_form_the_range_error_goes_away_when_a_date_moves()
    {
        var model = new VacationRangeModel
        {
            Start = new DateOnly(2026, 11, 27),
            End = new DateOnly(2026, 11, 1),
        };
        var cut = Render<VacationRangeForm>(p => p.Add(x => x.Model, model));

        Assert.Single(cut.FindAll(".trazos-input-error"));

        await cut.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "2026-12-01" });

        Assert.Equal(new DateOnly(2026, 12, 1), model.End);
        Assert.Empty(cut.FindAll(".trazos-input-error"));
    }

    [Fact]
    public void Inside_a_trazos_form_the_same_message_of_the_model_is_shown_once()
    {
        var model = new VacationRangeModel();
        var cut = Render<TrazosVacationRangeForm>(p => p.Add(x => x.Model, model));

        cut.Find("form").Submit();

        var errors = cut.FindAll(".trazos-input-error");
        Assert.Single(errors);
        Assert.Equal("Enter the period.", errors[0].TextContent);
    }

    [Fact]
    public void Two_different_messages_of_the_model_are_shown_one_each()
    {
        var model = new DifferentMessageRangeModel();
        var cut = Render<DifferentMessageRangeForm>(p => p.Add(x => x.Model, model));

        cut.Find("form").Submit();

        var errors = cut.FindAll(".trazos-input-error");
        Assert.Equal(2, errors.Count);
        Assert.Contains(errors, error => error.TextContent == "Enter the start date.");
        Assert.Contains(errors, error => error.TextContent == "Enter the end date.");
    }

    [Fact]
    public void Both_inputs_have_aria_invalid_when_the_range_order_is_invalid()
    {
        var cut = Render<DateRangeInput<DateOnly?>>(p => p
            .Add(x => x.Start, new DateOnly(2026, 11, 27))
            .Add(x => x.End, new DateOnly(2026, 11, 1)));

        var inputs = cut.FindAll("input");
        Assert.Equal("true", inputs[0].GetAttribute("aria-invalid"));
        Assert.Equal("true", inputs[1].GetAttribute("aria-invalid"));
    }

    [Fact]
    public void Both_inputs_have_aria_invalid_when_Error_is_set()
    {
        var cut = Render<DateRangeInput<DateOnly?>>(p => p
            .Add(x => x.Error, "Pick the period."));

        var inputs = cut.FindAll("input");
        Assert.Equal("true", inputs[0].GetAttribute("aria-invalid"));
        Assert.Equal("true", inputs[1].GetAttribute("aria-invalid"));
    }

    [Fact]
    public void Neither_input_has_aria_invalid_when_the_range_is_valid()
    {
        var cut = Render<DateRangeInput<DateOnly?>>(p => p
            .Add(x => x.Start, new DateOnly(2026, 11, 1))
            .Add(x => x.End, new DateOnly(2026, 11, 27)));

        var inputs = cut.FindAll("input");
        Assert.Null(inputs[0].GetAttribute("aria-invalid"));
        Assert.Null(inputs[1].GetAttribute("aria-invalid"));
    }

    [Fact]
    public void Inside_a_form_only_the_invalid_bound_has_aria_invalid()
    {
        var model = new DifferentMessageRangeModel
        {
            Start = new DateOnly(2026, 11, 1),
        };
        var cut = Render<DifferentMessageRangeForm>(p => p.Add(x => x.Model, model));

        cut.Find("form").Submit();

        var inputs = cut.FindAll("input");
        Assert.Null(inputs[0].GetAttribute("aria-invalid"));
        Assert.Equal("true", inputs[1].GetAttribute("aria-invalid"));
    }

    [Fact]
    public void Inside_a_form_only_the_start_bound_has_aria_invalid_when_only_start_is_invalid()
    {
        var model = new DifferentMessageRangeModel
        {
            End = new DateOnly(2026, 11, 27),
        };
        var cut = Render<DifferentMessageRangeForm>(p => p.Add(x => x.Model, model));

        cut.Find("form").Submit();

        var inputs = cut.FindAll("input");
        Assert.Equal("true", inputs[0].GetAttribute("aria-invalid"));
        Assert.Null(inputs[1].GetAttribute("aria-invalid"));
    }

    [Fact]
    public void Plain_DateInput_without_Invalid_renders_no_aria_invalid()
    {
        var cut = Render<DateInput<DateOnly?>>(p => p.Add(x => x.Label, "Date"));

        Assert.Null(cut.Find("input").GetAttribute("aria-invalid"));
    }
}
