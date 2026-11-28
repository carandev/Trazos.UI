import type { ComponentPropsWithRef, ReactNode } from 'react';
import { cx } from '../../internal/cx';
import type { TableAlign } from './sortContext';
import './TableCell.css';

export interface TableCellProps extends Omit<ComponentPropsWithRef<'td'>, 'align'> {
  /** Alignment of the cell. */
  align?: TableAlign;
  /**
   * Right-aligns the cell and uses tabular figures, for amounts. The header of
   * the column uses the same flag, with `SortHeader`.
   */
  numeric?: boolean;
  children?: ReactNode;
}

const alignClass: Record<TableAlign, string | undefined> = {
  start: undefined,
  center: 'trazos-cell-center',
  end: 'trazos-cell-end',
};

/** A cell of a `DataTable` row, with the alignment of its column. */
export function TableCell({ align = 'start', numeric = false, className, children, ...rest }: TableCellProps) {
  return (
    <td {...rest} className={cx(alignClass[align], numeric && 'trazos-cell-numeric', className)}>
      {children}
    </td>
  );
}
