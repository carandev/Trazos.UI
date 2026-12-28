import { useEffect, useId, useRef, useState } from 'react';
import { useTrazosLocalization, type TrazosLocalization } from '../../localization';
import { formatNumber } from '../Format';
import {
  DEFAULT_CHART_WIDTH,
  colorSlots,
  compactNumber,
  fill,
  hasNoValues,
  pointAt,
  slotColor,
} from './chartMath';
import type { ChartBaseProps, ChartPoint, ChartSeries } from './types';

/** A series with what the chart needs to draw it. */
export interface SeriesEntry {
  series: ChartSeries;
  /** Position in the list of series. */
  index: number;
  /** Color slot, or `null` when muted. */
  slot: number | null;
  color: string;
  hidden: boolean;
  /** Highlighted by `emphasizedKeys`. */
  emphasized: boolean;
}

/** The point the pointer or the keyboard is on. `seriesKey` is `null` for the whole category. */
export interface ChartActive {
  category: number;
  seriesKey: string | null;
}

/** One line of the tooltip. */
export interface TooltipRow {
  key: string;
  name: string;
  color: string;
  value: string;
  note: string | null;
  total?: boolean;
}

/** Measures the width of an element, following its resizes. Safari 12 has no ResizeObserver: it follows the window. */
export function useElementWidth() {
  const ref = useRef<HTMLElement | null>(null);
  const [width, setWidth] = useState(DEFAULT_CHART_WIDTH);

  useEffect(() => {
    const element = ref.current;
    if (!element) return undefined;
    let frame = 0;
    const measure = () => {
      frame = 0;
      const next = Math.round(element.getBoundingClientRect().width);
      if (next > 0) setWidth(next);
    };
    const schedule = () => {
      if (frame === 0) frame = requestAnimationFrame(measure);
    };
    measure();
    if (typeof ResizeObserver !== 'undefined') {
      const observer = new ResizeObserver(schedule);
      observer.observe(element);
      return () => {
        observer.disconnect();
        cancelAnimationFrame(frame);
      };
    }
    window.addEventListener('resize', schedule);
    return () => {
      window.removeEventListener('resize', schedule);
      cancelAnimationFrame(frame);
    };
  }, []);

  return { ref, width };
}

/** The props of a chart, split into the chart's own and the attributes of the root element. */
export function splitChartProps<P extends ChartBaseProps>(props: P) {
  const {
    title,
    hideTitle,
    description,
    summary,
    categories,
    series,
    valueFormat,
    axisFormat,
    axisPrefix,
    axisSuffix,
    emphasizedKeys,
    height,
    loading,
    emptyText,
    emptyContent,
    categoryLabel,
    showTable,
    defaultShowTable,
    onShowTableChange,
    showTableToggle,
    onPointClick,
    locale,
    ...rest
  } = props;
  const base: ChartBaseProps = {
    title,
    hideTitle,
    description,
    summary,
    categories,
    series,
    valueFormat,
    axisFormat,
    axisPrefix,
    axisSuffix,
    emphasizedKeys,
    height,
    loading,
    emptyText,
    emptyContent,
    categoryLabel,
    showTable,
    defaultShowTable,
    onShowTableChange,
    showTableToggle,
    onPointClick,
    locale,
  };
  return { base, rest };
}

/** The state and the texts every chart shares. */
export function useChart(props: ChartBaseProps, width: number) {
  const { localization, locale: providerLocale } = useTrazosLocalization();
  const locale = props.locale ?? providerLocale;
  const id = `trazos-chart-${useId().replace(/[^a-zA-Z0-9_-]/g, '')}`;
  const [hiddenKeys, setHiddenKeys] = useState<readonly string[]>([]);
  const [active, setActive] = useState<ChartActive | null>(null);
  const [announcement, setAnnouncement] = useState('');
  const [innerShowTable, setInnerShowTable] = useState(props.defaultShowTable ?? false);
  const showTable = props.showTable ?? innerShowTable;

  const slots = colorSlots(props.series, props.emphasizedKeys);
  const emphasizedSet = new Set(props.emphasizedKeys ?? []);
  const entries: SeriesEntry[] = props.series.map((series, index) => {
    const slot = slots[index] ?? null;
    return {
      series,
      index,
      slot,
      color: slotColor(slot),
      hidden: hiddenKeys.includes(series.key),
      emphasized: emphasizedSet.has(series.key),
    };
  });
  const visible = entries.filter((entry) => !entry.hidden);
  const categories = props.categories;

  const formatValue = (value: number) =>
    props.valueFormat ? props.valueFormat(value) : formatNumber(value, { locale, maximumDecimals: 2 });
  const formatAxis = (value: number) =>
    props.axisFormat
      ? props.axisFormat(value)
      : `${props.axisPrefix ?? ''}${compactNumber(value, locale, localization)}${props.axisSuffix ?? ''}`;

  const toggleSeries = (key: string) => {
    setHiddenKeys((current) => {
      if (current.includes(key)) return current.filter((item) => item !== key);
      // The last visible series stays: a chart with nothing to draw says nothing.
      if (props.series.filter((item) => !current.includes(item.key)).length <= 1) return current;
      return [...current, key];
    });
  };

  const toggleTable = () => {
    const next = !showTable;
    if (props.showTable === undefined) setInnerShowTable(next);
    props.onShowTableChange?.(next);
  };

  const pointText = (point: ChartPoint) => (point.value === null ? '—' : formatValue(point.value));

  /** The series of a click: the one given, or the first visible one with a value. */
  const pick = (category: number, seriesKey: string | null) => {
    if (!props.onPointClick) return;
    const entry =
      seriesKey !== null
        ? visible.find((item) => item.series.key === seriesKey)
        : visible.find((item) => pointAt(item.series, category).value !== null);
    if (!entry) return;
    const point = pointAt(entry.series, category);
    if (point.value === null) return;
    props.onPointClick({ categoryIndex: category, category: categories[category] ?? '', series: entry.series, point });
  };

  const summary =
    props.summary ??
    fill(
      localization.chartSummaryFormat,
      props.series.length,
      categories.length,
      categories[0] ?? '',
      categories[categories.length - 1] ?? '',
    );

  return {
    id,
    width,
    localization,
    locale,
    entries,
    visible,
    active,
    setActive,
    announcement,
    setAnnouncement,
    showTable,
    toggleTable,
    toggleSeries,
    formatValue,
    formatAxis,
    pointText,
    pick,
    summary,
    empty: props.series.length === 0 || hasNoValues(props.series, categories.length),
  };
}

export type ChartState = ReturnType<typeof useChart>;

/** The partial note of a point, or `null`. */
export function partialNote(point: ChartPoint, localization: TrazosLocalization): string | null {
  if (!point.partial) return null;
  return point.note ?? localization.chartPartialText;
}
