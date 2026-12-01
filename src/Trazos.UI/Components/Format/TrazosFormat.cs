using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Trazos.UI.Components;

/// <summary>
/// Formats money and numbers the way a culture writes them, so a component and a
/// piece of code show the same text: <c>$ 1.750.905</c> in <c>es-CO</c>.
/// </summary>
/// <remarks>
/// <para>
/// The currency is the one of the argument, then the one of the culture, then
/// <see cref="FallbackCurrency"/>. The digits are the ones of the currency, so
/// <c>COP</c> shows no decimals and <c>USD</c> shows two, unless the caller asks
/// for a fixed number of them.
/// </para>
/// <para>
/// React and Blazor agree on the result: the symbol comes first, the space that
/// follows it is a plain space (Intl uses a non-breaking one) and the number
/// keeps the separators of the culture.
/// </para>
/// </remarks>
public static class TrazosFormat
{
    /// <summary>The currency used when the culture has no currency of its own.</summary>
    public const string FallbackCurrency = "USD";

    /// <summary>The most decimals a number shows when the caller asks for none.</summary>
    private const int DefaultMaximumDecimals = 3;

    /// <summary>The most decimals a number can show.</summary>
    private const int MaximumDecimals = 15;

    /// <summary>
    /// Formats an amount as money: the symbol of the currency, the space the
    /// culture puts between the symbol and the number, and the number with the
    /// digits of the currency.
    /// </summary>
    /// <param name="value">The amount.</param>
    /// <param name="currency">ISO 4217 code, such as <c>COP</c>. Defaults to the currency of the culture.</param>
    /// <param name="culture">The culture that writes the number. Defaults to the current culture.</param>
    /// <param name="decimals">Fixed number of decimals. Defaults to the digits of the currency.</param>
    public static string Money(decimal value, string? currency = null, CultureInfo? culture = null, int? decimals = null)
    {
        var effective = culture ?? CultureInfo.CurrentCulture;
        var currencyExplicit = !string.IsNullOrWhiteSpace(currency);
        var code = ResolveCurrency(currency, effective);
        var digits = decimals ?? CurrencyDigits(code, effective, currencyExplicit);
        var (sign, number) = SplitSign(FormatNumber(value, effective, digits, digits));

        return string.Concat(sign, CurrencySymbol(code, effective, currencyExplicit), Separator(effective), number);
    }

    /// <summary>
    /// Formats a number the way the culture writes it: the group separators, the
    /// decimal comma or point, and the decimals the caller asks for.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <param name="culture">The culture that writes the number. Defaults to the current culture.</param>
    /// <param name="decimals">Fixed number of decimals. Without it the number keeps the ones it needs.</param>
    /// <param name="maximumDecimals">Most decimals to show. Without it a number keeps up to three.</param>
    public static string Number(decimal value, CultureInfo? culture = null, int? decimals = null, int? maximumDecimals = null)
    {
        var effective = culture ?? CultureInfo.CurrentCulture;
        var minimum = Math.Clamp(decimals ?? 0, 0, MaximumDecimals);
        var maximum = Math.Clamp(decimals ?? maximumDecimals ?? DefaultMaximumDecimals, minimum, MaximumDecimals);

        return FormatNumber(value, effective, minimum, maximum);
    }

    /// <summary>The ISO 4217 code of the currency of the culture, such as <c>COP</c>.</summary>
    /// <param name="culture">The culture. Defaults to the current culture.</param>
    public static string CurrencyOf(CultureInfo? culture)
    {
        var effective = culture ?? CultureInfo.CurrentCulture;
        return TryResolveCultureCurrency(effective, out var code) ? code : FallbackCurrency;
    }

    private static bool TryResolveCultureCurrency(CultureInfo culture, out string code)
    {
        if (string.IsNullOrEmpty(culture.Name))
        {
            // The invariant culture has no region of its own.
            code = string.Empty;
            return false;
        }

        var regionCurrency = SafeResolveRegionCurrency(culture.Name);
        if (IsValidCurrencyCode(regionCurrency))
        {
            code = regionCurrency!;
            return true;
        }

        if (!culture.IsNeutralCulture)
        {
            var region = ExtractRegionCode(culture.Name);
            if (region is not null && RegionCurrencies.TryGetValue(region, out var mapped))
            {
                code = mapped;
                return true;
            }
        }

        code = string.Empty;
        return false;
    }

    /// <summary>The number of decimals the currency shows by default.</summary>
    /// <param name="currency">ISO 4217 code, such as <c>COP</c>.</param>
    /// <param name="culture">The culture that writes the number.</param>
    public static int CurrencyDecimals(string? currency, CultureInfo? culture = null)
    {
        var effective = culture ?? CultureInfo.CurrentCulture;
        var currencyExplicit = !string.IsNullOrWhiteSpace(currency);
        var code = ResolveCurrency(currency, effective);

        return CurrencyDigits(code, effective, currencyExplicit);
    }

