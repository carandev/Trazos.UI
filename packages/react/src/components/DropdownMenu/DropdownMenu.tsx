import { useCallback, useEffect, useId, useLayoutEffect, useMemo, useRef, useState } from 'react';
import type { ComponentPropsWithRef, KeyboardEvent, ReactNode } from 'react';
import { cx } from '../../internal/cx';
import { TrazosLink } from '../Link/TrazosLinkProvider';
import { LoadingSpinner } from '../LoadingSpinner';
import { VisuallyHidden } from '../VisuallyHidden';
import './DropdownMenu.css';

/** The ARIA role of the popup: a menu of actions or a list of choices. */
export type DropdownMenuRole = 'menu' | 'listbox';

/** Where the popup opens relative to the trigger. */
export type DropdownMenuAlign = 'start' | 'end';

/** One entry of a menu: an action, a link, a separator or a choice. */
export interface DropdownMenuItem {
  /** Text shown in the entry. */
  text: string;
  /** Identifies the entry, so a list can mark the chosen one. */
  id?: string;
  /** When set, the entry is a link to this address instead of a button. */
  href?: string;
  /** Draws the entry in the danger style, such as "Delete". */
  danger?: boolean;
  /** Shows the entry but does not let the user choose it. */
  disabled?: boolean;
  /** Explains why the entry is disabled, shown as a tooltip and hint. */
  disabledReason?: string;
  /** Shows a loading spinner on the entry and prevents clicking it. */
  loading?: boolean;
  /** Makes the entry a separator line instead of an action. */
  isSeparator?: boolean;
  /** Extra text the filter of a long list looks at. */
  keywords?: string;
  /** Runs when the entry is chosen. */
  onSelect?: () => void | Promise<void>;
  /** Replaces the text of the entry. */
  children?: ReactNode;
}

export interface DropdownMenuProps
  extends Omit<ComponentPropsWithRef<'div'>, 'role' | 'children' | 'onSelect'> {
  /** Text of the trigger, when it has no custom content. */
  text?: string;
  /** Custom content of the trigger, such as an icon. */
  trigger?: ReactNode;
  /** Accessible name of the trigger, for an icon-only trigger. */
  label?: string;
  /** Ids of the elements that name the trigger, when it has no visible text. */
  labelledBy?: string;
  /** The entries of the menu. */
  items: readonly DropdownMenuItem[];
  /** The ARIA role of the popup: a menu of actions or a list of choices. */
  role?: DropdownMenuRole;
  /** Where the popup opens relative to the trigger. */
  align?: DropdownMenuAlign;
  /** Id of the chosen entry, marked with `aria-selected` in a listbox. */
  selectedId?: string;
  /** Disables the trigger, so the menu cannot be opened. */
  disabled?: boolean;
  /** Shows a filter box above the entries, for a long list. */
  showFilter?: boolean;
  /** Accessible name of the filter box. */
  filterLabel?: string;
  /** Placeholder of the filter box. */
  filterPlaceholder?: string;
  /** Called with the entry that was chosen. */
  onSelect?: (item: DropdownMenuItem) => void | Promise<void>;
  /** Called when the menu opens or closes. */
  onOpenChange?: (open: boolean) => void;
}

/**
 * A button that opens a themed menu of actions, links or choices.
 *
 * The popup follows the theme, opens under the trigger (or over it when there is no
 * room below) and closes when the user clicks anywhere else, presses Escape or
 * chooses an entry. Keyboard: Enter, Space or the down arrow opens the menu on its
 * first entry, the up arrow on its last one; the arrows, Home and End move between
 * the entries; Escape closes the menu and gives the focus back to the trigger.
 */
