using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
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

    private IRenderedComponent<DateRangeInput<DateOnly?>> RenderRange(
        Action<ComponentParameterCollectionBuilder<DateRangeInput<DateOnly?>>>? extra = null)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        UseCulture(Colombia);
        return Render<DateRangeInput<DateOnly?>>(p =>
        {
            p.Add(x => x.Id, "trip").Add(x => x.Label, "Viaje")
                .Add(x => x.FirstDayOfWeek, DayOfWeek.Monday)
                .Add(x => x.Start, _start).Add(x => x.StartChanged, (DateOnly? v) => _start = v)
                .Add(x => x.End, _end).Add(x => x.EndChanged, (DateOnly? v) => _end = v);
            extra?.Invoke(p);
        });
    }

    private DateOnly? _start;
    private DateOnly? _end;

    [Fact]
    public void With_a_culture_the_range_has_one_calendar_for_both_dates()
    {
        var cut = RenderRange();

        var button = Assert.Single(cut.FindAll(".trazos-date-trigger"));
        Assert.Equal("Choose dates: Viaje", button.GetAttribute("aria-label"));
        Assert.Contains("trazos-date-range-trigger", button.ClassList);
    }

    [Fact]
    public void Native_fields_keep_no_calendar_of_their_own()
    {
        UseCulture(Colombia);

        var cut = Render<DateRangeInput<DateOnly?>>(p => p.Add(x => x.Native, true));

        Assert.Empty(cut.FindAll(".trazos-date-trigger"));
    }

    [Fact]
    public void Two_clicks_pick_the_start_and_the_end_in_order()
    {
        var cut = RenderRange();
        cut.Find(".trazos-date-trigger").Click();
        cut.Find("[role='dialog']").KeyDown("PageDown");
        var month = cut.Find(".trazos-date-picker-title").TextContent.Trim();
        Assert.NotEmpty(month);

        var cells = cut.FindAll(".trazos-date-picker-cell");
        var later = cells[20].Id!;
        var earlier = cells[4].Id!;

        cut.Find($"#{later}").Click();
        Assert.Equal("Choose the end date.", cut.Find(".trazos-date-picker-hint").TextContent);
        cut.Find($"#{earlier}").Click();

        Assert.Empty(cut.FindAll("[role='dialog']"));
        Assert.NotNull(_start);
        Assert.Equal(16, _end!.Value.DayNumber - _start!.Value.DayNumber);
    }

    [Fact]
    public void The_current_range_is_highlighted()
    {
        _start = new DateOnly(2026, 11, 10);
        _end = new DateOnly(2026, 11, 13);
        var cut = RenderRange();
        cut.Find(".trazos-date-trigger").Click();

        Assert.Contains("trazos-date-picker-range-start", cut.Find("#trip-picker-20261110").ClassList);
        Assert.Contains("trazos-date-picker-in-range", cut.Find("#trip-picker-20261111").ClassList);
        Assert.Contains("trazos-date-picker-range-end", cut.Find("#trip-picker-20261113").ClassList);
        Assert.Equal(4, cut.FindAll("td[aria-selected='true']").Count);
        Assert.Equal("lunes", cut.Find("th").GetAttribute("abbr"));
    }

    [Fact]
    public void The_hovered_day_previews_the_end_of_the_range()
    {
        _start = new DateOnly(2026, 11, 10);
        var cut = RenderRange();
        cut.Find(".trazos-date-trigger").Click();

        cut.Find("#trip-picker-20261102").Click();
        cut.Find("#trip-picker-20261105").MouseEnter(new MouseEventArgs());

        Assert.Equal(4, cut.FindAll("td[aria-selected='true']").Count);
    }

    [Fact]
    public void A_preset_picks_its_range_from_the_day_of_the_browser()
    {
        var module = JSInterop.SetupModule("./_content/Trazos.UI/trazos.js");
        module.Setup<string?>("localToday").SetResult("2026-11-27");
        var cut = RenderRange(p => p
            .Add(x => x.Max, new DateOnly(2026, 11, 30))
            .Add(x => x.Presets, new[]
            {
                DateRangePreset.LastDays("Últimos 7 días", 7),
                DateRangePreset.ThisMonth("Este mes"),
            }));
        cut.Find(".trazos-date-trigger").Click();

        var presets = cut.FindAll(".trazos-date-picker-preset");
        Assert.False(presets[0].HasAttribute("disabled"));
        Assert.False(presets[1].HasAttribute("disabled"));
        presets[0].Click();

        Assert.Equal(new DateOnly(2026, 11, 21), _start);
        Assert.Equal(new DateOnly(2026, 11, 27), _end);
        Assert.Equal("21/11/2026", cut.FindAll("input")[0].GetAttribute("value"));
    }

    [Fact]
    public void A_preset_out_of_the_limits_is_disabled()
    {
        var module = JSInterop.SetupModule("./_content/Trazos.UI/trazos.js");
        module.Setup<string?>("localToday").SetResult("2026-11-27");
        var cut = RenderRange(p => p
            .Add(x => x.Max, new DateOnly(2026, 11, 28))
            .Add(x => x.Presets, new[] { DateRangePreset.ThisMonth("Este mes") }));
        cut.Find(".trazos-date-trigger").Click();

        Assert.True(cut.Find(".trazos-date-picker-preset").HasAttribute("disabled"));
    }

    [Fact]
    public void A_picked_range_keeps_the_time_of_a_DateTime()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        UseCulture(Colombia);
        DateTime? start = new DateTime(2026, 11, 2, 9, 30, 0);
        DateTime? end = null;
        var cut = Render<DateRangeInput<DateTime?>>(p => p
            .Add(x => x.Id, "trip")
            .Add(x => x.Start, start).Add(x => x.StartChanged, (DateTime? v) => start = v)
            .Add(x => x.End, end).Add(x => x.EndChanged, (DateTime? v) => end = v));
        cut.Find(".trazos-date-trigger").Click();

        cut.Find("#trip-picker-20261103").Click();
        cut.Find("#trip-picker-20261106").Click();

        Assert.Equal(new DateTime(2026, 11, 3, 9, 30, 0), start);
        Assert.Equal(new DateTime(2026, 11, 6), end);
    }

    [Fact]
    public void Preset_helpers_build_their_ranges()
    {
        var today = new DateOnly(2026, 3, 31);

        Assert.Equal((new DateOnly(2026, 3, 25), today), DateRangePreset.LastDays("x", 7).Range(today));
        Assert.Equal((new DateOnly(2026, 3, 1), today), DateRangePreset.ThisMonth("x").Range(today));
        Assert.Equal((new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 28)), DateRangePreset.PreviousMonth("x").Range(today));
        Assert.Throws<ArgumentOutOfRangeException>(() => DateRangePreset.LastDays("x", 0));
    }

    [Fact]
    public async Task A_parent_bound_with_bind_gets_both_dates_of_a_picked_range()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        // In a browser the focus goes back to the button through JavaScript, so the pick yields
        // there and the parent re-renders before the second callback.
        var focus = JSInterop.SetupVoid("Blazor._internal.domWrapper.focus", _ => true);
        UseCulture(Colombia);
        var cut = Render<BoundRangeHost>();
        cut.Find(".trazos-date-trigger").Click();

        var cells = cut.FindAll(".trazos-date-picker-cell");
        var first = cells[2].Id!;
        var second = cells[9].Id!;
        cut.Find($"#{first}").Click();
        cut.Find($"#{second}").Click();
        Assert.Single(focus.Invocations);
        await cut.InvokeAsync(() => focus.SetVoidResult());

        cut.WaitForAssertion(() => Assert.NotNull(cut.Instance.Start));
        Assert.Equal(7, cut.Instance.End!.Value.DayNumber - cut.Instance.Start!.Value.DayNumber);
        Assert.All(cut.FindAll("input"), input => Assert.NotEqual(string.Empty, input.GetAttribute("value")));
    }
}
