using Microsoft.Extensions.DependencyInjection;
using Trazos.UI.Components;
using Trazos.UI.Tests.Fixtures;

namespace Trazos.UI.Tests.Forms;

public class QuantityStepperTests : BunitContext
{
    [Fact]
    public void Increments_and_decrements_the_value()
    {
        var value = 2;
        var cut = Render<QuantityStepper>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, v => value = v));

        var dec = cut.Find("button[aria-label='Decrease']");
        var inc = cut.Find("button[aria-label='Increase']");
        var live = cut.Find("[aria-live='polite']");

        Assert.Equal("2", live.TextContent.Trim());

        inc.Click();
        Assert.Equal(3, value);

        dec.Click();
        Assert.Equal(2, value);
    }

    [Fact]
    public void Clamps_values_and_disables_buttons_at_bounds()
    {
        var value = 0;
        var cut = Render<QuantityStepper>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.Min, 0)
            .Add(x => x.Max, 3)
            .Add(x => x.Step, 2)
            .Add(x => x.ValueChanged, v => value = v));

        var dec = cut.Find("button[aria-label='Decrease']");
        var inc = cut.Find("button[aria-label='Increase']");

        Assert.True(dec.HasAttribute("disabled"));
        Assert.False(inc.HasAttribute("disabled"));

        inc.Click();
        Assert.Equal(2, value);

        cut.Render(p => p
            .Add(x => x.Value, value)
            .Add(x => x.Min, 0)
            .Add(x => x.Max, 3)
            .Add(x => x.Step, 2)
            .Add(x => x.ValueChanged, v => value = v));

        // Next step from 2 by 2 would be 4, clamped to Max (3)
        cut.Find("button[aria-label='Increase']").Click();
        Assert.Equal(3, value);

        cut.Render(p => p
            .Add(x => x.Value, value)
            .Add(x => x.Min, 0)
            .Add(x => x.Max, 3)
            .Add(x => x.Step, 2)
            .Add(x => x.ValueChanged, v => value = v));

        Assert.True(cut.Find("button[aria-label='Increase']").HasAttribute("disabled"));
    }

    [Fact]
    public void Disabled_disables_both_buttons()
    {
        var changed = false;
        var cut = Render<QuantityStepper>(p => p
            .Add(x => x.Value, 5)
            .Add(x => x.Disabled, true)
            .Add(x => x.ValueChanged, _ => changed = true));

        var dec = cut.Find("button[aria-label='Decrease']");
        var inc = cut.Find("button[aria-label='Increase']");

        Assert.True(dec.HasAttribute("disabled"));
        Assert.True(inc.HasAttribute("disabled"));

        inc.Click();
        dec.Click();
        Assert.False(changed);
    }

    [Fact]
    public void Compact_mode_uses_aria_label_without_a_visible_label()
    {
        var cut = Render<QuantityStepper>(p => p
            .Add(x => x.Value, 1)
            .Add(x => x.AriaLabel, "Coffee quantity"));

        Assert.Empty(cut.FindAll("label"));
        var group = cut.Find("[role='group']");
        Assert.Equal("Coffee quantity", group.GetAttribute("aria-label"));
    }

    [Fact]
    public void Uses_english_and_spanish_localization_presets()
    {
        Services.AddSingleton(TrazosLocalization.Spanish());
        var esCut = Render<QuantityStepper>(p => p.Add(x => x.Value, 1));
        Assert.NotNull(esCut.Find("button[aria-label='Disminuir']"));
        Assert.NotNull(esCut.Find("button[aria-label='Aumentar']"));
    }

    [Fact]
    public void Binds_inside_an_edit_form_with_validation()
    {
        var model = new QuantityForm.QuantityModel { Quantity = 0 };
        var cut = Render<QuantityForm>(p => p.Add(x => x.Model, model));

        cut.Find("form").Submit();
        Assert.False(cut.Instance.Submitted);
        Assert.Equal("Select at least 1 unit.", cut.Find("#qty-error").TextContent);
        Assert.Contains("has-error", cut.Find("#qty").ClassList);

        cut.Find("button[aria-label='Increase']").Click();
        Assert.Equal(1, model.Quantity);
        Assert.Empty(cut.FindAll("#qty-error"));
        Assert.DoesNotContain("has-error", cut.Find("#qty").ClassList);

        cut.Find("form").Submit();
        Assert.True(cut.Instance.Submitted);
    }
}
