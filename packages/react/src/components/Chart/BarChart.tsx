import { cx } from '../../internal/cx';
import { BAR_GAP, DEFAULT_CHART_HEIGHT, percentText, pointAt, textWidth, type ChartDomain } from './chartMath';
import { HorizontalAxes, VerticalAxes } from './axes';
import { ChartFrame } from './ChartFrame';
import { horizontalLayout, horizontalTooltip, verticalLayout, verticalTooltip } from './layout';
import type { ChartBaseProps } from './types';
import { partialNote, splitChartProps, useChart, useElementWidth, type SeriesEntry, type TooltipRow } from './useChart';

/** Mirrors `Trazos.UI.Components.BarChartMode`. */
export type BarChartMode = 'grouped' | 'stacked' | 'stackedPercent';
/** Mirrors `Trazos.UI.Components.ChartOrientation`. */
export type ChartOrientation = 'vertical' | 'horizontal';

export interface BarChartProps extends ChartBaseProps {
  /** Bars side by side, stacked, or stacked to 100 %. Defaults to `'grouped'`. */
  mode?: BarChartMode;
  /** Vertical bars, or horizontal rows for rankings with long names. Defaults to `'vertical'`. */
  orientation?: ChartOrientation;
  /** Draws a dashed reference line at this value, such as a cap. In `stackedPercent` it is a percent. */
  referenceValue?: number;
  /** The label of the reference line. */
  referenceLabel?: string;
}

/** One bar or segment, along the value axis and across the band. */
interface BarSegment {
  category: number;
  entry: SeriesEntry;
  from: number;
  to: number;
  /** Start across the band, in pixels. */
  offset: number;
  thickness: number;
  /** Sits on another segment, so it leaves the gap on its base side. */
  stacked: boolean;
  partial: boolean;
}

function positiveTotal(visible: readonly SeriesEntry[], category: number): number {
  return visible.reduce((sum, entry) => {
    const value = pointAt(entry.series, category).value;
    return value !== null && value > 0 ? sum + value : sum;
  }, 0);
}

function barDomain(
  visible: readonly SeriesEntry[],
  count: number,
  mode: BarChartMode,
  reference: number | undefined,
): ChartDomain {
  let min = 0;
  let max = 0;
  if (mode === 'stackedPercent') {
    max = 100;
  } else {
    for (let i = 0; i < count; i += 1) {
      if (mode === 'stacked') {
        max = Math.max(max, positiveTotal(visible, i));
        continue;
      }
      for (const entry of visible) {
        const value = pointAt(entry.series, i).value;
        if (value === null) continue;
        min = Math.min(min, value);
        max = Math.max(max, value);
      }
    }
  }
  if (reference !== undefined && Number.isFinite(reference)) {
    min = Math.min(min, reference);
    max = Math.max(max, reference);
  }
  return { min, max };
}

function segments(
  visible: readonly SeriesEntry[],
  count: number,
  mode: BarChartMode,
  band: number,
  center: (i: number) => number,
): BarSegment[] {
  const result: BarSegment[] = [];
  for (let i = 0; i < count; i += 1) {
    if (mode === 'grouped') {
      const k = Math.max(1, visible.length);
      const group = Math.min(band * 0.76, k * 40 + (k - 1) * BAR_GAP);
      const thickness = Math.max(1, (group - BAR_GAP * (k - 1)) / k);
      visible.forEach((entry, j) => {
        const point = pointAt(entry.series, i);
        if (point.value === null) return;
        result.push({
          category: i,
          entry,
          from: 0,
          to: point.value,
          offset: center(i) - group / 2 + j * (thickness + BAR_GAP),
          thickness,
          stacked: false,
          partial: !!point.partial,
        });
      });
      continue;
    }
    const thickness = Math.min(band * 0.6, 48);
    const total = positiveTotal(visible, i);
    let sum = 0;
    for (const entry of visible) {
      const point = pointAt(entry.series, i);
      if (point.value === null || point.value <= 0) continue;
      const value = mode === 'stackedPercent' ? (total === 0 ? 0 : (point.value / total) * 100) : point.value;
      result.push({
        category: i,
        entry,
        from: sum,
        to: sum + value,
        offset: center(i) - thickness / 2,
        thickness,
        stacked: sum > 0,
        partial: !!point.partial,
      });
      sum += value;
    }
  }
  return result;
}

/**
 * Bars to compare and to show composition: grouped, stacked or stacked to
 * 100 %, vertical or horizontal, with an optional reference line. The value
 * axis always starts at zero. SVG only, no chart library.
 */
