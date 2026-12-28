import type { ComponentPropsWithoutRef, ReactNode } from 'react';

/** One value of a series. Mirrors `Trazos.UI.Components.ChartPoint`. */
export interface ChartPoint {
  /** The value. `null` leaves a gap: a line is cut there and no bar is drawn. */
  value: number | null;
  /**
   * The value is not final yet, such as the month in progress. The line reaches
   * it dashed with a hollow marker, and a bar is drawn lighter.
   */
  partial?: boolean;
  /** Explains a partial value in the tooltip and the table. */
  note?: string;
}

/** A point given as a plain number, `null` or a full point. */
export type ChartPointInput = ChartPoint | number | null;

/** One series of a chart. Mirrors `Trazos.UI.Components.ChartSeries`. */
export interface ChartSeries {
  /** Stable key: the color, the emphasis and the hidden state follow it. */
  key: string;
  /** The name of the legend, the tooltip and the table. */
  name: string;
  /** One point per category, in the order of the categories. Missing points are gaps. */
  points: readonly ChartPointInput[];
}

/** What a click or Enter on a point or a bar reports. Mirrors `ChartPointClick`. */
export interface ChartPointClick {
  categoryIndex: number;
  category: string;
  series: ChartSeries;
  point: ChartPoint;
}

/** The props every chart shares. */
export interface ChartBaseProps extends Omit<ComponentPropsWithoutRef<'figure'>, 'title' | 'children'> {
  /** Title of the chart, also its accessible name. */
  title: string;
  /** Shows the title to screen readers only, such as inside a card that already names the chart. */
  hideTitle?: boolean;
  /** A line under the title. */
  description?: string;
  /** What the chart says, for screen readers. Defaults to a summary of the series and the categories. */
  summary?: string;
  /** The labels of the categories, such as the months. */
  categories: readonly string[];
  series: readonly ChartSeries[];
  /** Writes a value in full, for the tooltip and the table. Defaults to the number of the locale. */
  valueFormat?: (value: number) => string;
  /** Writes a value of the axis. Defaults to a compact number such as 12 M, with `axisPrefix` and `axisSuffix`. */
  axisFormat?: (value: number) => string;
  /** Goes before the compact numbers of the axis, such as `'$ '`. */
  axisPrefix?: string;
  /** Goes after the compact numbers of the axis, such as `' h'`. */
  axisSuffix?: string;
  /** Keys of the series to highlight: they keep their colors and the rest turns gray. */
  emphasizedKeys?: readonly string[];
  /** Height of the plot, in pixels. */
  height?: number;
  /** Shows a placeholder while the data loads. */
  loading?: boolean;
  /** Text of the empty state, when no series has a value. */
  emptyText?: string;
  /** Extra content of the empty state, such as an action. */
  emptyContent?: ReactNode;
  /** Header of the column of categories in the table. */
  categoryLabel?: string;
  /** Controlled: whether the table with the data shows. */
  showTable?: boolean;
  defaultShowTable?: boolean;
  onShowTableChange?: (show: boolean) => void;
  /** Shows the button that shows and hides the table. Defaults to `true`. */
  showTableToggle?: boolean;
  /** Called on a click or Enter on a point or a bar. */
  onPointClick?: (click: ChartPointClick) => void;
  /** BCP 47 locale of the numbers. Defaults to the locale of the localization provider. */
  locale?: string;
}
