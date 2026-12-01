import { useContext } from 'react';
import type { ComponentPropsWithRef, ReactNode } from 'react';
import { cx } from '../../internal/cx';
import { DataTableStackedContext } from './sortContext';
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
  /**
   * Explicit column label shown in stacked mode (`data-label`).
   * Overrides the label derived from `DataTable`'s `tableHeader`.
   */
  label?: string;
  children?: ReactNode;
}

const alignClass: Record<TableAlign, string | undefined> = {
  start: undefined,
  center: 'trazos-cell-center',
  end: 'trazos-cell-end',
};

/** A cell of a `DataTable` row, with the alignment of its column. */
export function TableCell({ align = 'start', numeric = false, label, className, children, ...rest }: TableCellProps) {
  const isStacked = useContext(DataTableStackedContext);

  return (
    <td
      data-label={isStacked && label ? label : undefined}
      role={isStacked ? 'cell' : undefined}
      {...rest}
      className={cx(alignClass[align], numeric && 'trazos-cell-numeric', className)}
    >
      {children}
    </td>
  );
}
