import { cx } from '../../internal/cx';
import { DEFAULT_CHART_HEIGHT, pointAt, type ChartDomain } from './chartMath';
import { VerticalAxes } from './axes';
import { ChartFrame } from './ChartFrame';
import { verticalLayout, verticalTooltip } from './layout';
import type { ChartBaseProps, ChartSeries } from './types';
import { partialNote, splitChartProps, useChart, useElementWidth, type SeriesEntry, type TooltipRow } from './useChart';

export interface LineChartProps extends ChartBaseProps {
  /** Starts the value axis at zero. Defaults to `true`; `false` fits the axis to the values. */
  includeZero?: boolean;
}

/** A run of the line between two gaps, solid or dashed. */
interface LineRun {
  dashed: boolean;
  points: [number, number][];
}

function lineDomain(entries: readonly SeriesEntry[], count: number, includeZero: boolean): ChartDomain {
  let min = Number.POSITIVE_INFINITY;
  let max = Number.NEGATIVE_INFINITY;
  for (const entry of entries) {
    for (let i = 0; i < count; i += 1) {
      const value = pointAt(entry.series, i).value;
      if (value === null) continue;
      min = Math.min(min, value);
      max = Math.max(max, value);
    }
  }
  if (min > max) return { min: 0, max: 1 };
  if (includeZero) return { min: Math.min(0, min), max: Math.max(0, max) };
  if (min === max) return { min: min - Math.abs(min) * 0.1 - 1, max: max + Math.abs(max) * 0.1 + 1 };
  const pad = (max - min) * 0.05;
  return { min: min - pad, max: max + pad };
}

/** Splits a series into runs: a gap cuts the line, and a segment that touches a partial point is dashed. */
function lineRuns(series: ChartSeries, count: number, x: (i: number) => number, y: (v: number) => number): LineRun[] {
  const runs: LineRun[] = [];
  let current: LineRun | null = null;
  for (let i = 0; i < count - 1; i += 1) {
    const from = pointAt(series, i);
    const to = pointAt(series, i + 1);
    if (from.value === null || to.value === null) {
      current = null;
      continue;
    }
    const dashed = !!from.partial || !!to.partial;
    const start: [number, number] = [x(i), y(from.value)];
    const end: [number, number] = [x(i + 1), y(to.value)];
    if (current && current.dashed === dashed) {
      current.points.push(end);
    } else {
      current = { dashed, points: [start, end] };
      runs.push(current);
    }
  }
  return runs;
}

function pathOf(points: readonly [number, number][]): string {
  return points.map(([px, py], i) => `${i === 0 ? 'M' : 'L'}${px.toFixed(1)} ${py.toFixed(1)}`).join(' ');
}

/** Drawing order: muted series below, emphasized ones on top. */
function drawOrder(entry: SeriesEntry): number {
  if (entry.emphasized) return 2;
  return entry.slot === null ? 0 : 1;
}

/**
 * Series over time as lines: a value of `null` cuts the line, a partial value
 * is reached with a dashed line and a hollow marker, and emphasized series keep
 * their colors while the rest turn gray. SVG only, no chart library.
 */
export function LineChart(props: LineChartProps) {
  const { includeZero = true, ...chartProps } = props;
  const { base, rest } = splitChartProps(chartProps);
  const { ref, width } = useElementWidth();
  const chart = useChart(base, width);
  const { categories } = base;
  const count = categories.length;
  const height = base.height ?? DEFAULT_CHART_HEIGHT;
  const layout = verticalLayout(
    chart.width,
    height,
    lineDomain(chart.visible, count, includeZero),
    categories,
    chart.formatAxis,
  );
  const { active, visible } = chart;
  const ordered = [...visible].sort((a, b) => drawOrder(a) - drawOrder(b));
  const clickable = !!base.onPointClick;

  const rows = (category: number): TooltipRow[] =>
    visible.map((entry) => {
      const point = pointAt(entry.series, category);
      return {
        key: entry.series.key,
        name: entry.series.name,
        color: entry.color,
        value: chart.pointText(point),
        note: partialNote(point, chart.localization),
      };
    });

  const seriesAt = (category: number) =>
    visible.filter((entry) => pointAt(entry.series, category).value !== null).map((entry) => entry.series.key);

  const svg = (
    <>
      <VerticalAxes layout={layout} />
      {active && (
        <line
          className="trazos-chart-guide"
          x1={layout.center(active.category)}
          x2={layout.center(active.category)}
          y1={layout.y0}
          y2={layout.y1}
        />
      )}
      <g className="trazos-chart-marks">
        {ordered.map((entry) => {
          const runs = lineRuns(entry.series, count, layout.center, layout.y);
          const lineClass = cx(
            'trazos-chart-line',
            entry.emphasized && 'trazos-chart-line-emphasized',
            entry.slot === null && 'trazos-chart-line-muted',
            active?.seriesKey === entry.series.key && 'trazos-chart-line-active',
          );
          return (
            <g key={entry.series.key} style={{ color: entry.color }} data-series={entry.series.key}>
              {runs.map((run, i) => (
                <path
                  key={String(i)}
                  className={cx(lineClass, run.dashed && 'trazos-chart-line-partial')}
                  d={pathOf(run.points)}
                />
              ))}
              {Array.from({ length: count }, (_, i) => {
                const point = pointAt(entry.series, i);
                if (point.value === null) return null;
                const alone =
                  pointAt(entry.series, i - 1).value === null && pointAt(entry.series, i + 1).value === null;
                const isActive = active?.category === i;
                if (!point.partial && !alone && !isActive) return null;
                return (
                  <circle
                    key={String(i)}
                    className={cx(
                      'trazos-chart-marker',
                      point.partial && 'trazos-chart-marker-partial',
                      isActive && 'trazos-chart-marker-active',
                    )}
                    cx={layout.center(i)}
                    cy={layout.y(point.value)}
                    r={isActive ? 4.5 : 3.5}
                  />
                );
              })}
            </g>
          );
        })}
      </g>
      <g className="trazos-chart-hits">
        {categories.map((category, i) => (
          <rect
            key={`${String(i)}-${category}`}
            className="trazos-chart-hit"
            x={layout.x0 + layout.band * i}
            y={layout.y0}
            width={layout.band}
            height={layout.y1 - layout.y0}
            onMouseEnter={() => {
              chart.setActive({ category: i, seriesKey: null });
            }}
            onClick={() => {
              if (visible.length === 1) chart.pick(i, null);
            }}
          />
        ))}
        {clickable &&
          visible.map((entry) =>
            Array.from({ length: count }, (_, i) => {
              const value = pointAt(entry.series, i).value;
              if (value === null) return null;
              return (
                <circle
                  key={`${entry.series.key}-${String(i)}`}
                  className="trazos-chart-hit trazos-chart-hit-point"
                  cx={layout.center(i)}
                  cy={layout.y(value)}
                  r={10}
                  onMouseEnter={() => {
                    chart.setActive({ category: i, seriesKey: entry.series.key });
                  }}
                  onClick={() => {
                    chart.pick(i, entry.series.key);
                  }}
                />
              );
            }),
          )}
      </g>
    </>
  );

  return (
    <ChartFrame
      chart={chart}
      rootRef={ref}
      props={base}
      rest={rest}
      kind="line"
      categoryAxis="x"
      height={height}
      svg={svg}
      rows={rows}
      tooltipStyle={(category) => verticalTooltip(chart.width, layout.center(category), layout.y0)}
      seriesAt={seriesAt}
    />
  );
}
