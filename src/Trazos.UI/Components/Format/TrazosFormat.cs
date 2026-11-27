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
        var code = ResolveCurrency(currency, effective);
        var digits = decimals ?? CurrencyDigits(code, effective);
        var (sign, number) = SplitSign(FormatNumber(value, effective, digits, digits));

        return string.Concat(sign, CurrencySymbol(code, effective), Separator(effective), number);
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

        try
        {
            return new RegionInfo(effective.Name).ISOCurrencySymbol;
        }
        catch (ArgumentException)
        {
            // The invariant culture and the neutral ones have no region of their own.
            return FallbackCurrency;
        }
    }

    /// <summary>The number of decimals the currency shows by default.</summary>
    /// <param name="currency">ISO 4217 code, such as <c>COP</c>.</param>
    /// <param name="culture">The culture that writes the number.</param>
    public static int CurrencyDecimals(string? currency, CultureInfo? culture = null)
    {
        var effective = culture ?? CultureInfo.CurrentCulture;
        var code = ResolveCurrency(currency, effective);

        return CurrencyDigits(code, effective);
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
    private static string Separator(CultureInfo culture) =>
        culture.NumberFormat.CurrencyPositivePattern == 2 ? " " : string.Empty;

    /// <summary>
    /// The symbol of the currency: the one of the culture when it shows that
    /// currency, the one of the country of the currency otherwise.
    /// </summary>
    private static string CurrencySymbol(string code, CultureInfo culture) =>
        IsCultureCurrency(code, culture)
            ? culture.NumberFormat.CurrencySymbol
            : Currencies.Value.TryGetValue(code, out var data) ? data.Symbol : code;

    /// <summary>The digits of the currency: the ones of the culture, or the ones of the currency.</summary>
    private static int CurrencyDigits(string code, CultureInfo culture) =>
        IsCultureCurrency(code, culture)
            ? culture.NumberFormat.CurrencyDecimalDigits
            : Currencies.Value.TryGetValue(code, out var data) ? data.Digits : 2;

    private static bool IsCultureCurrency(string code, CultureInfo culture) =>
        !culture.IsNeutralCulture
        && string.Equals(code, CurrencyOf(culture), StringComparison.OrdinalIgnoreCase);

    /// <summary>The symbol and the digits of every currency, read from the cultures of the runtime.</summary>
    private static readonly Lazy<Dictionary<string, CurrencyData>> Currencies = new(() =>
    {
        var map = new Dictionary<string, CurrencyData>(StringComparer.OrdinalIgnoreCase);
        var names = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
            .Select(culture => culture.Name)
            .OrderBy(name => name, StringComparer.Ordinal);

        foreach (var name in names)
        {
            var culture = CultureInfo.GetCultureInfo(name);
            string code;

            try
            {
                code = new RegionInfo(culture.Name).ISOCurrencySymbol;
            }
            catch (ArgumentException)
            {
                continue;
            }

            if (!map.ContainsKey(code))
            {
                map[code] = new CurrencyData(
                    culture.NumberFormat.CurrencySymbol,
                    culture.NumberFormat.CurrencyDecimalDigits);
            }
        }

        return map;
    });

    private sealed record CurrencyData(string Symbol, int Digits);
}
