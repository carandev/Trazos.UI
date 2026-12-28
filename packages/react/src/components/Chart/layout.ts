/**
 * Where the plot, the axes and the categories go for a measured width. Mirrors
 * `Trazos.UI.Components.ChartLayout`.
 */
import type { CSSProperties } from 'react';
import { fitText, labelStep, niceTicks, scale, textWidth, tickCount, type ChartDomain } from './chartMath';

/** Categories along the x axis and values along the y axis. */
export interface VerticalLayout {
  x0: number;
  x1: number;
  y0: number;
  y1: number;
  /** Width of the band of one category. */
  band: number;
  ticks: number[];
  tickLabels: string[];
  /** Every how many categories a label shows. */
  step: number;
  /** The category labels, shortened to the width they have. */
  labels: string[];
  center: (index: number) => number;
  y: (value: number) => number;
}

/** Categories along the y axis and values along the x axis. */
export interface HorizontalLayout {
  x0: number;
  x1: number;
  y0: number;
  y1: number;
  /** Height of the band of one category. */
  band: number;
  ticks: number[];
  tickLabels: string[];
  labels: string[];
  center: (index: number) => number;
  x: (value: number) => number;
}

export function verticalLayout(
  width: number,
  height: number,
  domain: ChartDomain,
  categories: readonly string[],
  formatAxis: (value: number) => string,
): VerticalLayout {
  const y0 = 12;
  const y1 = Math.max(y0 + 20, height - 28);
  const ticks = niceTicks(domain, tickCount(y1 - y0, 48));
  const tickLabels = ticks.map(formatAxis);
  const x0 = Math.max(28, Math.ceil(Math.max(...tickLabels.map(textWidth)) + 10));
  const x1 = Math.max(x0 + 20, width - 12);
  const count = Math.max(1, categories.length);
  const band = (x1 - x0) / count;
  const step = labelStep(categories, band);
  const labels = categories.map((label) => fitText(label, band * step - 4));
  return {
    x0,
    x1,
    y0,
    y1,
    band,
    ticks,
    tickLabels,
    step,
    labels,
    center: (index) => x0 + band * (index + 0.5),
    y: (value) => scale(value, ticks, y1, y0),
  };
}

export function horizontalLayout(
  width: number,
  height: number,
  domain: ChartDomain,
  categories: readonly string[],
  formatAxis: (value: number) => string,
  topExtra: number,
): HorizontalLayout {
  const y0 = 8 + topExtra;
  const y1 = Math.max(y0 + 20, height - 24);
  const widestCategory = Math.max(0, ...categories.map(textWidth));
  const x0 = Math.round(Math.max(40, Math.min(widestCategory + 12, width * 0.4)));
  const roughLabel = Math.max(textWidth(formatAxis(domain.max)), textWidth(formatAxis(domain.min)));
  const roughRight = Math.max(16, roughLabel / 2 + 4);
  const ticks = niceTicks(domain, tickCount(width - x0 - roughRight, roughLabel + 24));
  const tickLabels = ticks.map(formatAxis);
  const right = Math.max(16, textWidth(tickLabels[tickLabels.length - 1] ?? '') / 2 + 4);
  const x1 = Math.max(x0 + 20, width - right);
  const count = Math.max(1, categories.length);
  const band = (y1 - y0) / count;
  const labels = categories.map((label) => fitText(label, x0 - 10));
  return {
    x0,
    x1,
    y0,
    y1,
    band,
    ticks,
    tickLabels,
    labels,
    center: (index) => y0 + band * (index + 0.5),
    x: (value) => scale(value, ticks, x0, x1),
  };
}

/** Puts the tooltip beside a category of a vertical chart, on the side with more room. */
export function verticalTooltip(width: number, x: number, top: number): CSSProperties {
  return x <= width / 2
    ? { left: Math.round(x + 12), top, maxWidth: Math.round(width - x - 24) }
    : { right: Math.round(width - x + 12), top, maxWidth: Math.round(x - 24) };
}

/** Puts the tooltip under or over a row of a horizontal chart, on the side with more room. */
export function horizontalTooltip(width: number, height: number, layout: HorizontalLayout, index: number): CSSProperties {
  const y = layout.center(index);
  const offset = Math.round(layout.band / 2 + 4);
  const left = layout.x0 + 8;
  const maxWidth = Math.round(width - left - 16);
  return y <= height / 2
    ? { left, top: Math.round(y + offset), maxWidth }
    : { left, bottom: Math.round(height - y + offset), maxWidth };
}
