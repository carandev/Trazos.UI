import { Children, Fragment, cloneElement, isValidElement, useMemo, useState } from 'react';
import type { ComponentPropsWithRef, Key, KeyboardEvent, MouseEvent, ReactNode } from 'react';
import { cx } from '../../internal/cx';
import { useTrazosLocalization } from '../../localization';
import { useTrazosOptions } from '../../options';
import { Skeleton } from '../Skeleton';
import { VisuallyHidden } from '../VisuallyHidden';
import { SortHeader } from './SortHeader';
import { TableCell } from './TableCell';
import { DataTableSortContext, DataTableStackedContext } from './sortContext';
import type { DataTableSortContextValue, TableSort, TableStackedMode } from './sortContext';
import './DataTable.css';

/** Consecutive rows of a `DataTable` that share the same key. */
export interface DataTableGroup<T> {
  /** The value returned by `groupBy` for these rows. */
  key: unknown;
  /** The rows of the group, in their order. */
  items: readonly T[];
}

export interface DataTableProps<T> extends ComponentPropsWithRef<'div'> {
  items?: readonly T[] | null;
  /** Header cells (`<th>` or `SortHeader` elements) rendered inside the `<thead>` row. */
  tableHeader?: ReactNode;
  /** Cells (`<td>` elements) for one row. */
  rowTemplate: (item: T) => ReactNode;
  /** Buttons for each row, in a last column. Clicks and keys there do not call `onRowClick`. */
  rowActions?: (item: T) => ReactNode;
  /** Screen-reader name of the row actions column. */
  actionsLabel?: string;
  /**
   * Keeps the last column (the row actions) visible while the table scrolls
   * sideways. Off by default.
   */
  stickyLastColumn?: boolean;
  /**
   * Turns each row into a card of label/value pairs for narrow containers and
   * phones. Defaults to the `tableStacked` of `TrazosOptionsProvider`, which
   * defaults to `'never'`.
   */
  stacked?: TableStackedMode;
  /** Footer cells (`<td>` elements), such as a totals row, rendered inside the `<tfoot>` row. */
  tableFooter?: ReactNode;
  /** Footer rows (`<tr>` elements), such as multiple totals rows, rendered inside `<tfoot>`. */
  tableFooterRows?: ReactNode;
  /** Content above the table, such as a search box or filters. */
  toolbar?: ReactNode;
  /** Content below the table, normally a `Pagination`. */
  pagination?: ReactNode;
  /** Current sort (controlled). The table does not sort `items`; the app does, so server-side sorting works too. */
  sort?: TableSort | null;
  /** Initial sort when uncontrolled. */
  defaultSort?: TableSort | null;
  /** Called when a `SortHeader` is clicked: a new column sorts ascending, the same column flips. */
  onSortChange?: (sort: TableSort) => void;
  /** Accessible name of the `<table>`. */
  ariaLabel?: string;
  /** Replaces the default empty message. */
  emptyContent?: ReactNode;
  emptyMessage?: string;
  loading?: boolean;
  /** Number of skeleton rows shown while loading. */
  loadingRows?: number;
  /** Makes rows interactive (pointer cursor, focusable, Enter/Space activate). */
  onRowClick?: (item: T) => void;
  /** Accessible name for each interactive row, e.g. `(item) => `Ver detalle de ${item.name}``. */
  rowAriaLabel?: (item: T) => string;
  /**
   * Key of each row's group, such as its date. A header row goes before every run of consecutive
   * rows with the same key. The table does not reorder `items`: sort them by this key first.
   */
  groupBy?: (item: T) => unknown;
  /** Content of each group header. Without it the header shows the key. Needs `groupBy`. */
  groupHeaderTemplate?: (group: DataTableGroup<T>) => ReactNode;
  /** Row key; defaults to the row index. */
  getRowKey?: (item: T, index: number) => Key;
}

const stackedClassMap: Record<TableStackedMode, string | undefined> = {
  never: undefined,
  always: 'trazos-table-stacked trazos-table-stacked-always',
  'below-breakpoint': 'trazos-table-stacked trazos-table-stacked-breakpoint',
  auto: 'trazos-table-stacked trazos-table-stacked-auto',
};

function extractTextContent(node: ReactNode): string {
  if (node == null || typeof node === 'boolean') return '';
  if (typeof node === 'string' || typeof node === 'number') return String(node);
  if (Array.isArray(node)) return node.map(extractTextContent).join('');
  if (isValidElement<{ children?: ReactNode }>(node)) {
    return extractTextContent(node.props.children);
  }
  return '';
}

function extractHeaderLabels(header: ReactNode): (string | undefined)[] {
  const labels: (string | undefined)[] = [];
  const walk = (node: ReactNode) => {
    for (const child of Children.toArray(node)) {
      if (!isValidElement<{ children?: ReactNode; colSpan?: number }>(child)) continue;
      if (child.type === Fragment) {
        walk(child.props.children);
      } else if (child.type === 'th' || child.type === SortHeader) {
        const text = extractTextContent(child.props.children).trim();
        const span = child.props.colSpan && child.props.colSpan > 1 ? child.props.colSpan : 1;
        labels.push(text.length > 0 ? text : undefined);
        for (let s = 1; s < span; s++) {
          labels.push(undefined);
        }
      }
    }
  };
  walk(header);
  return labels;
}

