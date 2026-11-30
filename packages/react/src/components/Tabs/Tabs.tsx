import {
  Children,
  isValidElement,
  useEffect,
  useId,
  useRef,
  useState,
  useSyncExternalStore,
  type ComponentPropsWithRef,
  type KeyboardEvent,
  type ReactElement,
} from 'react';
import { cx } from '../../internal/cx';
import { TabItem, type TabItemProps } from './TabItem';
import { readQueryParameter, subscribeToLocation, writeQueryParameter } from './query';
import './Tabs.css';

/** Mirrors `Trazos.UI.Components.TabsVariant`. */
export type TabsVariant = 'underline' | 'pills' | 'contained';

export interface TabsProps extends ComponentPropsWithRef<'div'> {
  variant?: TabsVariant;
  /** Controlled active index. */
  activeIndex?: number;
  defaultActiveIndex?: number;
  onActiveIndexChange?: (index: number) => void;
  /** Controlled active key (case-insensitive); wins over the index when it matches a tab. */
  activeKey?: string;
  defaultActiveKey?: string;
  /** Called only when the selected tab has a `tabKey`. */
  onActiveKeyChange?: (key: string) => void;
  /**
   * Keeps the active tab in the query string of the URL, so Back and Forward restore it.
   * Off by default: without it the component never touches the URL.
   */
  bindToQuery?: boolean;
  /** Name of the query parameter that holds the active tab. Defaults to "tab". */
  queryParameter?: string;
}

function sameKey(a: string | undefined, b: string | undefined): boolean {
  return !!a && !!b && a.toLowerCase() === b.toLowerCase();
}

/** Same resolution as the Razor `ActiveTab`: key match, then index in range, then first tab. */
function resolveActive(tabs: readonly TabItemProps[], key: string | undefined, index: number): number {
  if (tabs.length === 0) return -1;
  if (key) {
    const match = tabs.findIndex((t) => sameKey(t.tabKey, key));
    if (match >= 0) return match;
  }
  return index >= 0 && index < tabs.length ? index : 0;
}

/**
 * The tab the query string points to, or -1 when it points to none of them: the key of a tab
 * matches without case, and tabs without a key are addressed by their position.
 */
function resolveFromQuery(tabs: readonly TabItemProps[], value: string): number {
  if (value.length === 0) return -1;

  const byKey = tabs.findIndex((tab) => sameKey(tab.tabKey, value));
  if (byKey >= 0) return byKey;

  if (tabs.every((tab) => !tab.tabKey) && /^[+-]?\d+$/.test(value)) {
    const index = Number(value);
    if (Number.isInteger(index) && index >= 0 && index < tabs.length) return index;
  }

  return -1;
}

