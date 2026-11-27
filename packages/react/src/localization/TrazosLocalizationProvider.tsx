import { createContext, useContext, useMemo } from 'react';
import type { ReactNode } from 'react';
import { localizationDefault } from './TrazosLocalization';
import type { TrazosLocalization } from './TrazosLocalization';

/** What `useTrazosLocalization()` returns. */
export interface TrazosLocalizationContextValue {
  /** The texts every component falls back to: the provider's values over the defaults. */
  localization: TrazosLocalization;
  /** The culture the app configured, as a BCP 47 tag. `undefined` when the app set none. */
  locale: string | undefined;
}

const LocalizationContext = createContext<TrazosLocalizationContextValue>({
  localization: localizationDefault,
  locale: undefined,
});

export interface TrazosLocalizationProviderProps {
  /** Texts that replace the defaults, key by key. */
  localization?: Partial<TrazosLocalization>;
  /**
   * Culture of the app, as a BCP 47 tag such as `'es-CO'`. It drives the dates
   * and the numbers of the culture-aware components.
   */
  locale?: string;
  children?: ReactNode;
}

/**
 * Gives the whole app one set of default texts. Put it at the root, above the
 * components:
 *
 * ```tsx
 * <TrazosLocalizationProvider localization={localizationEs} locale="es-CO">
 *   <App />
 * </TrazosLocalizationProvider>
 * ```
 *
 * A text given straight to a component always wins over the provider, and the
 * provider wins over the defaults. Without a provider every component keeps the
 * text it shipped with.
 */
export function TrazosLocalizationProvider({
  localization,
  locale,
  children,
}: TrazosLocalizationProviderProps) {
  const value = useMemo<TrazosLocalizationContextValue>(
    () => ({
      localization: localization ? { ...localizationDefault, ...localization } : localizationDefault,
      locale,
    }),
    [localization, locale],
  );

  return <LocalizationContext.Provider value={value}>{children}</LocalizationContext.Provider>;
}

/** The merged texts and the locale of the closest `TrazosLocalizationProvider`. */
export function useTrazosLocalization(): TrazosLocalizationContextValue {
  return useContext(LocalizationContext);
}