export function BarChart(props: BarChartProps) {
  const { mode = 'grouped', orientation = 'vertical', referenceValue, referenceLabel, ...chartProps } = props;
  const { base, rest } = splitChartProps(chartProps);
  const { ref, width } = useElementWidth();
  const chart = useChart(base, width);
  const { categories } = base;
  const count = categories.length;
  const { active, visible, locale } = chart;
  const horizontal = orientation === 'horizontal';
  const percent = mode === 'stackedPercent';
  const formatAxis = percent ? (value: number) => percentText(value, locale) : chart.formatAxis;
  const domain = barDomain(visible, count, mode, referenceValue);
  const hasReference = referenceValue !== undefined && Number.isFinite(referenceValue);
  const topExtra = horizontal && hasReference && referenceLabel ? 16 : 0;

  const rowHeight = mode === 'grouped' ? Math.max(28, visible.length * 14 + 10) : 32;
  const height = base.height ?? (horizontal ? 8 + topExtra + 24 + Math.max(1, count) * rowHeight : DEFAULT_CHART_HEIGHT);

  const vertical = horizontal ? null : verticalLayout(chart.width, height, domain, categories, formatAxis);
  const sideways = horizontal ? horizontalLayout(chart.width, height, domain, categories, formatAxis, topExtra) : null;
  const band = vertical ? vertical.band : sideways ? sideways.band : 0;
  const center = (i: number) => (vertical ? vertical.center(i) : sideways ? sideways.center(i) : 0);
  const valueAt = (value: number) => (vertical ? vertical.y(value) : sideways ? sideways.x(value) : 0);

  const rows = (category: number): TooltipRow[] => {
    const total = positiveTotal(visible, category);
    const lines: TooltipRow[] = visible.map((entry) => {
      const point = pointAt(entry.series, category);
      let value = chart.pointText(point);
      if (percent && point.value !== null && total > 0) {
        value = `${value} (${percentText((Math.max(0, point.value) / total) * 100, locale, 1)})`;
      }
      return {
        key: entry.series.key,
        name: entry.series.name,
        color: entry.color,
        value,
        note: partialNote(point, chart.localization),
      };
    });
    if (mode !== 'grouped' && visible.length > 1) {
      lines.push({
        key: '__total',
        name: chart.localization.chartTotalText,
        color: '',
        value: chart.formatValue(total),
        note: null,
        total: true,
      });
    }
    return lines;
  };

  const seriesAt = (category: number) =>
    visible.filter((entry) => pointAt(entry.series, category).value !== null).map((entry) => entry.series.key);

  const bars = segments(visible, count, mode, band, center).map((segment) => {
    const a = valueAt(segment.from);
    const b = valueAt(segment.to);
    let start = Math.min(a, b);
    let size = Math.max(1, Math.abs(b - a));
    if (segment.stacked && size > BAR_GAP * 2) {
      // Leaves the gap on the side of the segment below.
      if (horizontal) start += BAR_GAP;
      size -= BAR_GAP;
    }
    const isActive = active?.category === segment.category;
    const focused = isActive && active.seriesKey === segment.entry.series.key;
    const key = segment.entry.series.key;
    return (
      <rect
        key={`${key}-${String(segment.category)}`}
        className={cx(
          'trazos-chart-bar',
          segment.partial && 'trazos-chart-bar-partial',
          isActive && 'trazos-chart-bar-active',
          focused && 'trazos-chart-bar-focused',
          base.onPointClick && 'trazos-chart-bar-clickable',
        )}
        style={{ color: segment.entry.color }}
        data-series={key}
        x={horizontal ? start : segment.offset}
        y={horizontal ? segment.offset : start}
        width={horizontal ? size : segment.thickness}
        height={horizontal ? segment.thickness : size}
        rx={2}
        onMouseEnter={() => {
          chart.setActive({ category: segment.category, seriesKey: key });
        }}
        onClick={() => {
          chart.pick(segment.category, key);
        }}
      />
    );
  });

  let reference = null;
  if (hasReference) {
    const at = valueAt(referenceValue);
    if (vertical) {
      reference = (
        <g className="trazos-chart-reference">
          <line className="trazos-chart-reference-line" x1={vertical.x0} x2={vertical.x1} y1={at} y2={at} />
          {referenceLabel && (
            <g>
              <text className="trazos-chart-reference-label" x={vertical.x1} y={at - 6} textAnchor="end">
                {referenceLabel}
              </text>
            </g>
          )}
        </g>
      );
    } else if (sideways) {
      const half = referenceLabel ? textWidth(referenceLabel) / 2 : 0;
      const anchor = at + half > chart.width - 4 ? 'end' : at - half < sideways.x0 ? 'start' : 'middle';
      reference = (
        <g className="trazos-chart-reference">
          <line className="trazos-chart-reference-line" x1={at} x2={at} y1={sideways.y0} y2={sideways.y1} />
          {referenceLabel && (
            <g>
              <text className="trazos-chart-reference-label" x={at} y={sideways.y0 - 6} textAnchor={anchor}>
                {referenceLabel}
              </text>
            </g>
          )}
        </g>
      );
    }
  }

  const plot = vertical ?? sideways;
  const svg = plot && (
    <>
      {vertical ? <VerticalAxes layout={vertical} /> : sideways ? <HorizontalAxes layout={sideways} /> : null}
      <g className="trazos-chart-hits">
        {categories.map((category, i) => (
          <rect
            key={`${String(i)}-${category}`}
            className="trazos-chart-hit"
            x={horizontal ? plot.x0 : plot.x0 + band * i}
            y={horizontal ? plot.y0 + band * i : plot.y0}
            width={horizontal ? plot.x1 - plot.x0 : band}
            height={horizontal ? band : plot.y1 - plot.y0}
            onMouseEnter={() => {
              chart.setActive({ category: i, seriesKey: null });
            }}
          />
        ))}
      </g>
      <g className={cx('trazos-chart-marks', active && 'trazos-chart-marks-dim')}>{bars}</g>
      {reference}
    </>
  );

  return (
    <ChartFrame
      chart={chart}
      rootRef={ref}
      props={base}
      rest={rest}
      kind="bar"
      categoryAxis={horizontal ? 'y' : 'x'}
      height={height}
      svg={svg}
      rows={rows}
      tooltipStyle={(category) =>
        sideways
          ? horizontalTooltip(chart.width, height, sideways, category)
          : verticalTooltip(chart.width, center(category), vertical ? vertical.y0 : 0)
      }
      seriesAt={seriesAt}
    />
  );
}
