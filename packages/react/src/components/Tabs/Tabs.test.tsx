import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Profiler, StrictMode, act, createRef, useState } from 'react';
import { describe, expect, it, vi } from 'vitest';
import { TabItem, Tabs } from './index';
import { writeQueryParameter } from './query';
import { expectNoA11yViolations } from '../../../test/a11y';
import { TrazosOptionsProvider } from '../../options';

function Basic(props: Partial<React.ComponentProps<typeof Tabs>>) {
  return (
    <Tabs {...props}>
      <TabItem title="One">Panel one</TabItem>
      <TabItem title="Two">Panel two</TabItem>
      <TabItem title="Three">Panel three</TabItem>
    </Tabs>
  );
}

function Keyed(props: Partial<React.ComponentProps<typeof Tabs>>) {
  return (
    <Tabs {...props}>
      <TabItem tabKey="a" title="Alpha">Panel a</TabItem>
      <TabItem tabKey="b" title="Beta">Panel b</TabItem>
      <TabItem tabKey="c" title="Gamma">Panel c</TabItem>
    </Tabs>
  );
}

const tab = (name: string) => screen.getByRole('tab', { name });

describe('Tabs', () => {
  it('renders an underline tablist with the first tab active by default', () => {
    const { container } = render(<Basic />);
    const root = container.firstElementChild;
    expect(root).toHaveClass('trazos-tabs', 'trazos-tabs-underline');
    expect(screen.getByRole('tablist')).toHaveClass('trazos-tabs-nav');
    const one = tab('One');
    expect(one).toHaveAttribute('type', 'button');
    expect(one).toHaveClass('trazos-tab-btn', 'trazos-tab-btn--active');
    expect(one).toHaveAttribute('aria-selected', 'true');
    expect(one).toHaveAttribute('tabindex', '0');
    expect(tab('Two')).toHaveAttribute('aria-selected', 'false');
    expect(tab('Two')).toHaveAttribute('tabindex', '-1');
    expect(tab('Two')).not.toHaveClass('trazos-tab-btn--active');
    expect(one.querySelector('.trazos-tab-title')).toHaveTextContent('One');
    const panels = screen.getAllByRole('tabpanel');
    expect(panels).toHaveLength(1);
    expect(panels[0]).toHaveClass('trazos-tabs-panel');
    expect(panels[0]).toHaveTextContent('Panel one');
  });

  it('links each tab with the panel through ids', () => {
    render(<Keyed />);
    const alpha = tab('Alpha');
    const panel = screen.getByRole('tabpanel');
    expect(alpha.id).toMatch(/-tab-a$/);
    expect(alpha).toHaveAttribute('aria-controls', panel.id);
    expect(panel.id).toMatch(/-panel-a$/);
    expect(panel).toHaveAttribute('aria-labelledby', alpha.id);
    expect(tab('Beta').getAttribute('aria-controls')).toMatch(/-panel-b$/);
  });

  it('uses the index in ids when a tab has no key', () => {
    render(<Basic />);
    expect(tab('Two').id).toMatch(/-tab-1$/);
  });

  it.each(['underline', 'pills', 'contained'] as const)('maps variant %s to its class', (variant) => {
    const { container } = render(<Basic variant={variant} />);
    expect(container.firstElementChild).toHaveClass(`trazos-tabs-${variant}`);
  });

  it('renders icon, title and badge slots, or a custom header instead', () => {
    render(
      <Tabs>
        <TabItem title="Inbox" icon={<svg data-testid="icon" />} badge={3}>
          Inbox panel
        </TabItem>
        <TabItem title="Ignored" header={<em>Custom</em>}>
          Custom panel
        </TabItem>
      </Tabs>,
    );
    const inbox = tab('Inbox 3');
    expect(inbox.querySelector('.trazos-tab-icon')).toContainElement(screen.getByTestId('icon'));
    expect(inbox.querySelector('.trazos-tab-badge')).toHaveTextContent('3');
    const custom = tab('Custom');
    expect(custom.querySelector('.trazos-tab-title')).toBeNull();
    expect(custom.querySelector('.trazos-tab-icon')).toBeNull();
    expect(custom).not.toHaveTextContent('Ignored');
  });

  it('selects a tab on click (uncontrolled) and reports index and key', async () => {
    const onActiveIndexChange = vi.fn();
    const onActiveKeyChange = vi.fn();
    render(<Keyed onActiveIndexChange={onActiveIndexChange} onActiveKeyChange={onActiveKeyChange} />);
    await userEvent.click(tab('Gamma'));
    expect(tab('Gamma')).toHaveAttribute('aria-selected', 'true');
    expect(tab('Alpha')).toHaveAttribute('aria-selected', 'false');
    expect(screen.getByRole('tabpanel')).toHaveTextContent('Panel c');
    expect(onActiveIndexChange).toHaveBeenCalledExactlyOnceWith(2);
    expect(onActiveKeyChange).toHaveBeenCalledExactlyOnceWith('c');
  });

  it('does not report a key for tabs without one', async () => {
    const onActiveKeyChange = vi.fn();
    const onActiveIndexChange = vi.fn();
    render(<Basic onActiveKeyChange={onActiveKeyChange} onActiveIndexChange={onActiveIndexChange} />);
    await userEvent.click(tab('Two'));
    expect(onActiveIndexChange).toHaveBeenCalledExactlyOnceWith(1);
    expect(onActiveKeyChange).not.toHaveBeenCalled();
    expect(screen.getByRole('tabpanel')).toHaveTextContent('Panel two');
  });

  it('honours defaultActiveIndex and defaultActiveKey', () => {
    const { unmount } = render(<Basic defaultActiveIndex={2} />);
    expect(tab('Three')).toHaveAttribute('aria-selected', 'true');
    unmount();
    render(<Keyed defaultActiveKey="B" />);
    expect(tab('Beta')).toHaveAttribute('aria-selected', 'true');
  });

  it('is controlled by activeIndex', async () => {
    const onActiveIndexChange = vi.fn();
    const { rerender } = render(<Basic activeIndex={1} onActiveIndexChange={onActiveIndexChange} />);
    expect(tab('Two')).toHaveAttribute('aria-selected', 'true');
    await userEvent.click(tab('Three'));
    expect(onActiveIndexChange).toHaveBeenCalledExactlyOnceWith(2);
    expect(tab('Two')).toHaveAttribute('aria-selected', 'true');
    rerender(<Basic activeIndex={2} onActiveIndexChange={onActiveIndexChange} />);
    expect(tab('Three')).toHaveAttribute('aria-selected', 'true');
  });

  it('is controlled by activeKey (case-insensitive), which wins over activeIndex', async () => {
    function Harness() {
      const [key, setKey] = useState('B');
      return <Keyed activeKey={key} activeIndex={0} onActiveKeyChange={setKey} />;
    }
    render(<Harness />);
    expect(tab('Beta')).toHaveAttribute('aria-selected', 'true');
    expect(tab('Alpha')).toHaveAttribute('aria-selected', 'false');
    await userEvent.click(tab('Gamma'));
    expect(tab('Gamma')).toHaveAttribute('aria-selected', 'true');
  });

  it('falls back to activeIndex, then the first tab, when the key or index does not match', () => {
    const { rerender } = render(<Keyed activeKey="zzz" activeIndex={2} />);
    expect(tab('Gamma')).toHaveAttribute('aria-selected', 'true');
    rerender(<Keyed activeIndex={9} />);
    expect(tab('Alpha')).toHaveAttribute('aria-selected', 'true');
  });

  it('does not select disabled tabs', async () => {
    const onActiveIndexChange = vi.fn();
    render(
      <Tabs onActiveIndexChange={onActiveIndexChange}>
        <TabItem title="One">1</TabItem>
        <TabItem title="Two" disabled>
          2
        </TabItem>
      </Tabs>,
    );
    const two = tab('Two');
    expect(two).toBeDisabled();
    expect(two).toHaveClass('trazos-tab-btn--disabled');
    await userEvent.setup({ pointerEventsCheck: 0 }).click(two);
    expect(onActiveIndexChange).not.toHaveBeenCalled();
    expect(tab('One')).toHaveAttribute('aria-selected', 'true');
  });

  it('moves focus and selection with ArrowRight/ArrowLeft (wrapping), Home and End, skipping disabled tabs', async () => {
    const onActiveIndexChange = vi.fn();
    const user = userEvent.setup();
    render(
      <Tabs onActiveIndexChange={onActiveIndexChange}>
        <TabItem title="One">1</TabItem>
        <TabItem title="Two" disabled>
          2
        </TabItem>
        <TabItem title="Three">3</TabItem>
        <TabItem title="Four">4</TabItem>
      </Tabs>,
    );
    tab('One').focus();
    await user.keyboard('{ArrowRight}');
    expect(tab('Three')).toHaveFocus();
    expect(tab('Three')).toHaveAttribute('aria-selected', 'true');
    await user.keyboard('{ArrowRight}');
    expect(tab('Four')).toHaveFocus();
    await user.keyboard('{ArrowRight}');
    expect(tab('One')).toHaveFocus();
    await user.keyboard('{ArrowLeft}');
    expect(tab('Four')).toHaveFocus();
    await user.keyboard('{Home}');
    expect(tab('One')).toHaveFocus();
    await user.keyboard('{End}');
    expect(tab('Four')).toHaveFocus();
    expect(tab('Four')).toHaveAttribute('aria-selected', 'true');
    expect(onActiveIndexChange.mock.calls.map((c: unknown[]) => c[0])).toEqual([2, 3, 0, 3, 0, 3]);
  });

  it('updates headers when TabItem props change and renders once on mount (no render loop)', () => {
    const onRender = vi.fn();
    const { rerender } = render(
      <Profiler id="tabs" onRender={onRender}>
        <Tabs>
          <TabItem title="One">1</TabItem>
        </Tabs>
      </Profiler>,
    );
    expect(onRender).toHaveBeenCalledTimes(1);
    rerender(
      <Profiler id="tabs" onRender={onRender}>
        <Tabs>
          <TabItem title="Renamed">1</TabItem>
          <TabItem title="Added">2</TabItem>
        </Tabs>
      </Profiler>,
    );
    expect(onRender).toHaveBeenCalledTimes(2);
    expect(screen.getAllByRole('tab').map((t) => t.textContent)).toEqual(['Renamed', 'Added']);
  });

  it('renders no panel when there are no tabs', () => {
    render(<Tabs />);
    expect(screen.getByRole('tablist')).toBeEmptyDOMElement();
    expect(screen.queryByRole('tabpanel')).toBeNull();
  });

  it('forwards ref, class and native attributes to the root', () => {
    const ref = createRef<HTMLDivElement>();
    const { container } = render(<Basic ref={ref} className="extra" data-x="1" />);
    const root = container.firstElementChild;
    expect(ref.current).toBe(root);
    expect(root).toHaveClass('trazos-tabs', 'extra');
    expect(root).toHaveAttribute('data-x', '1');
  });

  it('has no accessibility violations', async () => {
    const { container } = render(<Keyed variant="pills" />);
    await expectNoA11yViolations(container);
  });
});

