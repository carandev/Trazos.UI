import type { ComponentPropsWithRef } from 'react';
import { cx } from '../../internal/cx';
import type { SpaceSize } from '../Stack';
import './Grid.css';

const clamp = (value: number) => Math.min(12, Math.max(1, Math.trunc(value)));

export interface GridProps extends ComponentPropsWithRef<'div'> {
  /** Columns on every screen, or on phones when `columnsSm` or `columnsLg` is set. 1 to 12. */
  columns?: number;
  /** Columns from 640px. Defaults to `columns`. */
  columnsSm?: number;
  /** Columns from 1024px. Defaults to `columnsSm`. */
  columnsLg?: number;
  /**
   * Minimum width of an item, as a CSS length such as `'16rem'`. When set, the grid fits as many
   * equal columns as the space allows and ignores the column counts.
   */
  minItemWidth?: string;
  /** Space between items. */
  gap?: SpaceSize;
}

/** Grid of equal columns that can change with the screen width. */
export function Grid({
  columns = 1,
  columnsSm = columns,
  columnsLg = columnsSm,
  minItemWidth,
  gap = 'md',
  className,
  style,
  ...rest
}: GridProps) {
  // Every value is always written, so a nested grid never inherits the ones of its parent.
  const vars = minItemWidth
    ? { '--trazos-grid-min': minItemWidth }
    : {
        '--trazos-grid-cols': clamp(columns),
        '--trazos-grid-cols-sm': clamp(columnsSm),
        '--trazos-grid-cols-lg': clamp(columnsLg),
      };
  return (
    <div
      {...rest}
      className={cx('trazos-grid', minItemWidth && 'trazos-grid-auto', `trazos-grid-gap-${gap}`, className)}
      style={{ ...vars, ...style }}
    />
  );
}

export interface GridItemProps extends ComponentPropsWithRef<'div'> {
  /** Columns the item takes on every screen, or on phones when `spanSm` or `spanLg` is set. Keep it within the columns of the grid. */
  span?: number;
  /** Columns the item takes from 640px. Defaults to `span`. */
  spanSm?: number;
  /** Columns the item takes from 1024px. Defaults to `spanSm`. */
  spanLg?: number;
}

/** A child of `Grid` that takes more than one column. Other children do not need it. */
export function GridItem({ span = 1, spanSm = span, spanLg = spanSm, className, style, ...rest }: GridItemProps) {
  const vars = {
    '--trazos-grid-span': clamp(span),
    '--trazos-grid-span-sm': clamp(spanSm),
    '--trazos-grid-span-lg': clamp(spanLg),
  };
  return <div {...rest} className={cx('trazos-grid-item', className)} style={{ ...vars, ...style }} />;
}
