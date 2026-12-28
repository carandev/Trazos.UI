import type { ComponentPropsWithoutRef, CSSProperties, KeyboardEvent, ReactNode, RefObject } from 'react';
import { cx } from '../../internal/cx';
import { EmptyState } from '../EmptyState';
import { Skeleton } from '../Skeleton';
import { VisuallyHidden } from '../VisuallyHidden';
import { pointAt } from './chartMath';
import type { ChartBaseProps } from './types';
import { partialNote, type ChartState, type TooltipRow } from './useChart';
import './Chart.css';

export interface ChartFrameProps {
  chart: ChartState;
  /** The root element, measured by the chart. */
  rootRef: RefObject<HTMLElement | null>;
  props: ChartBaseProps;
  /** Attributes of the root element. */
  rest: Omit<ComponentPropsWithoutRef<'figure'>, 'title' | 'children'>;
  /** `line` or `bar`, for the class of the root and the swatches of the legend. */
  kind: 'line' | 'bar';
  /** The arrow keys that move between categories: left and right, or up and down. */
  categoryAxis: 'x' | 'y';
  height: number;
  /** The marks, the axes and the grid, inside the SVG. */
  svg: ReactNode;
  /** The lines of the tooltip of a category. */
  rows: (category: number) => TooltipRow[];
  /** Where the tooltip of the active category goes. */
  tooltipStyle: (category: number) => CSSProperties;
  /** The keys of the series the keyboard can stop on at a category. */
  seriesAt: (category: number) => string[];
}

function rowText(row: TooltipRow): string {
  return `${row.name} ${row.value}${row.note ? ` (${row.note})` : ''}`;
}

