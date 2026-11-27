import { useCallback, useEffect, useId, useMemo, useRef, useState, useSyncExternalStore } from 'react';
import type { ComponentPropsWithRef } from 'react';
import { cx } from '../../internal/cx';
import { useTrazosLocalization } from '../../localization';
import { DropdownMenu } from '../DropdownMenu';
import type { DropdownMenuItem } from '../DropdownMenu';
import { VisuallyHidden } from '../VisuallyHidden';
import './ContextSwitcher.css';

/** One context (a company, a branch, a project) of the switcher. */
export interface ContextSwitcherItem {
  /** Value reported when the context is chosen. */
  id: string;
  /** Text shown in the list and in the trigger. */
  label: string;
  /** Extra text under the label, such as the tax id of the company. */
  description?: string;
}

export interface ContextSwitcherProps
  extends Omit<ComponentPropsWithRef<'div'>, 'onChange' | 'defaultValue'> {
  /** The contexts to choose from. */
  items: readonly ContextSwitcherItem[];
  /** Id of the chosen context (controlled). Pair it with `onChange`. */
  value?: string | null;
  /** Initial context for uncontrolled use. */
  defaultValue?: string | null;
  /** Called with the id of the chosen context. */
  onChange?: (id: string | null) => void;
  /** Accessible name of the selector, for screen readers. */
  label?: string;
  /** Text shown while no context is chosen. */
  placeholder?: string;
  /**
   * Key of the session storage entry that keeps the choice. Without it the choice
   * is not remembered.
   */
  storageKey?: string;
  /** Shows the filter box. By default it appears with more than eight contexts. */
  showFilter?: boolean;
  /** Number of contexts from which the filter box appears. */
  filterThreshold?: number;
  /** Extra CSS classes. */
  className?: string;
}

function readStored(storageKey: string | undefined): string | null {
  if (storageKey === undefined || typeof window === 'undefined') return null;
  try {
    const value = window.sessionStorage.getItem(storageKey);
    return value === null || value === '' ? null : value;
  } catch {
    return null;
  }
}

/**
 * The kept choice is external state, so it is read with `useSyncExternalStore`,
 * the same way the theme reads the one in the local storage.
 */
function useStoredContext(storageKey: string | undefined): string | null {
  const subscribe = useCallback(
    (notify: () => void) => {
      if (storageKey === undefined || typeof window === 'undefined') {
        return () => {
          // There is nothing to listen to.
        };
      }
      const onStorage = (event: StorageEvent) => {
        if (event.key === storageKey) notify();
      };
      window.addEventListener('storage', onStorage);
      return () => {
        window.removeEventListener('storage', onStorage);
      };
    },
    [storageKey],
  );

  const getSnapshot = useCallback(() => readStored(storageKey), [storageKey]);
  const getServerSnapshot = useCallback(() => null, []);

  return useSyncExternalStore(subscribe, getSnapshot, getServerSnapshot);
}

/**
 * A compact selector for the context the app works in, such as the active company
 * or tenant.
 *
 * It is a `DropdownMenu` with the role of a listbox: the chosen context is marked
 * with `aria-selected` and the trigger is named by its label. With a `storageKey`
 * the choice is kept in the session storage, so it survives a reload of the page
 * and disappears when the tab is closed.
 */
export function ContextSwitcher({
  items,
  value,
  defaultValue = null,
  onChange,
  label,
  placeholder,
  storageKey,
  showFilter,
  filterThreshold = 8,
  className,
  ...rest
}: ContextSwitcherProps) {
  const { localization } = useTrazosLocalization();
  const baseId = `trazos-context-switcher-${useId()}`;
  const labelId = `${baseId}-label`;
  const valueId = `${baseId}-value`;

  const [chosen, setChosen] = useState<string | null>(defaultValue);
  const isControlled = value !== undefined;
  const stored = useStoredContext(storageKey);

  // The kept choice is restored when the component appears.
  const selected = (isControlled ? value : chosen) ?? stored;
  const selectedItem = items.find((item) => item.id === selected);

  const labelText = label ?? localization.contextSwitcherLabel;
  const placeholderText = placeholder ?? localization.contextSwitcherPlaceholder;
  const currentText = selectedItem?.label ?? placeholderText;

  // The app hears about the restored choice, and only once per choice.
  const notifiedRef = useRef<string | null>(null);
  useEffect(() => {
    if (stored === null) return;
    if (notifiedRef.current === stored) return;
    notifiedRef.current = stored;
    onChange?.(stored);
  }, [stored, onChange]);

  const menuItems = useMemo<DropdownMenuItem[]>(
    () =>
      items.map((item) => ({
        id: item.id,
        text: item.label,
        keywords: item.description,
      })),
    [items],
  );

  const handleSelect = (item: DropdownMenuItem) => {
    const context = items.find((candidate) => candidate.id === item.id);
    if (context === undefined) return;
    if (!isControlled) setChosen(context.id);
    notifiedRef.current = context.id;
    onChange?.(context.id);
    if (storageKey !== undefined && typeof window !== 'undefined') {
      try {
        window.sessionStorage.setItem(storageKey, context.id);
      } catch {
        // The storage is unavailable, so the choice lasts this visit only.
      }
    }
  };

  const filterVisible = showFilter ?? items.length > filterThreshold;

  return (
    <div {...rest} className={cx('trazos-context-switcher', className)}>
      <VisuallyHidden id={labelId}>{labelText}</VisuallyHidden>
      <DropdownMenu
        items={menuItems}
        role="listbox"
        selectedId={selected ?? undefined}
        labelledBy={`${labelId} ${valueId}`}
        showFilter={filterVisible}
        filterLabel={localization.contextSwitcherFilterLabel}
        filterPlaceholder={localization.contextSwitcherFilterPlaceholder}
        onSelect={handleSelect}
        trigger={
          <>
            <span
              id={valueId}
              className={cx(
                'trazos-context-switcher-value',
                selected == null && 'trazos-context-switcher-value-placeholder',
              )}
            >
              {currentText}
            </span>
            <span className="trazos-context-switcher-arrow" aria-hidden="true">
              <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth="2" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" d="m19.5 8.25-7.5 7.5-7.5-7.5" />
              </svg>
            </span>
          </>
        }
      />
    </div>
  );
}