describe('Tabs bindToQuery', () => {
  afterEach(() => {
    window.history.replaceState(null, '', '/');
    vi.restoreAllMocks();
  });

  const setUrl = (url: string) => {
    window.history.replaceState(null, '', url);
  };

  it('takes the active tab from the query string on mount', () => {
    setUrl('/events?tab=b');
    render(<Keyed bindToQuery />);
    expect(tab('Beta')).toHaveAttribute('aria-selected', 'true');
    expect(tab('Alpha')).toHaveAttribute('aria-selected', 'false');
    expect(screen.getByRole('tabpanel')).toHaveTextContent('Panel b');
  });

  it('matches the key of the query string without caring about the case', () => {
    setUrl('/events?tab=B');
    render(<Keyed bindToQuery />);
    expect(tab('Beta')).toHaveAttribute('aria-selected', 'true');
  });

  it('falls back to the index when the tabs have no key', () => {
    setUrl('/events?tab=1');
    render(<Basic bindToQuery />);
    expect(tab('Two')).toHaveAttribute('aria-selected', 'true');
  });

  it('keeps the default tab when the query string has an unknown value', () => {
    setUrl('/events?tab=nope');
    render(<Keyed bindToQuery />);
    expect(tab('Alpha')).toHaveAttribute('aria-selected', 'true');
  });

  it('reads the tab from a query parameter with another name', () => {
    setUrl('/events?section=b');
    render(<Keyed bindToQuery queryParameter="section" />);
    expect(tab('Beta')).toHaveAttribute('aria-selected', 'true');
  });

  it('reports the tab of the query string to the app', () => {
    const onActiveIndexChange = vi.fn();
    const onActiveKeyChange = vi.fn();
    setUrl('/events?tab=b');
    render(<Keyed bindToQuery onActiveIndexChange={onActiveIndexChange} onActiveKeyChange={onActiveKeyChange} />);
    expect(onActiveIndexChange).toHaveBeenCalledExactlyOnceWith(1);
    expect(onActiveKeyChange).toHaveBeenCalledExactlyOnceWith('b');
  });

  it('reports the tab the user picks once, without reporting it again for the url', async () => {
    const onActiveIndexChange = vi.fn();
    const onActiveKeyChange = vi.fn();
    setUrl('/events?tab=a');
    render(<Keyed bindToQuery onActiveIndexChange={onActiveIndexChange} onActiveKeyChange={onActiveKeyChange} />);
    await userEvent.click(tab('Beta'));
    expect(onActiveIndexChange.mock.calls).toEqual([[0], [1]]);
    expect(onActiveKeyChange.mock.calls).toEqual([['a'], ['b']]);
  });

  it('writes the selected tab to the query string and keeps the other parameters', async () => {
    setUrl('/events?tab=a&filter=open');
    render(<Keyed bindToQuery />);
    await userEvent.click(tab('Beta'));
    expect(window.location.pathname).toBe('/events');
    expect(window.location.search).toContain('tab=b');
    expect(window.location.search).toContain('filter=open');
  });

  it('replaces the history entry instead of adding one', async () => {
    setUrl('/events?tab=a');
    const replaceState = vi.spyOn(window.history, 'replaceState');
    const pushState = vi.spyOn(window.history, 'pushState');
    render(<Keyed bindToQuery />);
    await userEvent.click(tab('Beta'));
    expect(replaceState).toHaveBeenCalled();
    expect(pushState).not.toHaveBeenCalled();
  });

  it('writes the index of a tab without a key', async () => {
    setUrl('/events');
    render(<Basic bindToQuery />);
    await userEvent.click(tab('Two'));
    expect(window.location.search).toContain('tab=1');
  });

  it('leaves the url alone when bindToQuery is off', async () => {
    setUrl('/events?tab=a');
    const replaceState = vi.spyOn(window.history, 'replaceState');
    render(<Keyed />);
    await userEvent.click(tab('Beta'));
    expect(replaceState).not.toHaveBeenCalled();
    expect(window.location.search).toBe('?tab=a');
    expect(tab('Beta')).toHaveAttribute('aria-selected', 'true');
  });

  it('selects the tab of the url when the browser goes back or forward', () => {
    setUrl('/events?tab=a');
    render(<Keyed bindToQuery />);
    expect(tab('Alpha')).toHaveAttribute('aria-selected', 'true');

    window.history.pushState(null, '', '/events?tab=b');
    act(() => {
      window.dispatchEvent(new PopStateEvent('popstate'));
    });

    expect(tab('Beta')).toHaveAttribute('aria-selected', 'true');
    expect(tab('Alpha')).toHaveAttribute('aria-selected', 'false');
  });

  it('selects tab and updates query when activeKey changes after a click', async () => {
    setUrl('/events?tab=a');
    function Controlled() {
      const [key, setKey] = useState('a');
      return (
        <>
          <button type="button" onClick={() => { setKey('c'); }}>
            Go C
          </button>
          <Keyed bindToQuery activeKey={key} onActiveKeyChange={setKey} />
        </>
      );
    }

    render(<Controlled />);
    expect(tab('Alpha')).toHaveAttribute('aria-selected', 'true');

    await userEvent.click(tab('Beta'));
    expect(tab('Beta')).toHaveAttribute('aria-selected', 'true');
    expect(window.location.search).toContain('tab=b');

    const historyLengthBefore = window.history.length;
    await userEvent.click(screen.getByRole('button', { name: 'Go C' }));
    expect(tab('Gamma')).toHaveAttribute('aria-selected', 'true');
    expect(window.location.search).toContain('tab=c');
    expect(window.history.length).toBe(historyLengthBefore);
  });

  it('does not write the URL on mount under StrictMode', () => {
    setUrl('/events?tab=b');
    const replaceState = vi.spyOn(window.history, 'replaceState');
    render(
      <StrictMode>
        <Keyed bindToQuery activeKey="a" />
      </StrictMode>,
    );
    expect(tab('Beta')).toHaveAttribute('aria-selected', 'true');
    expect(replaceState).not.toHaveBeenCalled();
    expect(window.location.search).toBe('?tab=b');
  });

  it('unsubscribes from location changes on unmount', () => {
    setUrl('/events?tab=a');
    const removeEventListener = vi.spyOn(window, 'removeEventListener');
    const onActiveKeyChange = vi.fn();
    const { unmount } = render(<Keyed bindToQuery onActiveKeyChange={onActiveKeyChange} />);
    onActiveKeyChange.mockClear();

    unmount();

    expect(removeEventListener).toHaveBeenCalledWith('popstate', expect.any(Function));
    writeQueryParameter('tab', 'b');
    expect(onActiveKeyChange).not.toHaveBeenCalled();
  });

  it('applies a programmatic activeKey change once the matching tab appears later', async () => {
    setUrl('/events?tab=a');
    function DynamicTabs() {
      const [key, setKey] = useState('a');
      const [hasDelta, setHasDelta] = useState(false);
      return (
        <>
          <button type="button" onClick={() => { setKey('d'); }}>
            Set D
          </button>
          <button type="button" onClick={() => { setHasDelta(true); }}>
            Add D
          </button>
          <Tabs bindToQuery activeKey={key} onActiveKeyChange={setKey}>
            <TabItem tabKey="a" title="Alpha">Panel a</TabItem>
            <TabItem tabKey="b" title="Beta">Panel b</TabItem>
            {hasDelta && <TabItem tabKey="d" title="Delta">Panel d</TabItem>}
          </Tabs>
        </>
      );
    }

    render(<DynamicTabs />);
    expect(tab('Alpha')).toHaveAttribute('aria-selected', 'true');

    await userEvent.click(screen.getByRole('button', { name: 'Set D' }));
    expect(tab('Alpha')).toHaveAttribute('aria-selected', 'true');

    await userEvent.click(screen.getByRole('button', { name: 'Add D' }));
    expect(tab('Delta')).toHaveAttribute('aria-selected', 'true');
    expect(window.location.search).toContain('tab=d');
  });

  it('keeps clicked tab when parent rerenders with unchanged activeKey', async () => {
    setUrl('/events?tab=a');
    function UnrelatedRerender() {
      const [count, setCount] = useState(0);
      return (
        <>
          <button type="button" onClick={() => { setCount((c) => c + 1); }}>
            Rerender {count}
          </button>
          <Keyed bindToQuery activeKey="a" />
        </>
      );
    }

    render(<UnrelatedRerender />);
    await userEvent.click(tab('Beta'));
    expect(tab('Beta')).toHaveAttribute('aria-selected', 'true');

    await userEvent.click(screen.getByRole('button', { name: /Rerender/ }));
    expect(tab('Beta')).toHaveAttribute('aria-selected', 'true');
    expect(window.location.search).toContain('tab=b');
  });

  it('still supports back/forward navigation after programmatic activeKey change', async () => {
    setUrl('/events?tab=a');
    function Controlled() {
      const [key, setKey] = useState('a');
      return (
        <>
          <button type="button" onClick={() => { setKey('c'); }}>
            Go C
          </button>
          <Keyed bindToQuery activeKey={key} onActiveKeyChange={setKey} />
        </>
      );
    }

    render(<Controlled />);
    await userEvent.click(screen.getByRole('button', { name: 'Go C' }));
    expect(tab('Gamma')).toHaveAttribute('aria-selected', 'true');
    expect(window.location.search).toContain('tab=c');

    window.history.pushState(null, '', '/events?tab=b');
    act(() => {
      window.dispatchEvent(new PopStateEvent('popstate'));
    });

    expect(tab('Beta')).toHaveAttribute('aria-selected', 'true');
  });
});

