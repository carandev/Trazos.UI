import type { ComponentPropsWithRef } from 'react';
import { cx } from '../../internal/cx';
import './Stack.css';

/** Steps of the `--trazos-space-*` spacing scale: 0, 0.25, 0.5, 1, 1.5 and 2rem. */
export type SpaceSize = 'none' | 'xs' | 'sm' | 'md' | 'lg' | 'xl';

export interface StackProps extends ComponentPropsWithRef<'div'> {
  direction?: 'vertical' | 'horizontal';
  /** Space between children. */
  gap?: SpaceSize;
  /** Alignment across the direction. */
  align?: 'stretch' | 'start' | 'center' | 'end' | 'baseline';
  /** Distribution along the direction. */
  justify?: 'start' | 'center' | 'end' | 'between';
  /** Lets the children continue on a new line when they do not fit. */
  wrap?: boolean;
  /** Turns a horizontal stack into a vertical one on phones (below 640px). */
  stackOnMobile?: boolean;
}

/** Lays its children in a column or a row with a consistent space between them. */
export function Stack({
  direction = 'vertical',
  gap = 'md',
  align = 'stretch',
  justify = 'start',
  wrap = false,
  stackOnMobile = false,
  className,
  ...rest
}: StackProps) {
  const layout = direction === 'horizontal' && stackOnMobile ? 'responsive' : direction;
  return (
    <div
      {...rest}
      className={cx(
        'trazos-stack',
        `trazos-stack-${layout}`,
        `trazos-stack-gap-${gap}`,
        `trazos-stack-align-${align}`,
        `trazos-stack-justify-${justify}`,
        wrap && 'trazos-stack-wrap',
        className,
      )}
    />
  );
}