function hasSortHeader(header: ReactNode): boolean {
  for (const child of Children.toArray(header)) {
    if (!isValidElement<{ children?: ReactNode; className?: string }>(child)) continue;
    if (child.type === SortHeader) return true;
    if (
      typeof child.props.className === 'string' &&
      child.props.className.split(/\s+/).includes('trazos-sort-header')
    ) {
      return true;
    }
    if (child.props.children != null && hasSortHeader(child.props.children)) {
      return true;
    }
  }
  return false;
}

type CellElementProps = {
  children?: ReactNode;
  role?: string;
  colSpan?: number;
  label?: string;
  'data-label'?: string;
};

function decorateStackedNodes(
  nodes: ReactNode,
  labels: readonly (string | undefined)[],
  injectDataLabel: boolean,
): ReactNode {
  let col = 0;

  const mapNode = (node: ReactNode): ReactNode =>
    Children.map(node, (child) => {
      if (!isValidElement<CellElementProps>(child)) return child;

      if (child.type === Fragment) {
        return cloneElement(child, undefined, mapNode(child.props.children));
      }

      if (child.type === 'tr') {
        const extra: Partial<CellElementProps> = {};
        if (child.props.role == null) extra.role = 'row';
        return cloneElement(child, extra, decorateStackedNodes(child.props.children, labels, injectDataLabel));
      }

      if (child.type === 'th') {
        if (child.props.role != null) return child;
        return cloneElement(child, { role: 'columnheader' });
      }

      if (child.type === 'td' || child.type === TableCell) {
        const extra: Partial<CellElementProps> = {};
        if (child.type === 'td' && child.props.role == null) {
          extra.role = 'cell';
        }
        const label = labels[col];
        if (
          injectDataLabel &&
          child.props['data-label'] == null &&
          child.props.label == null &&
          label != null
        ) {
          extra['data-label'] = label;
        }
        col += child.props.colSpan && child.props.colSpan > 1 ? child.props.colSpan : 1;
        return Object.keys(extra).length > 0 ? cloneElement(child, extra) : child;
      }

      return child;
    });

  return mapNode(nodes);
}

/** True when the event started inside this row's actions cell. */
function fromActions(event: MouseEvent<HTMLTableRowElement> | KeyboardEvent<HTMLTableRowElement>): boolean {
  if (!(event.target instanceof Element)) return false;
  const cell = event.target.closest('.trazos-table-actions');
  return cell !== null && event.currentTarget.contains(cell);
}

/** The groups of consecutive rows with the same key, by the index of their first row. */
function groupStarts<T>(items: readonly T[], groupBy: (item: T) => unknown): Map<number, DataTableGroup<T>> {
  const keys = items.map(groupBy);
  const starts = keys.flatMap((key, i) => (i === 0 || !Object.is(key, keys[i - 1]) ? [i] : []));
  return new Map(starts.map((start, n) => [start, { key: keys[start], items: items.slice(start, starts[n + 1]) }]));
}

