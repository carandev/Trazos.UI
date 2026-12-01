using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Trazos.UI.Components;
using Trazos.UI.Extensions;

namespace Trazos.UI.Tests.Display;

[Collection("TrazosFormat")]
public class MoneyTests : BunitContext
{
    private static readonly CultureInfo EsCo = new("es-CO");

    [Fact]
    public void Money_uses_the_symbol_and_the_digits_of_the_culture()
    {
        Assert.Equal("$ 1.750.905", TrazosFormat.Money(1750905m, culture: EsCo));
    }

    [Fact]
    public void A_number_uses_the_separators_of_the_culture()
    {
        Assert.Equal("56,5", TrazosFormat.Number(56.5m, EsCo));
    }

    [Fact]
    public void The_decimals_of_the_caller_win()
    {
        Assert.Equal("4,0000", TrazosFormat.Number(4.0000m, EsCo, decimals: 4));
        Assert.Equal("4", TrazosFormat.Number(4.0000m, EsCo, maximumDecimals: 2));
    }

    [Fact]
    public void The_explicit_currency_and_decimals_win()
    {
        Assert.Equal("$ 1.750.905,00", TrazosFormat.Money(1750905m, "USD", EsCo));
        Assert.Equal("$ 1.750.905,50", TrazosFormat.Money(1750905.5m, "USD", EsCo, decimals: 2));
    }

    [Fact]
    public void Without_a_culture_the_current_culture_is_used()
    {
        var previous = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("en-US");

            Assert.Equal("$1,750,905.00", TrazosFormat.Money(1750905m));
            Assert.Equal("1,750,905.5", TrazosFormat.Number(1750905.5m));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void A_negative_amount_keeps_the_sign_in_front_of_the_symbol()
    {
        Assert.Equal("-$ 1.750.905", TrazosFormat.Money(-1750905m, culture: EsCo));
    }

    [Fact]
    public void The_money_component_shows_the_amount_and_the_value_for_the_machines()
    {
        var cut = Render<Money>(p => p.Add(x => x.Value, 1750905m).Add(x => x.Culture, EsCo));

        var money = cut.Find("data.trazos-money");
        Assert.Equal("$ 1.750.905", money.TextContent);
        Assert.Equal("1750905", money.GetAttribute("value"));
        Assert.DoesNotContain("is-negative", money.ClassList);
    }

    [Fact]
    public void The_money_component_marks_a_negative_amount()
    {
        var cut = Render<Money>(p => p.Add(x => x.Value, -1750905m).Add(x => x.Culture, EsCo));

        Assert.Contains("is-negative", cut.Find("data.trazos-money").ClassList);
    }

    [Fact]
    public void The_money_component_takes_the_culture_and_the_currency_of_the_localization()
    {
        Services.AddSingleton(new TrazosLocalization { Culture = EsCo, Currency = "COP" });

        var cut = Render<Money>(p => p.Add(x => x.Value, 1750905m));

        Assert.Equal("$ 1.750.905", cut.Find("data.trazos-money").TextContent);
    }

    [Fact]
    public void The_money_component_with_AddTrazosUI_spanish_and_wasm_es_CO_renders_peso_symbol_without_decimals()
    {
        var wasmEsCo = (CultureInfo)new CultureInfo("es-CO").Clone();
        wasmEsCo.NumberFormat.CurrencySymbol = "COP";
        wasmEsCo.NumberFormat.CurrencyDecimalDigits = 2;
        wasmEsCo.NumberFormat.CurrencyPositivePattern = 3;

        Services.AddTrazosUI(o =>
        {
            o.Localization = TrazosLocalization.Spanish();
            o.Localization.Culture = wasmEsCo;
            o.Localization.Currency = "COP";
        });

        var cut = Render<Money>(p => p.Add(x => x.Value, 18000m));

        Assert.Equal("$ 18.000", cut.Find("data.trazos-money").TextContent);
    }

    [Fact]
    public void The_number_component_shows_the_number_of_the_culture()
    {
        var cut = Render<NumberDisplay>(p => p.Add(x => x.Value, 56.5m).Add(x => x.Culture, EsCo));

        Assert.Equal("56,5", cut.Find("span.trazos-number").TextContent);
    }

    [Fact]
    public void The_number_component_takes_the_culture_of_the_localization()
    {
        Services.AddSingleton(new TrazosLocalization { Culture = EsCo });

        var cut = Render<NumberDisplay>(p => p.Add(x => x.Value, 56.5m));

        Assert.Equal("56,5", cut.Find("span.trazos-number").TextContent);
    }
}
