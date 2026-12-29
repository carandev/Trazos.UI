import { createContext, useContext, useMemo } from 'react';
import type { ReactNode } from 'react';
import type { TableStackedMode } from '../components/DataTable/sortContext';

/** App-wide defaults of the components (Razor `TrazosUIOptions`). */
export interface TrazosOptions {
  /**
   * How every `DataTable` turns its rows into cards when it is narrow, unless the
   * table sets `stacked` itself. `'auto'` turns the rows into cards on phones and
   * in narrow panels. Defaults to `'never'`.
   */
  tableStacked: TableStackedMode;
}

const defaultOptions: TrazosOptions = { tableStacked: 'never' };

const OptionsContext = createContext<TrazosOptions>(defaultOptions);

export interface TrazosOptionsProviderProps extends Partial<TrazosOptions> {
  children?: ReactNode;
}

/**
 * Gives the whole app one set of component defaults. Put it at the root:
 *
 * ```tsx
 * <TrazosOptionsProvider tableStacked="auto">
 *   <App />
 * </TrazosOptionsProvider>
 * ```
 *
 * A value given straight to a component always wins over the provider.
 */
export function TrazosOptionsProvider({ tableStacked = defaultOptions.tableStacked, children }: TrazosOptionsProviderProps) {
  const value = useMemo<TrazosOptions>(() => ({ tableStacked }), [tableStacked]);
  return <OptionsContext.Provider value={value}>{children}</OptionsContext.Provider>;
}

/** The defaults of the closest `TrazosOptionsProvider`. */
export function useTrazosOptions(): TrazosOptions {
  return useContext(OptionsContext);
}