describe('Tabs contained styles', () => {
  it('do not clip an open select or tooltip near the end of the panel', async () => {
    const { default: css } = await import('./Tabs.css?raw');
    const contained = /\.trazos-tabs-contained \{([^}]*)\}/.exec(css)?.[1] ?? '';
    expect(contained).not.toBe('');
    expect(contained).not.toMatch(/overflow\s*:/);
    // The nav rounds its own top corners instead, so it stays inside the border.
    expect(css).toMatch(/\.trazos-tabs-contained \.trazos-tabs-nav \{[^}]*border-radius:/);
  });
});

describe('Tabs overflow', () => {
  /** jsdom has no layout: gives the row and its buttons the sizes of a phone. */
  function layout(nav: HTMLElement, width: number, tabWidth: number) {
    Object.defineProperty(nav, 'clientWidth', { configurable: true, value: width });
    [...nav.querySelectorAll<HTMLElement>('[role="tab"]')].forEach((button, index) => {
      Object.defineProperty(button, 'offsetLeft', { configurable: true, value: index * tabWidth });
      Object.defineProperty(button, 'offsetWidth', { configurable: true, value: tabWidth });
    });
  }

  function Six(props: Partial<React.ComponentProps<typeof Tabs>>) {
    return (
      <Tabs {...props}>
        {['A', 'B', 'C', 'D', 'E', 'F'].map((name) => (
          <TabItem key={name} title={name}>
            Panel {name}
          </TabItem>
        ))}
      </Tabs>
    );
  }

  it('wraps by default', () => {
    const { container } = render(<Basic />);
    expect(container.firstElementChild).not.toHaveClass('trazos-tabs-scroll');
  });

  it('scrolls with overflow="scroll"', () => {
    const { container } = render(<Basic overflow="scroll" />);
    expect(container.firstElementChild).toHaveClass('trazos-tabs', 'trazos-tabs-underline', 'trazos-tabs-scroll');
  });

  it('takes the overflow of the TrazosOptionsProvider, and an explicit overflow wins', () => {
    const { container, rerender } = render(
      <TrazosOptionsProvider tabsOverflow="scroll">
        <Basic />
      </TrazosOptionsProvider>,
    );
    expect(container.firstElementChild).toHaveClass('trazos-tabs-scroll');
    rerender(
      <TrazosOptionsProvider tabsOverflow="scroll">
        <Basic overflow="wrap" />
      </TrazosOptionsProvider>,
    );
    expect(container.firstElementChild).not.toHaveClass('trazos-tabs-scroll');
  });

  it('scrolls the row, not the page, to bring the active tab into view', () => {
    const { rerender } = render(<Six overflow="scroll" activeIndex={0} />);
    const nav = screen.getByRole('tablist');
    layout(nav, 200, 100);
    rerender(<Six overflow="scroll" activeIndex={4} />);
    // Tab E spans 400–500: the row scrolls so its end, plus 16px of room, meets the right edge.
    expect(nav.scrollLeft).toBe(316);
    rerender(<Six overflow="scroll" activeIndex={1} />);
    // Tab B starts at 100: the row scrolls back to 16px before it.
    expect(nav.scrollLeft).toBe(84);
    rerender(<Six overflow="scroll" activeIndex={0} />);
    expect(nav.scrollLeft).toBe(0);
  });

  it('scrolls when a tab is clicked', async () => {
    render(<Six overflow="scroll" />);
    const nav = screen.getByRole('tablist');
    layout(nav, 200, 100);
    await userEvent.click(tab('C'));
    expect(nav.scrollLeft).toBe(116);
  });

  it('leaves the row alone when it wraps', () => {
    const { rerender } = render(<Six activeIndex={0} />);
    const nav = screen.getByRole('tablist');
    layout(nav, 200, 100);
    rerender(<Six activeIndex={5} />);
    expect(nav.scrollLeft).toBe(0);
  });

  it('has no accessibility violations when it scrolls', async () => {
    const { container } = render(<Six overflow="scroll" />);
    await expectNoA11yViolations(container);
  });
});
