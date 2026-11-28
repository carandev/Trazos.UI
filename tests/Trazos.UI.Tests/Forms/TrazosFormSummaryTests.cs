using System;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Trazos.UI.Components;
using Trazos.UI.Extensions;

namespace Trazos.UI.Tests.Forms;

public class TrazosFormSummaryTests : BunitContext
{
    public class SevenFieldsModel
    {
        [Required(ErrorMessage = "A es obligatorio")] public string? A { get; set; }
        [Required(ErrorMessage = "B es obligatorio")] public string? B { get; set; }
        [Required(ErrorMessage = "C es obligatorio")] public string? C { get; set; }
        [Required(ErrorMessage = "D es obligatorio")] public string? D { get; set; }
        [Required(ErrorMessage = "E es obligatorio")] public string? E { get; set; }
        [Required(ErrorMessage = "F es obligatorio")] public string? F { get; set; }
        [Required(ErrorMessage = "G es obligatorio")] public string? G { get; set; }
    }

    public class OneFieldModel
    {
        [Required(ErrorMessage = "Name is required")] public string? Name { get; set; }
    }

    private static RenderFragment<EditContext> Fields(object model, params string[] names) => _ => builder =>
    {
        var seq = 0;
        foreach (var name in names)
        {
            var property = model.GetType().GetProperty(name)!;
            var expression = Expression.Lambda<Func<string?>>(Expression.Property(Expression.Constant(model), property));
            builder.OpenComponent<TextInput>(seq++);
            builder.AddAttribute(seq++, "Id", $"field-{name}");
            builder.AddAttribute(seq++, "Value", (string?)property.GetValue(model));
            builder.AddAttribute(seq++, "ValueChanged", EventCallback.Factory.Create<string?>(model, v => property.SetValue(model, v)));
            builder.AddAttribute(seq++, "ValueExpression", expression);
            builder.CloseComponent();
        }
    };

    private BunitJSModuleInterop SetupModule()
    {
        var module = JSInterop.SetupModule("./_content/Trazos.UI/trazos.js");
        module.SetupVoid("focusFirstInvalid", _ => true).SetVoidResult();
        return module;
    }

    [Fact]
    public void Counts_the_missing_fields_in_spanish_after_an_invalid_submit()
    {
        Services.AddTrazosUI(o => o.Localization = TrazosLocalization.Spanish());
        var model = new SevenFieldsModel();
        var cut = Render<TrazosForm>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.ShowMissingFieldsCount, true)
            .Add(x => x.ChildContent, Fields(model, "A", "B", "C", "D", "E", "F", "G")));

        Assert.Empty(cut.FindAll(".trazos-validation-summary"));

        cut.Find("form").Submit();

        var summary = cut.Find(".trazos-validation-summary");
        Assert.Equal("alert", summary.GetAttribute("role"));
        Assert.Equal("Faltan 7 campos", summary.QuerySelector(".trazos-validation-summary-title")!.TextContent.Trim());
        Assert.Equal(7, summary.QuerySelectorAll("li.validation-message").Length);
    }

    [Fact]
    public void Uses_the_singular_headline_for_one_field()
    {
        var model = new OneFieldModel();
        var cut = Render<TrazosForm>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.ShowMissingFieldsCount, true)
            .Add(x => x.ChildContent, Fields(model, "Name")));

        cut.Find("form").Submit();

        Assert.Equal("1 field needs attention", cut.Find(".trazos-validation-summary-title").TextContent.Trim());
    }

    [Fact]
    public void Without_the_count_the_form_keeps_the_built_in_summary()
    {
        var model = new OneFieldModel();
        var cut = Render<TrazosForm>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.ChildContent, Fields(model, "Name")));

        cut.Find("form").Submit();

        Assert.Empty(cut.FindAll(".trazos-validation-summary"));
        Assert.Equal("Name is required", cut.Find("ul.validation-errors li.validation-message").TextContent.Trim());
    }

    [Fact]
    public void Moves_the_focus_to_the_first_invalid_field_after_an_invalid_submit()
    {
        var module = SetupModule();
        var model = new SevenFieldsModel();
        var cut = Render<TrazosForm>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.FocusFirstInvalidField, true)
            .Add(x => x.ChildContent, Fields(model, "A", "B")));

        var formId = cut.Find("form").GetAttribute("id");
        Assert.False(string.IsNullOrEmpty(formId));

        cut.Find("form").Submit();

        cut.WaitForAssertion(() =>
        {
            var call = Assert.Single(module.Invocations, i => i.Identifier == "focusFirstInvalid");
            Assert.Equal(formId, call.Arguments[0]);
        });
    }

    [Fact]
    public void Does_not_move_the_focus_by_default()
    {
        var module = SetupModule();
        var model = new OneFieldModel();
        var cut = Render<TrazosForm>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.ChildContent, Fields(model, "Name")));

        cut.Find("form").Submit();

        Assert.DoesNotContain(module.Invocations, i => i.Identifier == "focusFirstInvalid");
    }

    [Fact]
    public void Keeps_working_with_an_OnSubmit_handler()
    {
        var module = SetupModule();
        var model = new OneFieldModel();
        var submitted = 0;
        var cut = Render<TrazosForm>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.FocusFirstInvalidField, true)
            .Add(x => x.OnSubmit, (EditContext context) => { submitted++; context.Validate(); })
            .Add(x => x.ChildContent, Fields(model, "Name")));

        cut.Find("form").Submit();

        Assert.Equal(1, submitted);
        cut.WaitForAssertion(() => Assert.Contains(module.Invocations, i => i.Identifier == "focusFirstInvalid"));
    }

    [Fact]
    public void The_form_has_no_id_unless_FocusFirstInvalidField_is_on()
    {
        var model = new OneFieldModel();
        var cut = Render<TrazosForm>(p => p.Add(x => x.Model, model).Add(x => x.ChildContent, Fields(model, "Name")));

        Assert.Null(cut.Find("form").GetAttribute("id"));
    }
}
