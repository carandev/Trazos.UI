using System;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Trazos.UI.Components;
using Trazos.UI.Extensions;

namespace Trazos.UI.Tests.Forms;

public class DateRangeInFormTests : BunitContext
{
    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");

    private void UseCulture(CultureInfo culture)
    {
        var localization = TrazosLocalization.Default();
        localization.Culture = culture;
        Services.AddTrazosUI(o => o.Localization = localization);
    }

    private sealed class DateTimeRangeModel
    {
        [Required(ErrorMessage = "Enter the start date.")]
        public DateTime? Start { get; set; }

        [Required(ErrorMessage = "Enter the end date.")]
        public DateTime? End { get; set; }
    }

    private static RenderFragment<EditContext> DateRangeChild(DifferentMessageRangeModel model) => _ => builder =>
    {
        builder.OpenComponent<DateRangeInput<DateOnly?>>(0);
        builder.AddAttribute(1, "Label", "Vacations");
        builder.AddAttribute(2, "Start", model.Start);
        builder.AddAttribute(3, "StartChanged", EventCallback.Factory.Create<DateOnly?>(model, v => model.Start = v));
        builder.AddAttribute(4, "StartExpression", (Expression<Func<DateOnly?>>)(() => model.Start));
        builder.AddAttribute(5, "End", model.End);
        builder.AddAttribute(6, "EndChanged", EventCallback.Factory.Create<DateOnly?>(model, v => model.End = v));
        builder.AddAttribute(7, "EndExpression", (Expression<Func<DateOnly?>>)(() => model.End));
        builder.CloseComponent();
    };

    private static RenderFragment<EditContext> DateTimeRangeChild(DateTimeRangeModel model) => _ => builder =>
    {
        builder.OpenComponent<DateRangeInput<DateTime?>>(0);
        builder.AddAttribute(1, "Label", "Vacations");
        builder.AddAttribute(2, "Start", model.Start);
        builder.AddAttribute(3, "StartChanged", EventCallback.Factory.Create<DateTime?>(model, v => model.Start = v));
        builder.AddAttribute(4, "StartExpression", (Expression<Func<DateTime?>>)(() => model.Start));
        builder.AddAttribute(5, "End", model.End);
        builder.AddAttribute(6, "EndChanged", EventCallback.Factory.Create<DateTime?>(model, v => model.End = v));
        builder.AddAttribute(7, "EndExpression", (Expression<Func<DateTime?>>)(() => model.End));
        builder.CloseComponent();
    };