export function DataTable<T>({
  items,
  tableHeader,
  rowTemplate,
  rowActions,
  actionsLabel,
  stickyLastColumn = false,
  stacked: stackedProp,
  tableFooter,
  tableFooterRows,
  toolbar,
  pagination,
  sort,
  defaultSort = null,
  onSortChange,
  ariaLabel,
  emptyContent,
  emptyMessage,
  loading = false,
  loadingRows = 3,
  onRowClick,
  rowAriaLabel,
  groupBy,
  groupHeaderTemplate,
  getRowKey,
  className,
  ...rest
}: DataTableProps<T>) {
  const { localization } = useTrazosLocalization();
  const { tableStacked } = useTrazosOptions();
  const stacked = stackedProp ?? tableStacked;
  const interactive = onRowClick !== undefined;
  const hasActions = rowActions !== undefined;
  const isStacked = stacked !== 'never';
  const [innerSort, setInnerSort] = useState<TableSort | null>(defaultSort);
  const currentSort = sort === undefined ? innerSort : sort;

  const headerLabels = useMemo(
    () => (isStacked ? extractHeaderLabels(tableHeader) : []),
    [isStacked, tableHeader],
  );
  const isSortableHeader = useMemo(() => hasSortHeader(tableHeader), [tableHeader]);

  const sortContext = useMemo<DataTableSortContextValue>(
    () => ({
      sort: currentSort,
      toggleSort: (field) => {
        const next: TableSort =
          currentSort?.field === field
            ? { field, descending: !currentSort.descending }
            : { field, descending: false };
        if (sort === undefined) setInnerSort(next);
        onSortChange?.(next);
      },
    }),
    [currentSort, sort, onSortChange],
  );

  const handleKeyDown = (event: KeyboardEvent<HTMLTableRowElement>, item: T) => {
    if (event.target !== event.currentTarget) return;
    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault();
      onRowClick?.(item);
    }
  };

  let body: ReactNode;
  if (loading) {
    body = Array.from({ length: Math.max(0, loadingRows) }, (_, i) => (
      <tr key={i} className="trazos-table-loading-row" role={isStacked ? 'row' : undefined}>
        <td colSpan={100} role={isStacked ? 'cell' : undefined}>
          <Skeleton variant="text" height="1.25rem" />
        </td>
      </tr>
    ));
  } else if (items == null || items.length === 0) {
    body = (
      <tr className="trazos-table-row-empty" role={isStacked ? 'row' : undefined}>
        <td colSpan={100} className="trazos-table-empty" role={isStacked ? 'cell' : undefined}>
          {emptyContent ?? (
            <p className="trazos-table-empty-text">{emptyMessage ?? localization.tableEmptyMessage}</p>
          )}
        </td>
      </tr>
    );
  } else {
    const groupAt = groupBy && groupStarts(items, groupBy);
    const renderRow = (item: T, index: number) => (
      <tr
        key={getRowKey ? getRowKey(item, index) : index}
        className={cx('trazos-table-row', interactive && 'trazos-table-row-interactive')}
        role={isStacked ? 'row' : undefined}
        tabIndex={interactive ? 0 : undefined}
        aria-label={interactive ? rowAriaLabel?.(item) : undefined}
        onClick={
          interactive
            ? (event) => {
                if (!fromActions(event)) onRowClick(item);
              }
            : undefined
        }
        onKeyDown={
          interactive
            ? (event) => {
                handleKeyDown(event, item);
              }
            : undefined
        }
      >
        {isStacked ? decorateStackedNodes(rowTemplate(item), headerLabels, true) : rowTemplate(item)}
        {hasActions && (
          <td
            className={cx('trazos-table-actions', stickyLastColumn && 'trazos-table-sticky-last')}
            role={isStacked ? 'cell' : undefined}
          >
            <div className="trazos-table-actions-inner">{rowActions(item)}</div>
          </td>
        )}
      </tr>
    );
    body = items.map((item, index) => {
      const group = groupAt?.get(index);
      if (!group) return renderRow(item, index);
      return (
        <Fragment key={getRowKey ? getRowKey(item, index) : index}>
          <tr className="trazos-table-group" role={isStacked ? 'row' : undefined}>
            <th
              colSpan={100}
              scope="colgroup"
              className="trazos-table-group-cell"
              role={isStacked ? 'rowheader' : undefined}
            >
              {groupHeaderTemplate ? groupHeaderTemplate(group) : String(group.key)}
            </th>
          </tr>
          {renderRow(item, index)}
        </Fragment>
      );
    });
  }

  const frameContent = (
    <>
      {toolbar != null && <div className="trazos-table-toolbar">{toolbar}</div>}
      <div className="trazos-table-container">
        <DataTableStackedContext value={isStacked}>
          <DataTableSortContext value={sortContext}>
            <table className="trazos-table" role={isStacked ? 'table' : undefined} aria-label={ariaLabel}>
              {tableHeader != null && (
                <thead className={cx('trazos-table-head', isSortableHeader && 'trazos-table-head-sortable')} role={isStacked ? 'rowgroup' : undefined}>
                  <tr role={isStacked ? 'row' : undefined}>
                    {isStacked ? decorateStackedNodes(tableHeader, [], false) : tableHeader}
                    {hasActions && (
                      <th
                        className={cx('trazos-table-actions-head', stickyLastColumn && 'trazos-table-sticky-last')}
                        scope="col"
                        role={isStacked ? 'columnheader' : undefined}
                      >
                        <VisuallyHidden>{actionsLabel ?? localization.tableActionsLabel}</VisuallyHidden>
                      </th>
                    )}
                  </tr>
                </thead>
              )}
              <tbody className="trazos-table-body" role={isStacked ? 'rowgroup' : undefined}>{body}</tbody>
              {(tableFooter != null || tableFooterRows != null) && (
                <tfoot className="trazos-table-foot" role={isStacked ? 'rowgroup' : undefined}>
                  {tableFooter != null && (
                    <tr role={isStacked ? 'row' : undefined}>
                      {isStacked ? decorateStackedNodes(tableFooter, [], false) : tableFooter}
                      {hasActions && (
                        <td
                          className={cx(stickyLastColumn && 'trazos-table-sticky-last')}
                          role={isStacked ? 'cell' : undefined}
                        />
                      )}
                    </tr>
                  )}
                  {isStacked ? decorateStackedNodes(tableFooterRows, [], false) : tableFooterRows}
                </tfoot>
              )}
            </table>
          </DataTableSortContext>
        </DataTableStackedContext>
      </div>
      {pagination != null && <div className="trazos-table-pagination">{pagination}</div>}
    </>
  );

  return (
    <div data-trazos-block="" {...rest} className={cx('trazos-table-wrapper', stackedClassMap[stacked], className)}>
      {stacked === 'auto' ? (
        // A container query cannot style its container, so in auto an inner frame carries the border.
        <div className="trazos-table-frame">{frameContent}</div>
      ) : (
        frameContent
      )}
    </div>
  );
}
