/**
 * The math every chart shares: the value domain, the ticks of the axis, the
 * compact numbers of the axis, the colors of the series and how many category
 * labels fit. Mirrors `Trazos.UI.Components.ChartMath`, so both stacks draw the
 * same chart from the same data.
 */
import type { TrazosLocalization } from '../../localization';
import type { ChartPoint, ChartPointInput, ChartSeries } from './types';

/** Width used before the chart could measure its container. */
export const DEFAULT_CHART_WIDTH = 640;
/** Height of the plot when the app sets none. */
export const DEFAULT_CHART_HEIGHT = 280;
/** Font size of the axis labels, in pixels. */
export const AXIS_FONT_SIZE = 12;
/** Average width of one character of the axis labels, used to estimate how much text fits. */
export const CHAR_WIDTH = 6.6;
/** The number of series colors. Past it a series is drawn muted. */
export const SERIES_COLORS = 5;
/** Separation between the bars of a group and between stacked segments, in pixels. */
export const BAR_GAP = 2;

export interface ChartDomain {
  min: number;
  max: number;
}

/** Normalizes one point given as a number, `null` or a full point. */
export function toPoint(input: ChartPointInput | undefined): ChartPoint {
  if (input === undefined || input === null) return { value: null };
  if (typeof input === 'number') return { value: Number.isFinite(input) ? input : null };
  return input.value !== null && !Number.isFinite(input.value) ? { ...input, value: null } : input;
}

/** The point of a series at a category; missing points are empty. */
export function pointAt(series: ChartSeries, index: number): ChartPoint {
  return toPoint(series.points[index]);
}

/** Whether no series has a single value, so the chart shows its empty state. */
export function hasNoValues(series: readonly ChartSeries[], categories: number): boolean {
  for (const item of series) {
    for (let i = 0; i < categories; i += 1) {
      if (pointAt(item, i).value !== null) return false;
    }
  }
  return true;
}

/** A round step for an axis: 1, 2, 2.5 or 5 times a power of ten. */
export function niceStep(rough: number): number {
  if (!(rough > 0)) return 1;
  const power = Math.pow(10, Math.floor(Math.log10(rough)));
  const fraction = rough / power;
  const nice = fraction <= 1 ? 1 : fraction <= 2 ? 2 : fraction <= 2.5 ? 2.5 : fraction <= 5 ? 5 : 10;
  return nice * power;
}

/** Removes the floating point noise of a tick, such as 0.30000000000000004. */
function clean(value: number): number {
  const rounded = Number(value.toPrecision(12));
  return Object.is(rounded, -0) ? 0 : rounded;
}

/**
 * The ticks of a value axis: round numbers that cover the domain, about `count`
 * of them. The first and the last tick are the ends of the axis.
 */
export function niceTicks(domain: ChartDomain, count: number): number[] {
  let { min, max } = domain;
  if (min === max) {
    if (min === 0) {
      max = 1;
    } else if (min > 0) {
      min = 0;
    } else {
      max = 0;
    }
  }
  const step = niceStep((max - min) / Math.max(1, count));
  const first = Math.floor(clean(min / step)) * step;
  const last = Math.ceil(clean(max / step)) * step;
  const ticks: number[] = [];
  const total = Math.round((last - first) / step);
  for (let i = 0; i <= total; i += 1) ticks.push(clean(first + i * step));
  return ticks;
}

/** How many ticks fit along an axis of the given length. */
export function tickCount(length: number, spacing: number): number {
  return Math.max(2, Math.min(6, Math.floor(length / spacing)));
}

/** Estimated width of a text of the axis, in pixels. */
export function textWidth(text: string): number {
  return text.length * CHAR_WIDTH;
}

/** Shortens a text to the width it has, with an ellipsis. */
export function fitText(text: string, width: number): string {
  const chars = Math.floor(width / CHAR_WIDTH);
  if (text.length <= chars) return text;
  if (chars <= 1) return '…';
  return `${text.slice(0, chars - 1)}…`;
}

/** Every how many categories a label shows, so labels never overlap. */
export function labelStep(labels: readonly string[], band: number): number {
  if (band <= 0) return Math.max(1, labels.length);
  const widest = labels.reduce((max, label) => Math.max(max, textWidth(label)), 0);
  return Math.max(1, Math.ceil((widest + 8) / band));
}

/**
 * The color slot of each series: its position among the series while nothing
 * is emphasized, or its position among the emphasized ones. Hiding a series
 * never moves the others because the slot comes from the full list. `null`
 * means muted: a series that is not emphasized, or past the fifth color.
 */
export function colorSlots(series: readonly ChartSeries[], emphasized: readonly string[] | undefined): (number | null)[] {
  const keys = new Set(emphasized ?? []);
  const anyEmphasized = series.some((item) => keys.has(item.key));
  let rank = 0;
  return series.map((item, index) => {
    if (!anyEmphasized) return index < SERIES_COLORS ? index : null;
    if (!keys.has(item.key)) return null;
    const slot = rank;
    rank += 1;
    return slot < SERIES_COLORS ? slot : null;
  });
}

/** The CSS color of a slot. */
export function slotColor(slot: number | null): string {
  return slot === null ? 'var(--trazos-chart-muted)' : `var(--trazos-chart-${String(slot + 1)})`;
}

/** Fills a format such as "{0} mil" with a value. */
export function fill(format: string, ...values: (string | number)[]): string {
  return format.replace(/\{(\d+)\}/g, (match, index: string) => {
    const value = values[Number(index)];
    return value === undefined ? match : String(value);
  });
}

/**
 * A short number for an axis: 12 M, 500 mil, 2,5 K. Intl's compact notation is
 * not used because Safari 12 lacks it, and because the texts come from the
 * localization, like in Blazor.
 */
export function compactNumber(value: number, locale: string | undefined, localization: TrazosLocalization): string {
  const abs = Math.abs(value);
  const units: [number, string][] = [
    [1e9, localization.chartBillionsFormat],
    [1e6, localization.chartMillionsFormat],
    [1e3, localization.chartThousandsFormat],
  ];
  for (const [size, format] of units) {
    if (abs >= size) {
      const scaled = value / size;
      const digits = Math.abs(scaled) < 10 ? 2 : Math.abs(scaled) < 100 ? 1 : 0;
      return fill(format, new Intl.NumberFormat(locale, { maximumFractionDigits: digits }).format(scaled));
    }
  }
  return new Intl.NumberFormat(locale, { maximumFractionDigits: 2 }).format(value);
}

/** A percent of the 100 % stacked bars: 40 %. */
export function percentText(value: number, locale: string | undefined, digits = 0): string {
  return new Intl.NumberFormat(locale, { style: 'percent', maximumFractionDigits: digits }).format(value / 100);
}

/** Maps a value of the domain to a pixel between `from` (the low end) and `to`. */
export function scale(value: number, ticks: readonly number[], from: number, to: number): number {
  const low = ticks[0] ?? 0;
  const high = ticks[ticks.length - 1] ?? 1;
  if (high === low) return from;
  return from + ((value - low) / (high - low)) * (to - from);
}