export function Tabs({
  variant = 'underline',
  activeIndex,
  defaultActiveIndex = 0,
  onActiveIndexChange,
  activeKey,
  defaultActiveKey,
  onActiveKeyChange,
  bindToQuery = false,
  queryParameter = 'tab',
  className,
  children,
  ...rest
}: TabsProps) {
  const id = `trazos-tabs-${useId().replace(/[^a-zA-Z0-9_-]/g, '')}`;
  const [innerIndex, setInnerIndex] = useState(defaultActiveIndex);
  const [innerKey, setInnerKey] = useState<string | undefined>(defaultActiveKey);
  const buttons = useRef<(HTMLButtonElement | null)[]>([]);
  // The last change reported to the app, so the same one is not reported twice.
  const notifiedIndex = useRef<number | null>(null);
  const prevActiveKey = useRef<string | undefined>(activeKey);

  const tabs = Children.toArray(children)
    .filter((child): child is ReactElement<TabItemProps> => isValidElement(child) && child.type === TabItem)
    .map((child) => child.props);

  // The query string of the URL is the source of truth while it points to one of the tabs.
  const queryValue = useSyncExternalStore(
    subscribeToLocation,
    () => readQueryParameter(queryParameter),
    () => null,
  );
  const queryIndex = bindToQuery && queryValue != null ? resolveFromQuery(tabs, queryValue) : -1;

  const currentIndex = activeIndex ?? innerIndex;
  const currentKey = activeKey !== undefined ? activeKey : innerKey;
  const active = queryIndex >= 0 ? queryIndex : resolveActive(tabs, currentKey, currentIndex);

  // Reports the tab of the URL: on the first render, and when the browser goes back or forward.
  useEffect(() => {
    if (!bindToQuery || queryIndex < 0) return;
    if (notifiedIndex.current === queryIndex) return;
    notifiedIndex.current = queryIndex;
    const tab = tabs[queryIndex];
    if (!tab) return;
    onActiveIndexChange?.(queryIndex);
    if (tab.tabKey) onActiveKeyChange?.(tab.tabKey);
  }, [bindToQuery, queryIndex, tabs, onActiveIndexChange, onActiveKeyChange]);

  // Syncs programmatic activeKey changes to the URL query string when bindToQuery is enabled.
  useEffect(() => {
    if (activeKey === prevActiveKey.current) return;
    if (!bindToQuery || activeKey === undefined) {
      prevActiveKey.current = activeKey;
      return;
    }
    const targetIndex = tabs.findIndex((t) => sameKey(t.tabKey, activeKey));
    if (targetIndex < 0) return;
    prevActiveKey.current = activeKey;
    if (targetIndex === queryIndex) return;
    const tab = tabs[targetIndex];
    if (!tab) return;
    notifiedIndex.current = targetIndex;
    writeQueryParameter(queryParameter, tab.tabKey || String(targetIndex));
  }, [activeKey, bindToQuery, queryIndex, queryParameter, tabs]);

  const headerId = (tab: TabItemProps, index: number) => `${id}-tab-${tab.tabKey ?? String(index)}`;
  const panelId = (tab: TabItemProps, index: number) => `${id}-panel-${tab.tabKey ?? String(index)}`;

  const select = (index: number) => {
    const tab = tabs[index];
    if (!tab || tab.disabled) return;
    if (activeIndex === undefined) setInnerIndex(index);
    // Uncontrolled keyless tabs clear the stored key so the index can take effect.
    if (activeKey === undefined) setInnerKey(tab.tabKey || undefined);
    onActiveIndexChange?.(index);
    if (tab.tabKey) onActiveKeyChange?.(tab.tabKey);
    if (bindToQuery) {
      // The effect above must not report the same change again.
      notifiedIndex.current = index;
      writeQueryParameter(queryParameter, tab.tabKey || String(index));
    }
  };

  const handleKeyDown = (event: KeyboardEvent<HTMLButtonElement>) => {
    const enabled = tabs.map((t, i) => (t.disabled ? -1 : i)).filter((i) => i >= 0);
    if (enabled.length === 0) return;
    const focused = buttons.current.findIndex((b) => b === event.currentTarget);
    const from = focused >= 0 ? focused : active;
    let next: number | undefined;
    switch (event.key) {
      case 'ArrowRight':
        next = enabled.find((i) => i > from) ?? enabled[0];
        break;
      case 'ArrowLeft':
        next = [...enabled].reverse().find((i) => i < from) ?? enabled[enabled.length - 1];
        break;
      case 'Home':
        next = enabled[0];
        break;
      case 'End':
        next = enabled[enabled.length - 1];
        break;
      default:
        return;
    }
    if (next === undefined) return;
    event.preventDefault();
    buttons.current[next]?.focus();
    select(next);
  };

  const activeTab = tabs[active];

  return (
    <div {...rest} className={cx('trazos-tabs', `trazos-tabs-${variant}`, className)}>
      <div className="trazos-tabs-nav" role="tablist">
        {tabs.map((tab, index) => {
          const isActive = index === active;
          return (
            <button
              key={headerId(tab, index)}
              ref={(el) => {
                buttons.current[index] = el;
              }}
              type="button"
              role="tab"
              id={headerId(tab, index)}
              aria-selected={isActive}
              aria-controls={panelId(tab, index)}
              tabIndex={isActive ? 0 : -1}
              className={cx(
                'trazos-tab-btn',
                isActive && 'trazos-tab-btn--active',
                tab.disabled && 'trazos-tab-btn--disabled',
              )}
              disabled={tab.disabled}
              onClick={() => {
                select(index);
              }}
              onKeyDown={handleKeyDown}
            >
              {tab.header != null ? (
                tab.header
              ) : (
                <>
                  {tab.icon != null && <span className="trazos-tab-icon">{tab.icon}</span>}
                  <span className="trazos-tab-title">{tab.title ?? ''}</span>
                  {tab.badge != null && <span className="trazos-tab-badge">{tab.badge}</span>}
                </>
              )}
            </button>
          );
        })}
      </div>

      {activeTab && (
        <div
          className="trazos-tabs-panel"
          role="tabpanel"
          id={panelId(activeTab, active)}
          aria-labelledby={headerId(activeTab, active)}
        >
          {activeTab.children}
        </div>
      )}
    </div>
  );
}
