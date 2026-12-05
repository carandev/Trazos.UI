using System;
using System.Globalization;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Trazos.UI.Components;
using Trazos.UI.Extensions;

namespace Trazos.UI.Tests.Forms;

public class NumberInputCultureTests : BunitContext
{
    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");
    private static readonly CultureInfo UnitedStates = CultureInfo.GetCultureInfo("en-US");

    /// <summary>Registers the localization with a culture, the way an app does.</summary>
    private void UseCulture(CultureInfo culture)
    {
        var localization = TrazosLocalization.Default();
        localization.Culture = culture;
        Services.AddTrazosUI(o => o.Localization = localization);
    }

    [Fact]
    public async Task The_culture_of_the_localization_reads_the_comma_decimal()
    {
        UseCulture(Colombia);

        decimal value = 0;
        var cut = Render<NumberInput<decimal>>(p => p.Add(x => x.ValueChanged, (decimal v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "7,5" });

        Assert.Equal(7.5m, value);
    }

    [Fact]
    public async Task The_culture_parameter_wins_over_the_culture_of_the_localization()
    {
        UseCulture(Colombia);

        decimal value = 0;
        var cut = Render<NumberInput<decimal>>(p => p
            .Add(x => x.Culture, UnitedStates)
            .Add(x => x.ValueChanged, (decimal v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "7.5" });

        Assert.Equal(7.5m, value);
    }

    [Fact]
    public void Without_a_culture_the_field_keeps_the_current_culture()
    {
        var cut = Render<NumberInput<decimal>>(p => p.Add(x => x.Value, 7.5m));

        var expected = 7.5m.ToString("#,0.############", CultureInfo.CurrentCulture);
        Assert.Equal(expected, cut.Find("input").GetAttribute("value"));
    }

    [Fact]
    public async Task Without_a_culture_the_field_reads_the_number_with_the_current_culture()
    {
        decimal value = 0;
        var cut = Render<NumberInput<decimal>>(p => p.Add(x => x.ValueChanged, (decimal v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "7.5" });

        Assert.True(decimal.TryParse("7.5", NumberStyles.Number, CultureInfo.CurrentCulture, out var expected));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("7.5", 7.5)]
    [InlineData("7.25", 7.25)]
    [InlineData("1.5", 1.5)]
    [InlineData("-7.5", -7.5)]
    [InlineData("1.500", 1500)]
    [InlineData("1.500.000", 1500000)]
    [InlineData("1.500,25", 1500.25)]
    public async Task In_es_CO_a_single_dot_with_one_or_two_trailing_digits_is_decimal_and_three_digit_groups_are_thousands(
        string typed, double expectedDouble)
    {
        var expected = (decimal)expectedDouble;
        decimal value = 0;
        var cut = Render<NumberInput<decimal>>(p => p
            .Add(x => x.Culture, Colombia)
            .Add(x => x.ValueChanged, (decimal v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = typed });

        Assert.Equal(expected, value);
    }

    [Fact]
    public async Task In_es_CO_currency_and_percent_modes_respect_dot_decimal_and_thousand_groups()
    {
        decimal currency = 0;
        var currencyCut = Render<NumberInput<decimal>>(p => p
            .Add(x => x.Mode, NumberInputMode.Currency)
            .Add(x => x.Decimals, 2)
            .Add(x => x.Culture, Colombia)
            .Add(x => x.ValueChanged, (decimal v) => currency = v));

        await currencyCut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "$ 7.5" });
        Assert.Equal(7.5m, currency);

        await currencyCut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "$ 1.500" });
        Assert.Equal(1500m, currency);

        decimal percent = 0;
        var percentCut = Render<NumberInput<decimal>>(p => p
            .Add(x => x.Mode, NumberInputMode.Percent)
            .Add(x => x.Culture, Colombia)
            .Add(x => x.ValueChanged, (decimal v) => percent = v));

        await percentCut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "7.5 %" });
        Assert.Equal(0.075m, percent);
    }

    [Fact]
    public async Task In_es_CO_an_integer_field_rejects_dot_decimal_and_accepts_thousands()
    {
        var value = 10;
        var changes = 0;
        var cut = Render<NumberInput<int>>(p => p
            .Add(x => x.Id, "qty")
            .Add(x => x.Culture, Colombia)
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, (int v) => { value = v; changes++; }));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "7.5" });

        Assert.Equal(0, changes);
        Assert.Equal(10, value);
        Assert.Equal("true", cut.Find("input").GetAttribute("aria-invalid"));
        Assert.Equal("Enter a valid number.", cut.Find("#qty-error").TextContent);

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "1.500" });

        Assert.Equal(1500, value);
        Assert.Null(cut.Find("input").GetAttribute("aria-invalid"));
        Assert.Empty(cut.FindAll("#qty-error"));
    }

    [Fact]
    public async Task Unparseable_text_sets_aria_invalid_localized_message_and_recovers_on_valid_input()
    {
        var localization = TrazosLocalization.Spanish();
        localization.Culture = Colombia;
        Services.AddTrazosUI(o => o.Localization = localization);

        decimal value = 5m;
        var changes = 0;
        var cut = Render<NumberInput<decimal>>(p => p
            .Add(x => x.Id, "amount")
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, (decimal v) => { value = v; changes++; }));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "abc" });

        Assert.Equal(0, changes);
        Assert.Equal(5m, value);
        Assert.Equal("true", cut.Find("input").GetAttribute("aria-invalid"));
        Assert.Equal("Ingresa un número válido.", cut.Find("#amount-error").TextContent);

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "7.5" });

        Assert.Equal(7.5m, value);
        Assert.Null(cut.Find("input").GetAttribute("aria-invalid"));
        Assert.Empty(cut.FindAll("#amount-error"));
    }

    private sealed class OrderModel
    {
        public int Quantity { get; set; } = 1;
    }

    [Fact]
    public async Task Invalid_number_in_TrazosForm_blocks_submit_until_valid_number_is_entered()
    {
        var model = new OrderModel();
        var validSubmits = 0;
        var invalidSubmits = 0;

        RenderFragment<EditContext> content = _ => builder =>
        {
            builder.OpenComponent<NumberInput<int>>(0);
            builder.AddAttribute(1, "Id", "qty");
            builder.AddAttribute(2, "Culture", Colombia);
            builder.AddAttribute(3, "Value", model.Quantity);
            builder.AddAttribute(4, "ValueChanged", EventCallback.Factory.Create<int>(model, v => model.Quantity = v));
            builder.AddAttribute(5, "ValueExpression", (Expression<Func<int>>)(() => model.Quantity));
            builder.CloseComponent();
        };

        var cut = Render<TrazosForm>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.OnValidSubmit, (EditContext _) => validSubmits++)
            .Add(x => x.OnInvalidSubmit, (EditContext _) => invalidSubmits++)
            .Add(x => x.ChildContent, content));

        await cut.Find("#qty").ChangeAsync(new ChangeEventArgs { Value = "7.5" });
        cut.Find("form").Submit();

        Assert.Equal(0, validSubmits);
        Assert.Equal(1, invalidSubmits);
        Assert.Equal("true", cut.Find("#qty").GetAttribute("aria-invalid"));
        Assert.Equal("Enter a valid number.", cut.Find("#qty-error").TextContent);

        await cut.Find("#qty").ChangeAsync(new ChangeEventArgs { Value = "1.500" });
        cut.Find("form").Submit();

        Assert.Equal(1, validSubmits);
        Assert.Equal(1500, model.Quantity);
        Assert.Empty(cut.FindAll("#qty-error"));
    }
}