    [Fact]
    public async Task TrazosForm_with_DifferentMessageRangeModel_clears_start_error_and_aria_invalid_when_start_is_filled()
    {
        var model = new DifferentMessageRangeModel();
        var cut = Render<TrazosForm>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.ChildContent, DateRangeChild(model)));

        cut.Find("form").Submit();

        var errors = cut.FindAll(".trazos-input-error");
        Assert.Equal(2, errors.Count);
        var inputs = cut.FindAll("input");
        Assert.Equal("true", inputs[0].GetAttribute("aria-invalid"));
        Assert.Equal("true", inputs[1].GetAttribute("aria-invalid"));

        await inputs[0].ChangeAsync(new ChangeEventArgs { Value = "2026-11-27" });

        Assert.Equal(new DateOnly(2026, 11, 27), model.Start);
        errors = cut.FindAll(".trazos-input-error");
        Assert.Single(errors);
        Assert.Equal("Enter the end date.", errors[0].TextContent);

        inputs = cut.FindAll("input");
        Assert.Null(inputs[0].GetAttribute("aria-invalid"));
        Assert.Equal("true", inputs[1].GetAttribute("aria-invalid"));
    }

    [Fact]
    public async Task TrazosForm_in_culture_text_mode_clears_start_error_and_aria_invalid_when_start_is_filled()
    {
        UseCulture(Colombia);
        var model = new DifferentMessageRangeModel();
        var cut = Render<TrazosForm>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.ChildContent, DateRangeChild(model)));

        cut.Find("form").Submit();

        Assert.Equal(2, cut.FindAll(".trazos-input-error").Count);

        await cut.FindAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = "27/11/2026" });

        Assert.Equal(new DateOnly(2026, 11, 27), model.Start);
        var errors = cut.FindAll(".trazos-input-error");
        Assert.Single(errors);
        Assert.Equal("Enter the end date.", errors[0].TextContent);

        var inputs = cut.FindAll("input");
        Assert.Null(inputs[0].GetAttribute("aria-invalid"));
        Assert.Equal("true", inputs[1].GetAttribute("aria-invalid"));
    }

    [Fact]
    public async Task TrazosVacationRangeForm_with_razor_bind_clears_aria_invalid_on_start_when_start_filled_and_error_when_both_filled()
    {
        var model = new VacationRangeModel();
        var cut = Render<TrazosVacationRangeForm>(p => p.Add(x => x.Model, model));

        cut.Find("form").Submit();

        Assert.Single(cut.FindAll(".trazos-input-error"));
        var inputs = cut.FindAll("input");
        Assert.Equal("true", inputs[0].GetAttribute("aria-invalid"));
        Assert.Equal("true", inputs[1].GetAttribute("aria-invalid"));

        await inputs[0].ChangeAsync(new ChangeEventArgs { Value = "2026-11-27" });

        Assert.Equal(new DateOnly(2026, 11, 27), model.Start);
        inputs = cut.FindAll("input");
        Assert.Null(inputs[0].GetAttribute("aria-invalid"));
        Assert.Equal("true", inputs[1].GetAttribute("aria-invalid"));
        Assert.Single(cut.FindAll(".trazos-input-error"));

        await inputs[1].ChangeAsync(new ChangeEventArgs { Value = "2026-12-01" });

        Assert.Equal(new DateOnly(2026, 12, 1), model.End);
        inputs = cut.FindAll("input");
        Assert.Null(inputs[0].GetAttribute("aria-invalid"));
        Assert.Null(inputs[1].GetAttribute("aria-invalid"));
        Assert.Empty(cut.FindAll(".trazos-input-error"));
    }

    [Fact]
    public async Task TrazosForm_with_FocusFirstInvalidField_clears_start_error_and_aria_invalid_when_start_is_filled()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var model = new DifferentMessageRangeModel();
        var cut = Render<TrazosForm>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.FocusFirstInvalidField, true)
            .Add(x => x.ChildContent, DateRangeChild(model)));

        cut.Find("form").Submit();
        Assert.Equal(2, cut.FindAll(".trazos-input-error").Count);

        await cut.FindAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = "2026-11-27" });

        var errors = cut.FindAll(".trazos-input-error");
        Assert.Single(errors);
        Assert.Equal("Enter the end date.", errors[0].TextContent);

        var inputs = cut.FindAll("input");
        Assert.Null(inputs[0].GetAttribute("aria-invalid"));
        Assert.Equal("true", inputs[1].GetAttribute("aria-invalid"));
    }

    [Fact]
    public async Task TrazosForm_with_DateTime_nullable_clears_start_error_and_aria_invalid_when_start_is_filled()
    {
        var model = new DateTimeRangeModel();
        var cut = Render<TrazosForm>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.ChildContent, DateTimeRangeChild(model)));

        cut.Find("form").Submit();
        Assert.Equal(2, cut.FindAll(".trazos-input-error").Count);

        await cut.FindAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = "2026-11-27" });

        var errors = cut.FindAll(".trazos-input-error");
        Assert.Single(errors);
        Assert.Equal("Enter the end date.", errors[0].TextContent);

        var inputs = cut.FindAll("input");
        Assert.Null(inputs[0].GetAttribute("aria-invalid"));
        Assert.Equal("true", inputs[1].GetAttribute("aria-invalid"));
    }

    [Fact]
    public async Task TrazosForm_with_ShowMissingFieldsCount_clears_start_error_and_updates_summary()
    {
        var model = new DifferentMessageRangeModel();
        var cut = Render<TrazosForm>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.ShowMissingFieldsCount, true)
            .Add(x => x.ChildContent, DateRangeChild(model)));

        cut.Find("form").Submit();
        Assert.Equal(2, cut.FindAll(".trazos-input-error").Count);
        Assert.Equal(2, cut.FindAll("ul.validation-errors li").Count);

        await cut.FindAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = "2026-11-27" });

        var errors = cut.FindAll(".trazos-input-error");
        Assert.Single(errors);
        Assert.Equal("Enter the end date.", errors[0].TextContent);
        Assert.Single(cut.FindAll("ul.validation-errors li"));
        Assert.Equal("Enter the end date.", cut.Find("ul.validation-errors li").TextContent);
        Assert.Null(cut.FindAll("input")[0].GetAttribute("aria-invalid"));
        Assert.Equal("true", cut.FindAll("input")[1].GetAttribute("aria-invalid"));
    }

    [Fact]
    public async Task TrazosForm_with_Model_replaced_on_rerender_resets_edit_context_and_clears_errors()
    {
        var model1 = new DifferentMessageRangeModel();
        var cut = Render<TrazosForm>(p => p
            .Add(x => x.Model, model1)
            .Add(x => x.ChildContent, DateRangeChild(model1)));

        cut.Find("form").Submit();
        Assert.Equal(2, cut.FindAll(".trazos-input-error").Count);

        var model2 = new DifferentMessageRangeModel { Start = new DateOnly(2026, 11, 27) };
        cut.Render(p => p
            .Add(x => x.Model, model2)
            .Add(x => x.ChildContent, DateRangeChild(model2)));

        Assert.Empty(cut.FindAll(".trazos-input-error"));
        var inputs = cut.FindAll("input");
        Assert.Null(inputs[0].GetAttribute("aria-invalid"));
        Assert.Null(inputs[1].GetAttribute("aria-invalid"));

        cut.Find("form").Submit();
        var errors = cut.FindAll(".trazos-input-error");
        Assert.Single(errors);
        Assert.Equal("Enter the end date.", errors[0].TextContent);
        Assert.Null(cut.FindAll("input")[0].GetAttribute("aria-invalid"));
        Assert.Equal("true", cut.FindAll("input")[1].GetAttribute("aria-invalid"));

        await cut.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "2026-12-01" });
        Assert.Empty(cut.FindAll(".trazos-input-error"));
        Assert.Null(cut.FindAll("input")[1].GetAttribute("aria-invalid"));
    }

    [Fact]
    public async Task PeriodCreateLikeForm_in_es_CO_clears_required_error_and_aria_invalid_when_start_is_filled()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        UseCulture(Colombia);
        var model = new PeriodCreateLikeModel();
        var cut = Render<PeriodCreateLikeForm>(p => p.Add(x => x.Model, model));

        await cut.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "30/09/2026" });
        await cut.FindAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = "" });

        cut.Find("form").Submit();

        var errors = cut.FindAll(".trazos-input-error");
        Assert.Single(errors);
        Assert.Equal("Escribe la fecha de inicio del período.", errors[0].TextContent);
        Assert.Equal("true", cut.FindAll("input")[0].GetAttribute("aria-invalid"));
        Assert.Equal("true", cut.FindAll("input")[1].GetAttribute("aria-invalid"));
        Assert.NotEmpty(cut.FindAll(".trazos-validation-summary"));

        await cut.FindAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = "01/09/2026" });

        Assert.Equal(new DateOnly(2026, 9, 1), model.StartDate);
        Assert.Empty(cut.FindAll(".trazos-input-error"));
        Assert.Null(cut.FindAll("input")[0].GetAttribute("aria-invalid"));
        Assert.Null(cut.FindAll("input")[1].GetAttribute("aria-invalid"));
        Assert.Empty(cut.FindAll(".trazos-validation-summary"));
    }

    [Fact]
    public async Task PeriodCreateLikeForm_in_native_mode_clears_required_error_and_aria_invalid_when_start_is_filled()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var model = new PeriodCreateLikeModel();
        var cut = Render<PeriodCreateLikeForm>(p => p.Add(x => x.Model, model));

        await cut.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "2026-09-30" });
        await cut.FindAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = "" });

        cut.Find("form").Submit();

        var errors = cut.FindAll(".trazos-input-error");
        Assert.Single(errors);
        Assert.Equal("Escribe la fecha de inicio del período.", errors[0].TextContent);
        Assert.Equal("true", cut.FindAll("input")[0].GetAttribute("aria-invalid"));
        Assert.Equal("true", cut.FindAll("input")[1].GetAttribute("aria-invalid"));

        await cut.FindAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = "2026-09-01" });

        Assert.Equal(new DateOnly(2026, 9, 1), model.StartDate);
        Assert.Empty(cut.FindAll(".trazos-input-error"));
        Assert.Null(cut.FindAll("input")[0].GetAttribute("aria-invalid"));
        Assert.Null(cut.FindAll("input")[1].GetAttribute("aria-invalid"));
        Assert.Empty(cut.FindAll(".trazos-validation-summary"));
    }
}