export function DropdownMenu({
  text = '',
  trigger,
  label,
  labelledBy,
  items,
  role = 'menu',
  align = 'start',
  selectedId,
  disabled = false,
  showFilter = false,
  filterLabel,
  filterPlaceholder,
  onSelect,
  onOpenChange,
  className,
  ...rest
}: DropdownMenuProps) {
  const baseId = `trazos-menu-${useId()}`;
  const triggerId = `${baseId}-trigger`;
  const listId = `${baseId}-list`;
  const filterId = `${baseId}-filter`;
  const itemId = (index: number) => `${baseId}-item-${index}`;

  const [isOpen, setIsOpen] = useState(false);
  const [activeIndex, setActiveIndex] = useState(-1);
  const [filter, setFilter] = useState('');
  const [focusTarget, setFocusTarget] = useState<'filter' | 'item'>('item');
  const [loadingKey, setLoadingKey] = useState<string | null>(null);

  const triggerRef = useRef<HTMLButtonElement>(null);
  const popupRef = useRef<HTMLDivElement>(null);
  const filterRef = useRef<HTMLInputElement>(null);
  const itemRefs = useRef<(HTMLElement | null)[]>([]);
  // The menu knows whether it is open even when the state has not been rendered yet.
  const openRef = useRef(false);
  const mountedRef = useRef(true);

  useEffect(() => {
    mountedRef.current = true;
    return () => {
      mountedRef.current = false;
    };
  }, []);

  const reasonId = (index: number) => `${baseId}-reason-${index}`;
  const itemLoadingKey = (item: DropdownMenuItem, index: number): string =>
    item.id != null && item.id !== '' ? `id:${item.id}` : `idx:${index}`;
  const isItemLoading = (item: DropdownMenuItem, index: number): boolean =>
    (item.loading ?? false) || loadingKey === itemLoadingKey(item, index);
  const hasDisabledReason = (item: DropdownMenuItem): boolean =>
    Boolean(item.disabled && item.disabledReason?.trim());
  const isTriggerBusy = !isOpen && loadingKey !== null;

  const visibleItems = useMemo(() => {
    const needle = filter.trim().toLocaleLowerCase();
    if (needle === '') return items;
    return items.filter(
      (item) =>
        !item.isSeparator &&
        (item.text.toLocaleLowerCase().includes(needle) ||
          (item.keywords?.toLocaleLowerCase().includes(needle) ?? false)),
    );
  }, [items, filter]);

  const isEnabled = (index: number): boolean => {
    const item = visibleItems[index];
    return item !== undefined && !item.isSeparator && !item.disabled && !isItemLoading(item, index);
  };

  const firstEnabled = (): number => visibleItems.findIndex((item, index) => !item.isSeparator && !item.disabled && !isItemLoading(item, index));

  const lastEnabled = (): number => {
    for (let index = visibleItems.length - 1; index >= 0; index--) {
      if (isEnabled(index)) return index;
    }
    return -1;
  };

  const nextEnabled = (from: number, step: 1 | -1): number => {
    const count = visibleItems.length;
    if (count === 0) return -1;
    for (let i = 1; i <= count; i++) {
      const index = ((from + step * i) % count + count) % count;
      if (isEnabled(index)) return index;
    }
    return from;
  };

  const open = useCallback(
    (active: number) => {
      if (disabled || loadingKey !== null || openRef.current) return;
      if (!visibleItems.some((item) => !item.isSeparator)) return;
      openRef.current = true;
      setIsOpen(true);
      setActiveIndex(active);
      setFocusTarget(showFilter ? 'filter' : 'item');
      onOpenChange?.(true);
    },
    // The entries are read when the menu opens, not when it is rendered.
    [disabled, loadingKey, showFilter, onOpenChange, visibleItems],
  );

  const close = useCallback(
    (returnFocus = false) => {
      if (!openRef.current) return;
      openRef.current = false;
      setIsOpen(false);
      setActiveIndex(-1);
      setFilter('');
      onOpenChange?.(false);
      if (returnFocus) triggerRef.current?.focus();
    },
    [onOpenChange],
  );

  // The focus goes to the filter box or to the active entry.
  useLayoutEffect(() => {
    if (!isOpen) return;
    if (focusTarget === 'filter') {
      filterRef.current?.focus();
      return;
    }
    // The link of a routed menu may not forward the ref, so the id is the fallback.
    const node = itemRefs.current[activeIndex] ?? document.getElementById(`${baseId}-item-${activeIndex}`);
    node?.focus();
  }, [isOpen, activeIndex, focusTarget, baseId]);

  // The popup is placed next to the trigger and closes when the user clicks outside of it.
  useLayoutEffect(() => {
    if (!isOpen) return;
    const trigger = triggerRef.current;
    const popup = popupRef.current;
    if (trigger == null || popup == null) return;

    const place = () => {
      const rect = trigger.getBoundingClientRect();
      const width = popup.offsetWidth;
      const height = popup.offsetHeight;
      const gap = 4;
      const viewportHeight = window.innerHeight;
      const viewportWidth = window.innerWidth;

      let top = rect.bottom + gap;
      // The last row of a table has no room below: open upwards instead.
      if (top + height > viewportHeight && rect.top - gap - height > 0) {
        top = rect.top - gap - height;
      }

      let left = align === 'end' ? rect.right - width : rect.left;
      // The menu never leaves the viewport.
      left = Math.min(Math.max(0, left), Math.max(0, viewportWidth - width));
      top = Math.min(Math.max(0, top), Math.max(0, viewportHeight - height));

      popup.style.position = 'fixed';
      popup.style.right = 'auto';
      popup.style.top = `${top}px`;
      popup.style.left = `${left}px`;
      popup.style.maxHeight = `${Math.max(0, viewportHeight - top - gap)}px`;
    };

    place();

    const onPointerDown = (event: PointerEvent) => {
      const target = event.target;
      if (target instanceof Node && (trigger.contains(target) || popup.contains(target))) return;
      close();
    };

    document.addEventListener('pointerdown', onPointerDown, true);
    window.addEventListener('scroll', place, true);
    window.addEventListener('resize', place);
    return () => {
      document.removeEventListener('pointerdown', onPointerDown, true);
      window.removeEventListener('scroll', place, true);
      window.removeEventListener('resize', place);
    };
  }, [isOpen, align, close]);

  const isThenable = (value: unknown): value is PromiseLike<unknown> =>
    value != null &&
    (typeof value === 'object' || typeof value === 'function') &&
    typeof (value as PromiseLike<unknown>).then === 'function';

  const select = (item: DropdownMenuItem, index: number): void => {
    if (item.disabled || item.isSeparator || isItemLoading(item, index)) return;
    const key = itemLoadingKey(item, index);
    const itemResult = item.onSelect?.();
    const menuResult = onSelect?.(item);
    const pending: PromiseLike<unknown>[] = [];
    if (isThenable(itemResult)) pending.push(itemResult);
    if (isThenable(menuResult)) pending.push(menuResult);

    if (pending.length > 0) {
      setLoadingKey(key);
      void Promise.all(pending).then(
        () => {
          if (!mountedRef.current) return;
          setLoadingKey((current) => (current === key ? null : current));
          if (openRef.current) {
            close(true);
          } else if (document.activeElement === null || document.activeElement === document.body) {
            triggerRef.current?.focus();
          }
        },
        (error: unknown) => {
          if (mountedRef.current) {
            setLoadingKey((current) => (current === key ? null : current));
            if (
              !openRef.current &&
              (document.activeElement === null || document.activeElement === document.body)
            ) {
              triggerRef.current?.focus();
            }
          }
          console.error(error);
        },
      );
      return;
    }

    if (item.href !== undefined) {
      // The link has to stay in the page until the browser follows it.
      window.setTimeout(() => {
        close(true);
      }, 0);
      return;
    }
    close(true);
  };

  const selectActive = (): void => {
    const index = activeIndex >= 0 ? activeIndex : firstEnabled();
    const item = visibleItems[index];
    if (item === undefined) return;
    select(item, index);
  };

  const handleTriggerClick = () => {
    if (disabled || isTriggerBusy) return;
    if (isOpen) {
      close();
      return;
    }
    open(firstEnabled());
  };

  const handleTriggerKeyDown = (event: KeyboardEvent<HTMLButtonElement>) => {
    if (disabled || isTriggerBusy) return;
    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        open(firstEnabled());
        break;
      case 'ArrowUp':
        event.preventDefault();
        open(lastEnabled());
        break;
      case 'Enter':
      case ' ':
        // The key is handled here, so the browser does not also send a click.
        event.preventDefault();
        if (isOpen) close(true);
        else open(firstEnabled());
        break;
      default:
        break;
    }
  };

  const handleListKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        setFocusTarget('item');
        setActiveIndex(nextEnabled(activeIndex, 1));
        break;
      case 'ArrowUp':
        event.preventDefault();
        setFocusTarget('item');
        setActiveIndex(nextEnabled(activeIndex, -1));
        break;
      case 'Home':
        event.preventDefault();
        setFocusTarget('item');
        setActiveIndex(firstEnabled());
        break;
      case 'End':
        event.preventDefault();
        setFocusTarget('item');
        setActiveIndex(lastEnabled());
        break;
      case 'Escape':
        event.preventDefault();
        close(true);
        break;
      case 'Tab':
        // The focus goes back to the trigger, so the browser moves it on.
        triggerRef.current?.focus();
        close();
        break;
      default:
        break;
    }
  };

  const handleFilterKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        setFocusTarget('item');
        setActiveIndex(firstEnabled());
        break;
      case 'ArrowUp':
        event.preventDefault();
        setFocusTarget('item');
        setActiveIndex(lastEnabled());
        break;
      case 'Enter':
        event.preventDefault();
        selectActive();
        break;
      case 'Escape':
        event.preventDefault();
        close(true);
        break;
      default:
        break;
    }
  };

  const renderItem = (item: DropdownMenuItem, index: number) => {
    const isLoading = isItemLoading(item, index);
    const hasReason = hasDisabledReason(item);
    const reasonIdValue = hasReason ? reasonId(index) : undefined;
    const reasonTitle = hasReason ? item.disabledReason : undefined;

    const content = (
      <>
        <span className="trazos-menu-item-content">
          <span className="trazos-menu-item-text">{item.children ?? item.text}</span>
          {reasonIdValue !== undefined && (
            <span id={reasonIdValue} className="trazos-menu-item-reason">
              {item.disabledReason}
            </span>
          )}
        </span>
        {isLoading ? (
          <span className="trazos-menu-item-spinner" aria-hidden="true">
            <LoadingSpinner />
          </span>
        ) : (
          role === 'listbox' &&
          selectedId != null &&
          item.id === selectedId && (
            <span className="trazos-menu-item-check" aria-hidden="true">
              ✓
            </span>
          )
        )}
      </>
    );

    const itemClass = cx(
      'trazos-menu-item',
      item.danger && 'trazos-menu-item-danger',
      item.disabled && 'trazos-menu-item-disabled',
      isLoading && 'trazos-menu-item-loading',
      index === activeIndex && 'trazos-menu-item-active',
    );
    const setRef = (node: HTMLElement | null) => {
      itemRefs.current[index] = node;
    };

    if (role === 'listbox') {
      return (
        <button
          key={index}
          type="button"
          id={itemId(index)}
          className={itemClass}
          role="option"
          aria-selected={selectedId != null && item.id === selectedId}
          aria-disabled={item.disabled || undefined}
          aria-busy={isLoading || undefined}
          aria-describedby={reasonIdValue}
          title={reasonTitle}
          tabIndex={-1}
          ref={setRef}
          onClick={() => {
            select(item, index);
          }}
        >
          {content}
        </button>
      );
    }

    if (item.href !== undefined && !item.disabled) {
      return (
        <TrazosLink
          key={index}
          id={itemId(index)}
          className={itemClass}
          role="menuitem"
          href={item.href}
          aria-busy={isLoading || undefined}
          aria-describedby={reasonIdValue}
          title={reasonTitle}
          tabIndex={-1}
          ref={setRef}
          onClick={(event) => {
            if (isLoading) {
              event.preventDefault();
            }
            select(item, index);
          }}
        >
          {content}
        </TrazosLink>
      );
    }

    return (
      <button
        key={index}
        type="button"
        id={itemId(index)}
        className={itemClass}
        role="menuitem"
        tabIndex={-1}
        aria-disabled={item.disabled || undefined}
        aria-busy={isLoading || undefined}
        aria-describedby={reasonIdValue}
        title={reasonTitle}
        ref={setRef}
        onClick={() => {
          select(item, index);
        }}
      >
        {content}
      </button>
    );
  };

  return (
    <div {...rest} className={cx('trazos-menu', className)}>
      <button
        type="button"
        id={triggerId}
        className={cx('trazos-menu-trigger', isTriggerBusy && 'trazos-menu-trigger-busy')}
        aria-haspopup={role}
        aria-expanded={isOpen}
        aria-controls={listId}
        aria-label={label}
        aria-labelledby={labelledBy}
        aria-busy={isTriggerBusy || undefined}
        aria-disabled={isTriggerBusy || undefined}
        disabled={disabled}
        ref={triggerRef}
        onClick={handleTriggerClick}
        onKeyDown={handleTriggerKeyDown}
      >
        {trigger != null ? (
          isTriggerBusy ? (
            <>
              <VisuallyHidden>{trigger}</VisuallyHidden>
              <span className="trazos-menu-trigger-spinner" aria-hidden="true">
                <LoadingSpinner />
              </span>
            </>
          ) : (
            trigger
          )
        ) : (
          <>
            <span className="trazos-menu-trigger-text">{text}</span>
            {isTriggerBusy ? (
              <span className="trazos-menu-trigger-spinner" aria-hidden="true">
                <LoadingSpinner />
              </span>
            ) : (
              <span className="trazos-menu-trigger-arrow" aria-hidden="true">
                <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth="2" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" d="m19.5 8.25-7.5 7.5-7.5-7.5" />
                </svg>
              </span>
            )}
          </>
        )}
      </button>

      {isOpen && (
        <div
          className={cx('trazos-menu-popup', align === 'end' && 'trazos-menu-popup-end')}
          ref={popupRef}
        >
          {showFilter && (
            <div className="trazos-menu-filter">
              <label className="trazos-menu-filter-label" htmlFor={filterId}>
                {filterLabel}
              </label>
              <input
                id={filterId}
                className="trazos-menu-filter-input"
                type="text"
                autoComplete="off"
                placeholder={filterPlaceholder}
                value={filter}
                ref={filterRef}
                onChange={(event) => {
                  setFilter(event.target.value);
                  setActiveIndex(-1);
                }}
                onKeyDown={handleFilterKeyDown}
              />
            </div>
          )}
          <div
            id={listId}
            className="trazos-menu-list"
            role={role}
            aria-labelledby={triggerId}
            onKeyDown={handleListKeyDown}
          >
            {visibleItems.map((item, index) =>
              item.isSeparator ? (
                role === 'menu' ? (
                  <div key={index} className="trazos-menu-separator" role="separator" />
                ) : null
              ) : (
                renderItem(item, index)
              ),
            )}
          </div>
        </div>
      )}
    </div>
  );
}
