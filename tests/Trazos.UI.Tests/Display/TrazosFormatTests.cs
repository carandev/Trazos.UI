using System.Globalization;
using Trazos.UI.Components;

namespace Trazos.UI.Tests.Display;

[CollectionDefinition("TrazosFormat", DisableParallelization = true)]
public class TrazosFormatCollection;

[Collection("TrazosFormat")]
public class TrazosFormatTests
{
    private static CultureInfo WasmEsCo()
    {
        var clone = (CultureInfo)new CultureInfo("es-CO").Clone();
        // In Blazor WebAssembly, CurrencyPositivePattern is not 2 and CurrencyDecimalDigits may default to 2.
        clone.NumberFormat.CurrencyPositivePattern = 0;
        clone.NumberFormat.CurrencyDecimalDigits = 2;
        return clone;
    }

    private static CultureInfo WasmCulture(string name, int positivePattern = 0, string? symbol = null, int? digits = null)
    {
        var clone = (CultureInfo)new CultureInfo(name).Clone();
        clone.NumberFormat.CurrencyPositivePattern = positivePattern;
        if (symbol is not null)
        {
            clone.NumberFormat.CurrencySymbol = symbol;
        }

        if (digits is { } d)
        {
            clone.NumberFormat.CurrencyDecimalDigits = d;
        }

        return clone;
    }

    [Fact]
    public void Wasm_es_CO_with_explicit_COP_formats_symbol_space_and_digits()
    {
        TrazosFormat.ResolveRegionCurrency = _ => null;
        TrazosFormat.GetSpecificCultures = () => [];

        try
        {
            var esCo = WasmEsCo();

            Assert.Equal("$ 1.750.905", TrazosFormat.Money(1750905m, "COP", esCo));
            Assert.Equal("$ 1.750.905,00", TrazosFormat.Money(1750905m, "COP", esCo, decimals: 2));
        }
        finally
        {
            TrazosFormat.ResetLookups();
        }
    }

    [Fact]
    public void Wasm_es_CO_without_currency_code_resolves_COP_and_formats_with_space()
    {
        TrazosFormat.ResolveRegionCurrency = _ => throw new PlatformNotSupportedException("Simulated WASM");
        TrazosFormat.GetSpecificCultures = () => [];

        try
        {
            var esCo = WasmEsCo();

            Assert.Equal("COP", TrazosFormat.CurrencyOf(esCo));
            Assert.Equal("$ 1.750.905", TrazosFormat.Money(1750905m, culture: esCo));
        }
        finally
        {
            TrazosFormat.ResetLookups();
        }
    }

    [Fact]
    public void Wasm_es_CO_with_ISO_currency_symbol_uses_fallback_symbol_space_and_digits()
    {
        TrazosFormat.ResolveRegionCurrency = _ => null;
        TrazosFormat.GetSpecificCultures = () => [];

        try
        {
            var esCo = WasmCulture("es-CO", positivePattern: 3, symbol: "COP", digits: 2);

            Assert.Equal("$ 1.750.905", TrazosFormat.Money(1750905m, "COP", esCo));
            Assert.Equal("$ 1.750.905,00", TrazosFormat.Money(1750905m, "COP", esCo, decimals: 2));
            Assert.Equal("$ 1.750.905", TrazosFormat.Money(1750905m, culture: esCo));

            var esCoLowerSpaced = WasmCulture("es-CO", positivePattern: 3, symbol: " cop ", digits: 2);
            Assert.Equal("$ 1.750.905", TrazosFormat.Money(1750905m, "COP", esCoLowerSpaced));
        }
        finally
        {
            TrazosFormat.ResetLookups();
        }
    }

    [Fact]
    public void Wasm_es_CO_with_RegionInfo_and_ISO_currency_symbol_uses_fallback_symbol_and_digits()
    {
        TrazosFormat.ResolveRegionCurrency = _ => "COP";
        TrazosFormat.GetSpecificCultures = () => [];

        try
        {
            var esCo = WasmCulture("es-CO", positivePattern: 3, symbol: "COP", digits: 2);

            Assert.Equal("$ 1.750.905", TrazosFormat.Money(1750905m, "COP", esCo));
            Assert.Equal("$ 1.750.905,00", TrazosFormat.Money(1750905m, "COP", esCo, decimals: 2));
            Assert.Equal("$ 1.750.905", TrazosFormat.Money(1750905m, culture: esCo));
        }
        finally
        {
            TrazosFormat.ResetLookups();
        }
    }

    [Theory]
    [InlineData("COP", "es-CO", "$ 1.750.905")]
    [InlineData("USD", "en-US", "$1,750,905.00")]
    [InlineData("EUR", "es-ES", "€1.750.905,00")]
    [InlineData("MXN", "es-MX", "$1,750,905.00")]
    [InlineData("ARS", "es-AR", "$ 1.750.905,00")]
    [InlineData("CLP", "es-CL", "$1.750.905")]
    [InlineData("PEN", "es-PE", "S/ 1,750,905.00")]
    [InlineData("BRL", "pt-BR", "R$ 1.750.905,00")]
    [InlineData("GBP", "en-GB", "£1,750,905.00")]
    public void Wasm_common_currencies_format_without_RegionInfo_or_GetCultures(
        string currency,
        string cultureName,
        string expected)
    {
        TrazosFormat.ResolveRegionCurrency = _ => null;
        TrazosFormat.GetSpecificCultures = () => [];

        try
        {
            var culture = WasmCulture(cultureName, positivePattern: 0, symbol: "¤", digits: 2);

            Assert.Equal(expected, TrazosFormat.Money(1750905m, currency, culture));
        }
        finally
        {
            TrazosFormat.ResetLookups();
        }
    }

    [Fact]
    public void Wasm_unknown_culture_without_currency_trusts_culture_symbol()
    {
        TrazosFormat.ResolveRegionCurrency = _ => null;
        TrazosFormat.GetSpecificCultures = () => [];

        try
        {
            var culture = WasmCulture("ja-JP", positivePattern: 0, symbol: "¥", digits: 0);

            Assert.Equal("¥1,750,905", TrazosFormat.Money(1750905m, culture: culture));
        }
        finally
        {
            TrazosFormat.ResetLookups();
        }
    }

    [Fact]
    public void Neutral_culture_keeps_runtime_currency_and_formatting()
    {
        var es = new CultureInfo("es");

        Assert.Equal(new RegionInfo("es").ISOCurrencySymbol, TrazosFormat.CurrencyOf(es));
        Assert.Equal("€1.750.905,00", TrazosFormat.Money(1750905m, culture: es));
        Assert.Equal("$1.750.905", TrazosFormat.Money(1750905m, "COP", es));
    }

    [Fact]
    public void Invariant_culture_keeps_runtime_symbol_and_separator()
    {
        Assert.Equal("¤1,750,905.00", TrazosFormat.Money(1750905m, culture: CultureInfo.InvariantCulture));
        Assert.Equal("$1,750,905", TrazosFormat.Money(1750905m, "COP", CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Cloned_en_US_with_ISO_currency_symbol_resolves_runtime_symbol_or_falls_back_to_code()
    {
        var unknown = (CultureInfo)new CultureInfo("en-US").Clone();
        unknown.NumberFormat.CurrencySymbol = "XYZ";
        Assert.Equal("XYZ1,750,905.00", TrazosFormat.Money(1750905m, "XYZ", unknown));

        var czech = (CultureInfo)new CultureInfo("en-US").Clone();
        czech.NumberFormat.CurrencySymbol = "CZK";
        Assert.Equal("Kč1,750,905.00", TrazosFormat.Money(1750905m, "CZK", czech));
    }
}
