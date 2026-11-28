import type { ComponentPropsWithRef } from 'react';
import { cx } from '../../internal/cx';
import { useTrazosLocalization } from '../../localization';
import { FALLBACK_CURRENCY, formatMoney } from './format';
import './Format.css';

export interface MoneyProps extends ComponentPropsWithRef<'data'> {
  /** The amount to show. */
  value: number;
  /**
   * ISO 4217 code of the currency, such as `COP`. Defaults to the currency of
   * the provider and then to `USD`.
   */
  currency?: string;
  /**
   * BCP 47 locale used to write the number, such as `es-CO`. Defaults to the
   * locale of the provider.
   */
  locale?: string;
  /** Fixed number of decimals. Defaults to the digits of the currency. */
  decimals?: number;
}

/**
 * An amount written the way the culture of the app writes it: `$ 1.750.905` in
 * `es-CO`. The value attribute keeps the plain number for the machines that
 * read it.
 */
export function Money({ value, currency, locale: localeProp, decimals, className, ...rest }: MoneyProps) {
  const { locale: providerLocale, currency: providerCurrency } = useTrazosLocalization();
  const locale = localeProp ?? providerLocale;
  const code = currency ?? providerCurrency ?? FALLBACK_CURRENCY;
  const text = formatMoney(value, { currency: code, locale, decimals });

  return (
    <data {...rest} className={cx('trazos-money', value < 0 && 'trazos-money-negative', className)} value={String(value)}>
      {text}
    </data>
  );
}
