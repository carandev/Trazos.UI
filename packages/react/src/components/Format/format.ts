/**
 * Formats money and numbers the way a culture writes them, so a component and a
 * piece of code show the same text: `$ 1.750.905` in `es-CO`.
 *
 * React and Blazor agree on the result: the symbol comes first, the space that
 * follows it is a plain space (Intl uses a non-breaking one) and the number
 * keeps the separators of the culture.
 */

/** The currency used when the app configures none: Intl always needs one. */
export const FALLBACK_CURRENCY = 'USD';

/** The most decimals a number shows when the caller asks for none. */
const DEFAULT_MAXIMUM_DECIMALS = 3;

/** The most decimals a number can show. */
const MAXIMUM_DECIMALS = 15;

export interface FormatMoneyOptions {
  /** ISO 4217 code, such as `COP`. Defaults to `USD`. */
  currency?: string;
  /** BCP 47 locale, such as `es-CO`. Defaults to the locale of the runtime. */
  locale?: string;
  /** Fixed number of decimals. Defaults to the digits of the currency. */
  decimals?: number;
}

export interface FormatNumberOptions {
  /** BCP 47 locale, such as `es-CO`. Defaults to the locale of the runtime. */
  locale?: string;
  /** Fixed number of decimals. Without it the number keeps the ones it needs. */
  decimals?: number;
  /** Most decimals to show. Without it a number keeps up to three. */
  maximumDecimals?: number;
}

/**
 * Formats an amount as money: the symbol of the currency, the space the culture
 * puts between the symbol and the number, and the number with the digits of the
 * currency.
 */
export function formatMoney(value: number, options: FormatMoneyOptions = {}): string {
  const { currency = FALLBACK_CURRENCY, locale, decimals } = options;
  const digits = decimals ?? currencyDecimals(locale, currency);
  const text = new Intl.NumberFormat(locale, {
    minimumFractionDigits: digits,
    maximumFractionDigits: digits,
  }).format(value);
  const { sign, number } = splitSign(text);
  const { symbol, separator } = currencyParts(locale, currency);

  return `${sign}${symbol}${separator}${number}`;
}

/**
 * Formats a number the way the culture writes it: the group separators, the
 * decimal comma or point, and the decimals the caller asks for.
 */
export function formatNumber(value: number, options: FormatNumberOptions = {}): string {
  const { locale, decimals, maximumDecimals } = options;
  const minimum = clamp(decimals ?? 0, 0, MAXIMUM_DECIMALS);
  const maximum = clamp(decimals ?? maximumDecimals ?? DEFAULT_MAXIMUM_DECIMALS, minimum, MAXIMUM_DECIMALS);

  return new Intl.NumberFormat(locale, {
    minimumFractionDigits: minimum,
    maximumFractionDigits: maximum,
  }).format(value);
}

/** The number of decimals the currency shows by default. */
export function currencyDecimals(locale: string | undefined, currency: string): number {
  try {
    return new Intl.NumberFormat(locale, { style: 'currency', currency }).resolvedOptions().maximumFractionDigits ?? 2;
  } catch {
    // An unknown code has no digits of its own: two, like most currencies.
    return 2;
  }
}

/** The symbol of the currency and the space that follows it. */
function currencyParts(locale: string | undefined, currency: string): { symbol: string; separator: string } {
  let parts: Intl.NumberFormatPart[];

  try {
    parts = new Intl.NumberFormat(locale, {
      style: 'currency',
      currency,
      currencyDisplay: 'narrowSymbol',
    }).formatToParts(0);
  } catch {
    // An unknown code has no symbol of its own: the code is the symbol.
    return { symbol: currency, separator: ' ' };
  }

  const index = parts.findIndex((part) => part.type === 'currency');
  const symbol = index >= 0 ? (parts[index]?.value ?? currency) : currency;
  const literal = index >= 0 && parts[index + 1]?.type === 'literal' ? (parts[index + 1]?.value ?? '') : '';
  // Intl separates the symbol with a non-breaking space; the library uses a plain one.
  const separator = /\s/.test(literal) ? ' ' : '';

  return { symbol, separator };
}

/** The minus sign of the culture, moved in front of the symbol. */
function splitSign(text: string): { sign: string; number: string } {
  if (text.startsWith('-') || text.startsWith('−')) {
    return { sign: '-', number: text.slice(1) };
  }

  return { sign: '', number: text };
}

function clamp(value: number, minimum: number, maximum: number): number {
  return Math.min(Math.max(value, minimum), maximum);
}
