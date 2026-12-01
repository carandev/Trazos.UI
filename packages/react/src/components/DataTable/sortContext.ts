import { createContext } from 'react';

/** Sort state of a `DataTable`: the column field and its direction (Razor `TableSort`). */
export interface TableSort {
  field: string;
  descending: boolean;
}

/** Horizontal alignment of a table column (Razor `TableAlign`). */
export type TableAlign = 'start' | 'center' | 'end';

/** When a `DataTable` stacks each row into label/value pairs (Razor `TableStackedMode`). */
export type TableStackedMode = 'never' | 'always' | 'below-breakpoint' | 'auto';

/** What a `SortHeader` needs from the table around it. */
export interface DataTableSortContextValue {
  sort: TableSort | null;
  toggleSort: (field: string) => void;
}

export const DataTableSortContext = createContext<DataTableSortContextValue | null>(null);
export const DataTableStackedContext = createContext<boolean>(false);