/** The parts every chart shares: title, legend, plot, tooltip, keyboard, table, loading and empty states. */
export function ChartFrame({ chart, rootRef, props, rest, kind, categoryAxis, height, svg, rows, tooltipStyle, seriesAt }: ChartFrameProps) {
  const {
    title,
    hideTitle = false,
    description,
    categories,
    emptyText,
    emptyContent,
    categoryLabel,
    showTableToggle = true,
    loading = false,
  } = props;
  const { className, ...attributes } = rest;
  const { localization, active, entries, visible } = chart;
  const titleId = `${chart.id}-title`;
  const summaryId = `${chart.id}-summary`;
  const tableId = `${chart.id}-table`;

  const announceCategory = (category: number) => {
    const label = categories[category] ?? '';
    chart.setAnnouncement(`${label}: ${rows(category).map(rowText).join('; ')}`);
  };

  const handleKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    const count = categories.length;
    if (count === 0) return;
    const nextCategory = categoryAxis === 'x' ? 'ArrowRight' : 'ArrowDown';
    const previousCategory = categoryAxis === 'x' ? 'ArrowLeft' : 'ArrowUp';
    const nextSeries = categoryAxis === 'x' ? 'ArrowDown' : 'ArrowRight';
    const previousSeries = categoryAxis === 'x' ? 'ArrowUp' : 'ArrowLeft';
    const current = active?.category;

    const moveTo = (category: number) => {
      const keys = seriesAt(category);
      const seriesKey = active?.seriesKey != null && keys.includes(active.seriesKey) ? active.seriesKey : null;
      chart.setActive({ category, seriesKey });
      announceCategory(category);
    };

    switch (event.key) {
      case nextCategory:
        moveTo(current === undefined ? 0 : Math.min(count - 1, current + 1));
        break;
      case previousCategory:
        moveTo(current === undefined ? count - 1 : Math.max(0, current - 1));
        break;
      case 'Home':
        moveTo(0);
        break;
      case 'End':
        moveTo(count - 1);
        break;
      case nextSeries:
      case previousSeries: {
        const category = current ?? 0;
        const keys = seriesAt(category);
        if (keys.length === 0) {
          moveTo(category);
          break;
        }
        const at = active?.seriesKey != null ? keys.indexOf(active.seriesKey) : -1;
        const step = event.key === nextSeries ? 1 : -1;
        const index = at < 0 ? (step > 0 ? 0 : keys.length - 1) : (at + step + keys.length) % keys.length;
        const seriesKey = keys[index] ?? null;
        chart.setActive({ category, seriesKey });
        const row = rows(category).find((item) => item.key === seriesKey);
        chart.setAnnouncement(`${categories[category] ?? ''}, ${row ? rowText(row) : ''}`);
        break;
      }
      case 'Enter':
      case ' ':
        if (!active) return;
        chart.pick(active.category, active.seriesKey);
        break;
      case 'Escape':
        if (!active) return;
        chart.setActive(null);
        break;
      default:
        return;
    }
    event.preventDefault();
  };

  const activeRows = active ? rows(active.category) : [];
  const body = (() => {
    if (loading) {
      return <Skeleton variant="rounded" height={`${String(height)}px`} className="trazos-chart-skeleton" />;
    }
    if (chart.empty) {
      return (
        <EmptyState compact title={emptyText ?? localization.chartEmptyText} actions={emptyContent} className="trazos-chart-empty" />
      );
    }
    return (
      <>
        {entries.length >= 2 && (
          <ul className="trazos-chart-legend" aria-label={localization.chartLegendLabel}>
            {entries.map((entry) => (
              <li key={entry.series.key}>
                <button
                  type="button"
                  className={cx('trazos-chart-legend-item', entry.hidden && 'trazos-chart-legend-item-off')}
                  aria-pressed={!entry.hidden}
                  disabled={!entry.hidden && visible.length <= 1}
                  onClick={() => {
                    chart.toggleSeries(entry.series.key);
                  }}
                >
                  <span
                    className={cx('trazos-chart-swatch', kind === 'line' && 'trazos-chart-swatch-line')}
                    style={{ backgroundColor: entry.color }}
                    aria-hidden="true"
                  />
                  {entry.series.name}
                </button>
              </li>
            ))}
          </ul>
        )}

        {/* One tab stop for the whole plot; the arrow keys move through the data and a live
            region reads each point, the same text as the tooltip. */}
        {/* eslint-disable-next-line jsx-a11y/no-noninteractive-element-interactions */}
        <div
          className="trazos-chart-plot"
          // eslint-disable-next-line jsx-a11y/no-noninteractive-tabindex
          tabIndex={0}
          role="group"
          aria-labelledby={titleId}
          aria-describedby={summaryId}
          onKeyDown={handleKeyDown}
          onMouseLeave={() => {
            chart.setActive(null);
          }}
          onBlur={() => {
            chart.setActive(null);
          }}
        >
          <svg
            className="trazos-chart-svg"
            width="100%"
            height={height}
            viewBox={`0 0 ${String(chart.width)} ${String(height)}`}
            aria-hidden="true"
            focusable="false"
          >
            {svg}
          </svg>
          {active && activeRows.length > 0 && (
            <div className="trazos-chart-tooltip" style={tooltipStyle(active.category)} aria-hidden="true">
              <p className="trazos-chart-tooltip-title">{categories[active.category]}</p>
              <ul className="trazos-chart-tooltip-rows">
                {activeRows.map((row) => (
                  <li
                    key={row.key}
                    className={cx(
                      'trazos-chart-tooltip-row',
                      row.key === active.seriesKey && 'trazos-chart-tooltip-row-active',
                      row.total && 'trazos-chart-tooltip-row-total',
                    )}
                  >
                    {!row.total && <span className="trazos-chart-swatch" style={{ backgroundColor: row.color }} />}
                    <span className="trazos-chart-tooltip-name">{row.name}</span>
                    <span className="trazos-chart-tooltip-value">{row.value}</span>
                    {row.note && <span className="trazos-chart-tooltip-note">{row.note}</span>}
                  </li>
                ))}
              </ul>
            </div>
          )}
        </div>
        <VisuallyHidden id={summaryId}>
          {chart.summary} {localization.chartKeyboardHint}
        </VisuallyHidden>
        <VisuallyHidden aria-live="polite">{chart.announcement}</VisuallyHidden>
      </>
    );
  })();

  return (
    <figure
      {...attributes}
      ref={rootRef}
      className={cx('trazos-chart', `trazos-chart-kind-${kind}`, className)}
      aria-labelledby={titleId}
    >
      <figcaption className="trazos-chart-header">
        <span className="trazos-chart-heading">
          {hideTitle ? (
            <VisuallyHidden id={titleId}>{title}</VisuallyHidden>
          ) : (
            <span id={titleId} className="trazos-chart-title">
              {title}
            </span>
          )}
          {description && <span className="trazos-chart-description">{description}</span>}
        </span>
        {showTableToggle && !loading && !chart.empty && (
          <button
            type="button"
            className="trazos-chart-table-toggle"
            aria-expanded={chart.showTable}
            aria-controls={tableId}
            onClick={chart.toggleTable}
          >
            {chart.showTable ? localization.chartHideTableText : localization.chartShowTableText}
          </button>
        )}
      </figcaption>

      {body}

      {chart.showTable && !loading && !chart.empty && (
        <div className="trazos-chart-table-wrap" id={tableId}>
          <table className="trazos-chart-table">
            <caption>
              <VisuallyHidden>{title}</VisuallyHidden>
            </caption>
            <thead>
              <tr>
                <th scope="col">{categoryLabel ?? localization.chartCategoryLabel}</th>
                {entries.map((entry) => (
                  <th scope="col" key={entry.series.key}>
                    {entry.series.name}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {categories.map((category, index) => (
                <tr key={`${String(index)}-${category}`}>
                  <th scope="row">{category}</th>
                  {entries.map((entry) => {
                    const point = pointAt(entry.series, index);
                    const note = partialNote(point, localization);
                    return (
                      <td key={entry.series.key}>
                        {chart.pointText(point)}
                        {note && <span className="trazos-chart-table-note">{note}</span>}
                      </td>
                    );
                  })}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </figure>
  );
}