    private static string FormatNumber(decimal value, CultureInfo culture, int minimum, int maximum)
    {
        var format = "#,##0";
        if (maximum > 0)
        {
            format += "." + new string('#', maximum);
        }

        if (minimum > 0)
        {
            format = "#,##0." + new string('0', minimum);
        }

        return value.ToString(format, culture);
    }

    /// <summary>The minus sign of the culture, moved in front of the symbol.</summary>
    private static (string Sign, string Number) SplitSign(string text)
    {
        var negative = text.StartsWith('-') ? "-" : string.Empty;

        return (negative, text.Length == negative.Length ? text : text[negative.Length..]);
    }

    private static string ResolveCurrency(string? currency, CultureInfo culture) =>
        string.IsNullOrWhiteSpace(currency)
            ? CurrencyOf(culture)
            : currency.Trim().ToUpperInvariant();

    /// <summary>
    /// The space between the symbol and the number: the cultures that write
    /// <c>$ 1.750.905</c> keep it, the ones that write <c>$1,750,905.00</c> do not.
    /// </summary>
    private static string Separator(CultureInfo culture)
    {
        if (culture.NumberFormat.CurrencyPositivePattern == 2)
        {
            return " ";
        }

        // Neutral and invariant cultures keep the runtime pattern without table fallback.
        if (culture.IsNeutralCulture || string.IsNullOrEmpty(culture.Name))
        {
            return string.Empty;
        }

        // In Blazor WebAssembly, CurrencyPositivePattern is unreliable (often 0 even for es-CO).
        // Fall back to the built-in table using the specific culture's currency.
        return CommonCurrencies.TryGetValue(CurrencyOf(culture), out var data) && data.SpaceAfterSymbol
            ? " "
            : string.Empty;
    }

    /// <summary>
    /// The symbol of the currency: the one of the culture when it shows that
    /// currency, the one of the country of the currency otherwise.
    /// </summary>
    private static string CurrencySymbol(string code, CultureInfo culture, bool currencyExplicit)
    {
        if (string.IsNullOrEmpty(culture.Name))
        {
            return IsCultureCurrency(code, culture)
                ? culture.NumberFormat.CurrencySymbol
                : RuntimeCurrencies().TryGetValue(code, out var invRuntime) && HasUsableSymbol(invRuntime.Symbol, code)
                    ? invRuntime.Symbol
                    : CommonCurrencies.TryGetValue(code, out var invCommon) ? invCommon.Symbol : code;
        }

        var trustCulture = IsCultureCurrency(code, culture)
            || (!currencyExplicit && !culture.IsNeutralCulture);

        if (trustCulture && HasUsableSymbol(culture.NumberFormat.CurrencySymbol, code))
        {
            return culture.NumberFormat.CurrencySymbol;
        }

        if (RuntimeCurrencies().TryGetValue(code, out var runtimeData) && HasUsableSymbol(runtimeData.Symbol, code))
        {
            return runtimeData.Symbol;
        }

        if (CommonCurrencies.TryGetValue(code, out var commonData))
        {
            return commonData.Symbol;
        }

        return code;
    }

    /// <summary>The digits of the currency: the ones of the currency, or the ones of the culture.</summary>
    private static int CurrencyDigits(string code, CultureInfo culture, bool currencyExplicit)
    {
        if (string.IsNullOrEmpty(culture.Name))
        {
            return IsCultureCurrency(code, culture)
                ? culture.NumberFormat.CurrencyDecimalDigits
                : RuntimeCurrencies().TryGetValue(code, out var invRuntime)
                    ? invRuntime.Digits
                    : CommonCurrencies.TryGetValue(code, out var invCommon) ? invCommon.Digits : 2;
        }

        if (IsCultureCurrency(code, culture))
        {
            var resolvedByRuntime = IsValidCurrencyCode(SafeResolveRegionCurrency(culture.Name));
            var resolvedByFallback = !resolvedByRuntime && TryResolveCultureCurrency(culture, out _);
            var symbolMissing = !HasUsableSymbol(culture.NumberFormat.CurrencySymbol, code);

            // When RegionInfo fails or the culture only reports the ISO code as its symbol (WASM),
            // prefer CommonCurrencies so stale WASM CurrencyDecimalDigits (e.g. 2 for COP) don't leak.
            return (resolvedByFallback || symbolMissing) && CommonCurrencies.TryGetValue(code, out var cultureCommon)
                ? cultureCommon.Digits
                : culture.NumberFormat.CurrencyDecimalDigits;
        }

        if (!currencyExplicit && !culture.IsNeutralCulture)
        {
            return culture.NumberFormat.CurrencyDecimalDigits;
        }

        if (RuntimeCurrencies().TryGetValue(code, out var runtimeData))
        {
            return runtimeData.Digits;
        }

        return CommonCurrencies.TryGetValue(code, out var commonData) ? commonData.Digits : 2;
    }

    private static bool IsCultureCurrency(string code, CultureInfo culture) =>
        !culture.IsNeutralCulture
        && string.Equals(code, CurrencyOf(culture), StringComparison.OrdinalIgnoreCase);

