import { createContext, useContext, useMemo } from 'react';
import type { ReactNode } from 'react';
import type { TableStackedMode } from '../components/DataTable/sortContext';
import type { TabsOverflow } from '../components/Tabs/Tabs';

/** App-wide defaults of the components (Razor `TrazosUIOptions`). */
export interface TrazosOptions {
  /**
   * How every `DataTable` turns its rows into cards when it is narrow, unless the
   * table sets `stacked` itself. `'auto'` turns the rows into cards on phones and
   * in narrow panels. Defaults to `'never'`.
   */
  tableStacked: TableStackedMode;
  /**
   * What the row of buttons of every `Tabs` does when it does not fit, unless the
   * tabs set `overflow` themselves. `'scroll'` keeps one row that scrolls sideways
   * on phones. Defaults to `'wrap'`.
   */
  tabsOverflow: TabsOverflow;
}

const defaultOptions: TrazosOptions = { tableStacked: 'never', tabsOverflow: 'wrap' };

const OptionsContext = createContext<TrazosOptions>(defaultOptions);

export interface TrazosOptionsProviderProps extends Partial<TrazosOptions> {
  children?: ReactNode;
}

/**
 * Gives the whole app one set of component defaults. Put it at the root:
 *
 * ```tsx
 * <TrazosOptionsProvider tableStacked="auto" tabsOverflow="scroll">
 *   <App />
 * </TrazosOptionsProvider>
 * ```
 *
 * A value given straight to a component always wins over the provider.
 */
export function TrazosOptionsProvider({
  tableStacked = defaultOptions.tableStacked,
  tabsOverflow = defaultOptions.tabsOverflow,
  children,
}: TrazosOptionsProviderProps) {
  const value = useMemo<TrazosOptions>(() => ({ tableStacked, tabsOverflow }), [tableStacked, tabsOverflow]);
  return <OptionsContext.Provider value={value}>{children}</OptionsContext.Provider>;
}

/** The defaults of the closest `TrazosOptionsProvider`. */
export function useTrazosOptions(): TrazosOptions {
  return useContext(OptionsContext);
}
