import type { ComponentPropsWithRef } from 'react';
import { cx } from '../../internal/cx';
import { useTrazosLocalization } from '../../localization';
import { formatNumber } from './format';
import './Format.css';

export interface NumberDisplayProps extends ComponentPropsWithRef<'span'> {
  /** The number to show. */
  value: number;
  /**
   * BCP 47 locale used to write the number, such as `es-CO`. Defaults to the
   * locale of the provider.
   */
  locale?: string;
  /** Fixed number of decimals. Without it the number keeps the ones it needs. */
  decimals?: number;
  /** Most decimals to show. Without it a number keeps up to three. */
  maximumDecimals?: number;
}

/**
 * A number written the way the culture of the app writes it: `56,5` in `es-CO`.
 */
export function NumberDisplay({
  value,
  locale: localeProp,
  decimals,
  maximumDecimals,
  className,
  ...rest
}: NumberDisplayProps) {
  const { locale: providerLocale } = useTrazosLocalization();
  const text = formatNumber(value, { locale: localeProp ?? providerLocale, decimals, maximumDecimals });

  return (
    <span {...rest} className={cx('trazos-number', className)}>
      {text}
    </span>
  );
}
