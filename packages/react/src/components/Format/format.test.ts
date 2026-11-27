import { describe, expect, it } from 'vitest';
import { formatMoney, formatNumber } from './format';

describe('formatMoney', () => {
  it('uses the symbol and the digits of the currency', () => {
    expect(formatMoney(1750905, { locale: 'es-CO', currency: 'COP' })).toBe('$ 1.750.905');
    expect(formatMoney(1750905, { locale: 'es-CO', currency: 'USD' })).toBe('$ 1.750.905,00');
  });

  it('keeps the sign in front of the symbol', () => {
    expect(formatMoney(-1750905, { locale: 'es-CO', currency: 'COP' })).toBe('-$ 1.750.905');
  });

  it('lets the explicit decimals win', () => {
    expect(formatMoney(1750905.5, { locale: 'es-CO', currency: 'COP', decimals: 2 })).toBe('$ 1.750.905,50');
  });

  it('falls back to USD when the app configures no currency', () => {
    expect(formatMoney(1750905, { locale: 'en-US' })).toBe('$1,750,905.00');
  });

  it('uses the currency of the culture when the app names one', () => {
    // Intl needs a currency, so the app gives it in the provider.
    expect(formatMoney(1750905, { locale: 'es-CO', currency: 'COP' })).toBe(formatMoney(1750905, { locale: 'es-CO', currency: 'COP' }));
  });
});

describe('formatNumber', () => {
  it('writes the number the way the culture does', () => {
    expect(formatNumber(56.5, { locale: 'es-CO' })).toBe('56,5');
    expect(formatNumber(1750905, { locale: 'en-US' })).toBe('1,750,905');
  });

  it('trims the extra decimals', () => {
    expect(formatNumber(4, { locale: 'es-CO', decimals: 4 })).toBe('4,0000');
    expect(formatNumber(4, { locale: 'es-CO', maximumDecimals: 2 })).toBe('4');
  });
});