    private static bool HasUsableSymbol(string? symbol, string code) =>
        !string.IsNullOrWhiteSpace(symbol)
        && symbol != "¤"
        && !string.Equals(symbol.Trim(), code, StringComparison.OrdinalIgnoreCase);

    private static bool IsValidCurrencyCode(string? code) =>
        !string.IsNullOrWhiteSpace(code) && code != "¤" && code.Length == 3;

    private static string? ExtractRegionCode(string cultureName)
    {
        var parts = cultureName.Split('-');
        if (parts.Length < 2)
        {
            return null;
        }

        var last = parts[^1];
        return last.Length == 2 ? last : null;
    }

    private static readonly Func<string, string?> DefaultResolveRegionCurrencyDelegate = DefaultResolveRegionCurrency;
    private static readonly Func<IEnumerable<CultureInfo>> DefaultGetSpecificCulturesDelegate = DefaultGetSpecificCultures;

    internal static Func<string, string?> ResolveRegionCurrency { get; set; } = DefaultResolveRegionCurrencyDelegate;

    internal static Func<IEnumerable<CultureInfo>> GetSpecificCultures { get; set; } = DefaultGetSpecificCulturesDelegate;

    internal static void ResetLookups()
    {
        ResolveRegionCurrency = DefaultResolveRegionCurrencyDelegate;
        GetSpecificCultures = DefaultGetSpecificCulturesDelegate;
    }

    private static string? SafeResolveRegionCurrency(string cultureName)
    {
        try
        {
            return ResolveRegionCurrency(cultureName);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException)
        {
            // The invariant culture, neutral cultures, and stripped WASM globalization lack region data.
            return null;
        }
    }

    private static string? DefaultResolveRegionCurrency(string cultureName) =>
        new RegionInfo(cultureName).ISOCurrencySymbol;

    private static IEnumerable<CultureInfo> DefaultGetSpecificCultures() =>
        CultureInfo.GetCultures(CultureTypes.SpecificCultures);

    private static IReadOnlyDictionary<string, CurrencyData> RuntimeCurrencies() =>
        ReferenceEquals(GetSpecificCultures, DefaultGetSpecificCulturesDelegate)
            ? Currencies.Value
            : BuildRuntimeCurrencies(GetSpecificCultures());

    /// <summary>The symbol and the digits of every currency, read from the cultures of the runtime.</summary>
    private static readonly Lazy<Dictionary<string, CurrencyData>> Currencies =
        new(() => BuildRuntimeCurrencies(DefaultGetSpecificCultures()));

    private static Dictionary<string, CurrencyData> BuildRuntimeCurrencies(IEnumerable<CultureInfo> cultures)
    {
        var map = new Dictionary<string, CurrencyData>(StringComparer.OrdinalIgnoreCase);
        var names = cultures
            .Select(culture => culture.Name)
            .OrderBy(name => name, StringComparer.Ordinal);

        foreach (var name in names)
        {
            var culture = CultureInfo.GetCultureInfo(name);
            var code = SafeResolveRegionCurrency(culture.Name);
            if (!IsValidCurrencyCode(code))
            {
                continue;
            }

            if (!map.ContainsKey(code!))
            {
                map[code!] = new CurrencyData(
                    culture.NumberFormat.CurrencySymbol,
                    culture.NumberFormat.CurrencyDecimalDigits,
                    culture.NumberFormat.CurrencyPositivePattern == 2);
            }
        }

        return map;
    }

    /// <summary>Built-in fallback for common currencies when WASM globalization lookups fail.</summary>
    private static readonly IReadOnlyDictionary<string, CurrencyData> CommonCurrencies =
        new Dictionary<string, CurrencyData>(StringComparer.OrdinalIgnoreCase)
        {
            ["COP"] = new("$", 0, true),
            ["USD"] = new("$", 2, false),
            ["EUR"] = new("€", 2, false),
            ["MXN"] = new("$", 2, false),
            ["ARS"] = new("$", 2, true),
            ["CLP"] = new("$", 0, false),
            ["PEN"] = new("S/", 2, true),
            ["BRL"] = new("R$", 2, true),
            ["GBP"] = new("£", 2, false),
        };

    /// <summary>Fallback region-to-currency map when <see cref="RegionInfo"/> is unavailable in WASM.</summary>
    private static readonly IReadOnlyDictionary<string, string> RegionCurrencies =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["CO"] = "COP",
            ["US"] = "USD",
            ["MX"] = "MXN",
            ["AR"] = "ARS",
            ["CL"] = "CLP",
            ["PE"] = "PEN",
            ["BR"] = "BRL",
            ["GB"] = "GBP",
            ["ES"] = "EUR",
            ["DE"] = "EUR",
            ["FR"] = "EUR",
            ["IT"] = "EUR",
            ["PT"] = "EUR",
            ["NL"] = "EUR",
            ["BE"] = "EUR",
            ["AT"] = "EUR",
            ["IE"] = "EUR",
            ["FI"] = "EUR",
            ["GR"] = "EUR",
        };

    private sealed record CurrencyData(string Symbol, int Digits, bool SpaceAfterSymbol);
}
