import { fireEvent, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { TrazosLocalizationProvider, localizationEs } from '../../localization';
import { BarChart, LineChart, type ChartSeries } from '.';
import { expectNoA11yViolations } from '../../../test/a11y';

const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun'];

const payroll: ChartSeries[] = [
  { key: '2025', name: '2025', points: [10, 12, 11, 13, 12, 14] },
  { key: '2026', name: '2026', points: [12, 13, null, 15, { value: 9, partial: true, note: 'Month in progress' }] },
];

function figure(name = 'Payroll cost') {
  return screen.getByRole('figure', { name });
}

function plot() {
  return screen.getByRole('group', { name: 'Payroll cost' });
}

function seriesGroup(container: HTMLElement, key: string) {
  const group = container.querySelector(`[data-series="${key}"]`);
  if (!group) throw new Error(`no series ${key}`);
  return group as SVGGElement;
}

afterEach(() => {
  vi.restoreAllMocks();
});

describe('LineChart', () => {
  it('is a figure named by its title with a summary for screen readers', () => {
    render(<LineChart title="Payroll cost" categories={months} series={payroll} />);
    expect(figure()).toBeInTheDocument();
    expect(plot()).toHaveAccessibleDescription(
      '2 series over 6 categories, from Jan to Jun. Use the arrow keys to move through the data.',
    );
  });

  it('cuts the line at a null value instead of drawing it as zero', () => {
    const { container } = render(<LineChart title="Payroll cost" categories={months} series={payroll} />);
    const paths = seriesGroup(container, '2026').querySelectorAll('path');
    // Jan–Feb solid, then the gap at Mar, then Apr–May dashed because May is partial.
    expect(paths).toHaveLength(2);
    expect(paths[0]?.getAttribute('d')?.split('L')).toHaveLength(2);
    expect(paths[1]).toHaveClass('trazos-chart-line-partial');
  });

  it('marks a partial point with a hollow marker', () => {
    const { container } = render(<LineChart title="Payroll cost" categories={months} series={payroll} />);
    expect(seriesGroup(container, '2026').querySelectorAll('.trazos-chart-marker-partial')).toHaveLength(1);
  });

  it('keeps the colors of the emphasized series and mutes the rest', () => {
    const { container } = render(
      <LineChart title="Payroll cost" categories={months} series={payroll} emphasizedKeys={['2026']} />,
    );
    expect(seriesGroup(container, '2026')).toHaveStyle({ color: 'var(--trazos-chart-1)' });
    expect(seriesGroup(container, '2025')).toHaveStyle({ color: 'var(--trazos-chart-muted)' });
    expect(seriesGroup(container, '2025').querySelector('path')).toHaveClass('trazos-chart-line-muted');
  });

  it('hides a series from the legend and the others keep their colors', async () => {
    const series: ChartSeries[] = [
      { key: 'a', name: 'Alpha', points: [1, 2] },
      { key: 'b', name: 'Beta', points: [2, 3] },
      { key: 'c', name: 'Gamma', points: [3, 4] },
    ];
    const { container } = render(<LineChart title="Payroll cost" categories={['Q1', 'Q2']} series={series} />);
    const alpha = screen.getByRole('button', { name: 'Alpha' });
    expect(alpha).toHaveAttribute('aria-pressed', 'true');

    await userEvent.click(alpha);

    expect(alpha).toHaveAttribute('aria-pressed', 'false');
    expect(container.querySelector('[data-series="a"]')).toBeNull();
    expect(seriesGroup(container, 'c')).toHaveStyle({ color: 'var(--trazos-chart-3)' });
  });

  it('never hides the last visible series', async () => {
    render(<LineChart title="Payroll cost" categories={months} series={payroll} />);
    await userEvent.click(screen.getByRole('button', { name: '2025' }));
    expect(screen.getByRole('button', { name: '2026' })).toBeDisabled();
  });

  it('has no legend with a single series', () => {
    render(<LineChart title="Payroll cost" categories={months} series={payroll.slice(0, 1)} />);
    expect(screen.queryByRole('list', { name: 'Series' })).toBeNull();
  });

  it('shows a tooltip with every series of the category under the pointer', () => {
    const { container } = render(<LineChart title="Payroll cost" categories={months} series={payroll} />);
    const hits = container.querySelectorAll('rect.trazos-chart-hit');
    fireEvent.mouseEnter(hits[4] as Element);

    const tooltip = container.querySelector('.trazos-chart-tooltip') as HTMLElement;
    expect(tooltip).toHaveAttribute('aria-hidden', 'true');
    expect(tooltip).toHaveTextContent('May');
    expect(tooltip).toHaveTextContent('202512');
    expect(tooltip).toHaveTextContent('20269Month in progress');
    expect(container.querySelector('.trazos-chart-guide')).not.toBeNull();

    fireEvent.mouseLeave(plot());
    expect(container.querySelector('.trazos-chart-tooltip')).toBeNull();
  });

  it('moves through the data with the arrow keys and reads each point', async () => {
    render(<LineChart title="Payroll cost" categories={months} series={payroll} />);
    plot().focus();

    await userEvent.keyboard('{ArrowRight}');
    expect(screen.getByText('Jan: 2025 10; 2026 12')).toBeInTheDocument();

    await userEvent.keyboard('{End}');
    expect(screen.getByText('Jun: 2025 14; 2026 —')).toBeInTheDocument();

    await userEvent.keyboard('{ArrowLeft}{ArrowDown}{ArrowDown}');
    expect(screen.getByText('May, 2026 9 (Month in progress)')).toBeInTheDocument();
  });

  it('reports the point of Enter and of a click', async () => {
    const onPointClick = vi.fn();
    const { container } = render(
      <LineChart title="Payroll cost" categories={months} series={payroll} onPointClick={onPointClick} />,
    );
    plot().focus();
    await userEvent.keyboard('{ArrowRight}{ArrowRight}{ArrowDown}{Enter}');
    expect(onPointClick).toHaveBeenLastCalledWith(
      expect.objectContaining({ categoryIndex: 1, category: 'Feb', series: payroll[0], point: { value: 12 } }),
    );

    const points = container.querySelectorAll('circle.trazos-chart-hit-point');
    // 6 points of 2025 and 4 of 2026.
    expect(points).toHaveLength(10);
    await userEvent.click(points[9] as Element);
    expect(onPointClick).toHaveBeenLastCalledWith(
      expect.objectContaining({ categoryIndex: 4, series: payroll[1], point: payroll[1]?.points[4] }),
    );
  });

  it('shows and hides a table with the same data', async () => {
    render(<LineChart title="Payroll cost" categories={months} series={payroll} />);
    const toggle = screen.getByRole('button', { name: 'Show table' });
    expect(toggle).toHaveAttribute('aria-expanded', 'false');

    await userEvent.click(toggle);

    const table = screen.getByRole('table', { name: 'Payroll cost' });
    expect(within(table).getAllByRole('columnheader').map((cell) => cell.textContent)).toEqual([
      'Category',
      '2025',
      '2026',
    ]);
    const may = within(table).getByRole('row', { name: /May/ });
    expect(may).toHaveTextContent('May129Month in progress');
    expect(within(table).getByRole('row', { name: /Mar/ })).toHaveTextContent('Mar11—');
    expect(screen.getByRole('button', { name: 'Hide table' })).toHaveAttribute('aria-expanded', 'true');
  });

  it('writes the axis with compact numbers, the prefix and the localization', () => {
    const { container } = render(
      <TrazosLocalizationProvider localization={localizationEs} locale="es-CO">
        <LineChart
          title="Costo"
          categories={['ene', 'feb']}
          series={[{ key: 'a', name: 'A', points: [4_000_000, 10_000_000] }]}
          axisPrefix="$ "
        />
      </TrazosLocalizationProvider>,
    );
    const labels = [...container.querySelectorAll('.trazos-chart-grid .trazos-chart-axis-label')].map(
      (label) => label.textContent,
    );
    expect(labels).toContain('$ 0');
    expect(labels).toContain('$ 10 M');
    expect(labels).toContain('$ 2 M');
    expect(screen.getByRole('button', { name: 'Ver tabla' })).toBeInTheDocument();
  });

  it('skips category labels on a narrow screen instead of overlapping them', () => {
    vi.spyOn(HTMLElement.prototype, 'getBoundingClientRect').mockReturnValue({ width: 200 } as DOMRect);
    const twelve = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
    const { container } = render(
      <LineChart title="Payroll cost" categories={twelve} series={[{ key: 'a', name: 'A', points: twelve.map((_, i) => i) }]} />,
    );
    const shown = container.querySelectorAll('.trazos-chart-categories text');
    expect(shown.length).toBeLessThan(12);
    expect(shown[0]).toHaveTextContent('Jan');
    expect(container.querySelector('svg')).toHaveAttribute('viewBox', '0 0 200 280');
  });

  it('shows the empty state when no series has a value', () => {
    render(<LineChart title="Payroll cost" categories={months} series={[{ key: 'a', name: 'A', points: [null] }]} />);
    expect(screen.getByText('No data to show.')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Show table' })).toBeNull();
  });

  it('shows a placeholder while loading', () => {
    const { container } = render(<LineChart title="Payroll cost" categories={months} series={payroll} loading />);
    expect(container.querySelector('.trazos-skeleton')).not.toBeNull();
    expect(container.querySelector('svg')).toBeNull();
  });

  it('can hide the title and keep it as the accessible name', () => {
    render(<LineChart title="Payroll cost" hideTitle categories={months} series={payroll} />);
    expect(figure()).toBeInTheDocument();
    expect(screen.getByText('Payroll cost', { selector: '.trazos-visually-hidden' })).toBeInTheDocument();
  });
});

// The root names its kind with a class no mark uses: `.trazos-chart-line` and
// `.trazos-chart-bar` style the marks, and on the root every SVG text inherited
// the stroke of a line.
it('names the kind of the chart with a class that no mark uses', () => {
  const { unmount } = render(<LineChart title="Payroll cost" categories={months} series={payroll} />);
  expect(figure()).toHaveClass('trazos-chart-kind-line');
  expect(figure()).not.toHaveClass('trazos-chart-line');
  unmount();
  render(<BarChart title="Contracts" categories={['2025', '2026']} series={[{ key: 's', name: 'Started', points: [3, 4] }]} />);
  expect(figure('Contracts')).toHaveClass('trazos-chart-kind-bar');
  expect(figure('Contracts')).not.toHaveClass('trazos-chart-bar');
});

describe('BarChart', () => {
  const contracts: ChartSeries[] = [
    { key: 'started', name: 'Started', points: [8, 12, 10] },
    { key: 'ended', name: 'Ended', points: [5, 7, 9] },
  ];
  const years = ['2024', '2025', '2026'];

  it('draws one bar per series and category, side by side', () => {
    const { container } = render(<BarChart title="Contracts" categories={years} series={contracts} />);
    const bars = container.querySelectorAll('rect.trazos-chart-bar');
    expect(bars).toHaveLength(6);
    const [first, second] = [...bars];
    expect(Number(second?.getAttribute('x')) - Number(first?.getAttribute('x'))).toBeGreaterThan(
      Number(first?.getAttribute('width')),
    );
  });

  it('starts the axis at zero', () => {
    const { container } = render(
      <BarChart title="Contracts" categories={years} series={[{ key: 'a', name: 'A', points: [80, 90, 95] }]} />,
    );
    expect(container.querySelector('.trazos-chart-baseline')).not.toBeNull();
  });

  it('stacks the segments with a gap and adds the total to the tooltip', () => {
    const { container } = render(<BarChart title="Contracts" categories={years} series={contracts} mode="stacked" />);
    const bars = [...container.querySelectorAll('rect.trazos-chart-bar')];
    const started = bars.find((bar) => bar.getAttribute('data-series') === 'started');
    const ended = bars.find((bar) => bar.getAttribute('data-series') === 'ended');
    const startedTop = Number(started?.getAttribute('y'));
    const endedBottom = Number(ended?.getAttribute('y')) + Number(ended?.getAttribute('height'));
    expect(startedTop - endedBottom).toBeCloseTo(2, 5);

    fireEvent.mouseEnter(started as Element);
    expect(container.querySelector('.trazos-chart-tooltip')).toHaveTextContent('Total13');
  });

  it('stacks to 100 % with percents on the axis and in the tooltip', () => {
    const { container } = render(
      <BarChart title="Contracts" categories={years} series={contracts} mode="stackedPercent" locale="en-US" />,
    );
    const labels = [...container.querySelectorAll('.trazos-chart-grid .trazos-chart-axis-label')].map(
      (label) => label.textContent,
    );
    expect(labels[labels.length - 1]).toBe('100%');
    fireEvent.mouseEnter(container.querySelector('rect.trazos-chart-bar') as Element);
    expect(container.querySelector('.trazos-chart-tooltip')).toHaveTextContent('Started8 (61.5%)');
  });

  it('draws horizontal rows with the names on the left and a reference line', () => {
    const { container } = render(
      <BarChart
        title="Contracts"
        orientation="horizontal"
        categories={['The department of human resources and payroll', 'Sales']}
        series={[{ key: 'a', name: 'A', points: [30, 45] }]}
        referenceValue={40}
        referenceLabel="Cap 40"
      />,
    );
    const names = [...container.querySelectorAll('.trazos-chart-categories text')].map((label) => label.textContent);
    expect(names[1]).toBe('Sales');
    expect(names[0]?.endsWith('…')).toBe(true);
    expect(screen.getByText('Cap 40')).toBeInTheDocument();
    expect(container.querySelector('.trazos-chart-reference-line')).not.toBeNull();
  });

  it('moves between categories with up and down when horizontal', async () => {
    render(
      <BarChart title="Contracts" orientation="horizontal" categories={years} series={contracts} />,
    );
    screen.getByRole('group', { name: 'Contracts' }).focus();
    await userEvent.keyboard('{ArrowDown}{ArrowDown}');
    expect(screen.getByText('2025: Started 12; Ended 7')).toBeInTheDocument();
    await userEvent.keyboard('{ArrowRight}');
    expect(screen.getByText('2025, Started 12')).toBeInTheDocument();
  });

  it('draws partial values lighter', () => {
    const { container } = render(
      <BarChart
        title="Contracts"
        categories={years}
        series={[{ key: 'a', name: 'A', points: [1, 2, { value: 1, partial: true }] }]}
      />,
    );
    expect(container.querySelectorAll('.trazos-chart-bar-partial')).toHaveLength(1);
  });

  it('has no accessibility violations, with the table shown', async () => {
    const { container } = render(
      <>
        <BarChart title="Contracts" categories={years} series={contracts} defaultShowTable onPointClick={() => {}} />
        <LineChart title="Payroll cost" categories={months} series={payroll} defaultShowTable />
      </>,
    );
    await expectNoA11yViolations(container);
  });
});
