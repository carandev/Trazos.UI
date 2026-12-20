import { useLayoutEffect, useState, type KeyboardEvent, type RefObject } from 'react';
import { cx } from '../../internal/cx';
import { useTrazosLocalization } from '../../localization';
import {
  addDays,
  addMonths,
  capitalize,
  firstYearOfPage,
  formatIso,
  lastOfMonth,
  monthWeeks,
  todayIso,
  weekdayIndex,
  withYearMonth,
  yearPageRows,
  yearRows,
} from './calendar';
import { usePopover } from './usePopover';

/** A shortcut of the calendar of a range, such as "Last 7 days". */
export interface DateRangePreset {
  /** Text of the button. */
  label: string;
  /** The two dates of the range for a given day, `today` in the time zone of the user. All `'yyyy-MM-dd'`. */
  range: (today: string) => { start: string; end: string };
}

export interface DatePickerPopupProps {
  id: string;
  label: string;
  trigger: RefObject<HTMLElement | null>;
  value: string | null;
  min: string | undefined;
  max: string | undefined;
  monthOnly: boolean;
  locale: string;
  /** 0 is Sunday, 1 is Monday. */
  firstDayOfWeek: number;
  isDateDisabled?: ((date: string) => boolean) | undefined;
  /** Picks two dates, a start and an end, instead of one. */
  range?: boolean;
  rangeStart?: string | null;
  rangeEnd?: string | null;
  presets?: readonly DateRangePreset[] | undefined;
  onPick?: (iso: string) => void;
  onPickRange?: (start: string, end: string) => void;
  onClose: (returnFocus: boolean) => void;
}

type View = 'days' | 'months' | 'years';

const CELLS_PER_ROW = 3;
const YEARS_PER_PAGE = 12;

const paths = {
  previousYear: 'm18.75 4.5-7.5 7.5 7.5 7.5m-6-15L5.25 12l7.5 7.5',
  previousMonth: 'M15.75 19.5 8.25 12l7.5-7.5',
  nextMonth: 'm8.25 4.5 7.5 7.5-7.5 7.5',
  nextYear: 'm5.25 4.5 7.5 7.5-7.5 7.5m6-15 7.5 7.5-7.5 7.5',
};

/**
 * The calendar of a culture-aware DateInput and of a DateRangeInput. The title opens the months of the
 * year, and then a page of years. The arrows move by day and by week, Home and End go to the edges of
 * the week, Page Up and Page Down change the month (the year with Shift), Enter or Space picks the day
 * and Escape closes. In the months and the years the arrows move by cell and Page Up and Page Down by
 * page. With `range` the first click picks the start and the second the end.
 */
export function DatePickerPopup({
  id,
  label,
  trigger,
  value,
  min,
  max,
  monthOnly,
  locale,
  firstDayOfWeek,
  isDateDisabled,
  range = false,
  rangeStart = null,
  rangeEnd = null,
  presets,
  onPick,
  onPickRange,
  onClose,
}: DatePickerPopupProps) {
  const { localization } = useTrazosLocalization();
  const baseView: View = monthOnly ? 'months' : 'days';
  const normalize = (iso: string) => (monthOnly ? `${iso.slice(0, 7)}-01` : iso.slice(0, 10));
  const lower = min ? normalize(min) : undefined;
  const upper = max ? normalize(max) : undefined;
  /** Whether a value of the field, a day or a month in month mode, can be picked. */
  const isAllowed = (iso: string) =>
    (lower === undefined || iso >= lower) &&
    (upper === undefined || iso <= upper) &&
    (monthOnly || !isDateDisabled?.(iso));
  const overlaps = (first: string, last: string) =>
    (min === undefined || last >= min.slice(0, 10)) && (max === undefined || first <= max.slice(0, 10));
  const clamp = (iso: string) =>
    lower !== undefined && iso < lower ? lower : upper !== undefined && iso > upper ? upper : iso;

  const today = todayIso();
  const selected = value ? normalize(value) : null;
  // `moved` counts the moves that take the focus: opening, the keyboard and a change of view.
  const [{ focused, moved, view }, setPosition] = useState<{ focused: string; moved: number; view: View }>(() => ({
    focused: clamp(normalize(value ?? rangeStart ?? today)),
    moved: 0,
    view: baseView,
  }));
  const [anchor, setAnchor] = useState<string | null>(null);
  const [hover, setHover] = useState<string | null>(null);
  const inBaseView = view === baseView;

  const popup = usePopover<HTMLDivElement>(trigger, () => {
    onClose(false);
  });

  useLayoutEffect(() => {
    popup.current?.querySelector<HTMLElement>('.trazos-date-picker-grid [tabindex="0"]')?.focus();
  }, [moved, popup]);

  const sameCell = (a: string, b: string) =>
    view === 'days' ? a === b : view === 'months' ? a.slice(0, 7) === b.slice(0, 7) : a.slice(0, 4) === b.slice(0, 4);

  const isCellAllowed = (iso: string) => {
    if (inBaseView) return isAllowed(iso);
    if (view === 'months') return overlaps(iso, lastOfMonth(iso));
    return overlaps(iso, `${iso.slice(0, 4)}-12-31`);
  };

  /** The highlighted range: the one being picked, or the current one of the field. */
  const highlight = ((): [string, string] | null => {
    if (anchor !== null) {
      const other = hover ?? anchor;
      return other < anchor ? [other, anchor] : [anchor, other];
    }
    if (rangeStart && rangeEnd && rangeStart <= rangeEnd) return [normalize(rangeStart), normalize(rangeEnd)];
    return rangeStart ? [normalize(rangeStart), normalize(rangeStart)] : null;
  })();
  const inHighlight = (iso: string) => highlight !== null && iso >= highlight[0] && iso <= highlight[1];

  const isSelected = (iso: string) => {
    if (!inBaseView) {
      const current = value ?? rangeStart;
      return Boolean(current) && sameCell(iso, current as string);
    }
    return range ? inHighlight(iso) : iso === selected;
  };

  const move = (target: string, nextView: View = view) => {
    setPosition((p) => ({ focused: clamp(target), moved: p.moved + 1, view: nextView }));
    if (anchor !== null && nextView === baseView) setHover(clamp(target));
  };

  const shift = (months: number) => {
    setPosition((p) => ({ ...p, focused: clamp(addMonths(p.focused, months)) }));
  };

  const keyTarget = (key: string, shiftKey: boolean): string | undefined => {
    if (view === 'days') {
      const weekday = weekdayIndex(focused, firstDayOfWeek);
      switch (key) {
        case 'ArrowLeft':
          return addDays(focused, -1);
        case 'ArrowRight':
          return addDays(focused, 1);
        case 'ArrowUp':
          return addDays(focused, -7);
        case 'ArrowDown':
          return addDays(focused, 7);
        case 'Home':
          return addDays(focused, -weekday);
        case 'End':
          return addDays(focused, 6 - weekday);
        case 'PageUp':
          return addMonths(focused, shiftKey ? -12 : -1);
        case 'PageDown':
          return addMonths(focused, shiftKey ? 12 : 1);
        default:
          return undefined;
      }
    }
    // A cell is a month or a year.
    const unit = view === 'months' ? 1 : 12;
    const index = view === 'months' ? Number(focused.slice(5, 7)) - 1 : Number(focused.slice(0, 4)) - firstYearOfPage(focused);
    switch (key) {
      case 'ArrowLeft':
        return addMonths(focused, -unit);
      case 'ArrowRight':
        return addMonths(focused, unit);
      case 'ArrowUp':
        return addMonths(focused, -CELLS_PER_ROW * unit);
      case 'ArrowDown':
        return addMonths(focused, CELLS_PER_ROW * unit);
      case 'Home':
        return addMonths(focused, -index * unit);
      case 'End':
        return addMonths(focused, (11 - index) * unit);
      case 'PageUp':
        return addMonths(focused, -12 * unit);
      case 'PageDown':
        return addMonths(focused, 12 * unit);
      default:
        return undefined;
    }
  };

  const handleKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    if (event.key === 'Escape') {
      // Only the calendar closes, not a modal around it.
      event.stopPropagation();
      onClose(true);
      return;
    }
    const target = keyTarget(event.key, event.shiftKey);
    if (target === undefined) return;
    event.preventDefault();
    move(target);
  };

  const pickRange = (first: string, second: string) => {
    const [start, end] = second < first ? [second, first] : [first, second];
    onPickRange?.(normalize(start), normalize(end));
  };

  const pickCell = (iso: string) => {
    if (!isCellAllowed(iso)) return;
    if (!inBaseView) {
      // A month or a year opens the next level, keeping the rest of the focused date.
      const year = Number(iso.slice(0, 4));
      const month = view === 'months' ? Number(iso.slice(5, 7)) : Number(focused.slice(5, 7));
      move(withYearMonth(focused, year, month), view === 'years' ? 'months' : 'days');
      return;
    }
    if (!range) {
      onPick?.(iso);
      return;
    }
    if (anchor === null) {
      setAnchor(iso);
      setHover(iso);
      return;
    }
    pickRange(anchor, iso);
  };

  const zoomOut = () => {
    move(focused, view === 'days' ? 'months' : 'years');
  };

  const firstYear = firstYearOfPage(focused);
  const title =
    view === 'days'
      ? `${capitalize(formatIso(focused, locale, { month: 'long' }), locale)} ${focused.slice(0, 4)}`
      : view === 'months'
        ? focused.slice(0, 4)
        : `${String(firstYear)}–${String(Math.min(9999, firstYear + YEARS_PER_PAGE - 1))}`;
  const rows: (string | null)[][] =
    view === 'days' ? monthWeeks(focused, firstDayOfWeek) : view === 'months' ? yearRows(focused) : yearPageRows(focused);
  // 2023-01-01 was a Sunday.
  const weekDays = Array.from({ length: 7 }, (_, i) => addDays('2023-01-01', firstDayOfWeek + i));
  const longStep = view === 'years' ? YEARS_PER_PAGE * 12 : 12;

  const navButton = (name: string, path: string, months: number) => (
    <button
      type="button"
      className="trazos-date-picker-nav"
      aria-label={name}
      title={name}
      onClick={() => {
        shift(months);
      }}
    >
      <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth="2.5" stroke="currentColor" aria-hidden="true">
        <path strokeLinecap="round" strokeLinejoin="round" d={path} />
      </svg>
    </button>
  );

  const cellClass = (iso: string, isSelectedCell: boolean) => {
    const ranged = range && inBaseView && highlight !== null && inHighlight(iso);
    return cx(
      'trazos-date-picker-cell',
      ranged && iso === highlight[0] && 'trazos-date-picker-range-start',
      ranged && iso === highlight[1] && 'trazos-date-picker-range-end',
      ranged && iso !== highlight[0] && iso !== highlight[1] && 'trazos-date-picker-in-range',
      !ranged && isSelectedCell && 'trazos-date-picker-selected',
      sameCell(iso, today) && 'trazos-date-picker-today',
    );
  };

  const cellLabel = (iso: string) =>
    view === 'days'
      ? formatIso(iso, locale, { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' })
      : view === 'months'
        ? formatIso(iso, locale, { month: 'long', year: 'numeric' })
        : iso.slice(0, 4);

  const cellText = (iso: string) =>
    view === 'days'
      ? Number(iso.slice(8, 10))
      : view === 'months'
        ? capitalize(formatIso(iso, locale, { month: 'short' }), locale)
        : iso.slice(0, 4);

  const resolvedPresets = (range ? (presets ?? []) : []).map((preset) => {
    const { start, end } = preset.range(today);
    return { label: preset.label, start: start <= end ? start : end, end: start <= end ? end : start };
  });

  return (
    // The keys are handled here for every control of the dialog.
    // eslint-disable-next-line jsx-a11y/no-noninteractive-element-interactions
    <div ref={popup} id={id} className="trazos-date-picker" role="dialog" aria-label={label} onKeyDown={handleKeyDown}>
      <div className="trazos-date-picker-header">
        {navButton(
          view === 'years' ? localization.datePickerPreviousYearsLabel : localization.datePickerPreviousYearLabel,
          paths.previousYear,
          -longStep,
        )}
        {view === 'days' && navButton(localization.datePickerPreviousMonthLabel, paths.previousMonth, -1)}
        <span className="trazos-date-picker-title" aria-live="polite">
          {view === 'years' ? (
            title
          ) : (
            <button
              type="button"
              className="trazos-date-picker-title-button"
              aria-label={`${title}: ${view === 'days' ? localization.datePickerShowMonthsLabel : localization.datePickerShowYearsLabel}`}
              onClick={zoomOut}
            >
              {title}
            </button>
          )}
        </span>
        {view === 'days' && navButton(localization.datePickerNextMonthLabel, paths.nextMonth, 1)}
        {navButton(
          view === 'years' ? localization.datePickerNextYearsLabel : localization.datePickerNextYearLabel,
          paths.nextYear,
          longStep,
        )}
      </div>

      <table className="trazos-date-picker-grid" role="grid" aria-label={title}>
        {view === 'days' && (
          <thead>
            <tr>
              {weekDays.map((day) => (
                <th key={day} scope="col" abbr={formatIso(day, locale, { weekday: 'long' })}>
                  {formatIso(day, locale, { weekday: 'short' }).slice(0, 2)}
                </th>
              ))}
            </tr>
          </thead>
        )}
        <tbody>
          {rows.map((row, rowIndex) => (
            <tr key={rowIndex}>
              {row.map((iso, column) => {
                if (iso === null) return <td key={column} />;
                const cellSelected = isSelected(iso);
                return (
                  <td key={column} role="gridcell" aria-selected={cellSelected}>
                    <button
                      type="button"
                      className={cellClass(iso, cellSelected)}
                      tabIndex={sameCell(iso, focused) ? 0 : -1}
                      aria-label={cellLabel(iso)}
                      aria-current={sameCell(iso, today) ? 'date' : undefined}
                      aria-disabled={!isCellAllowed(iso) || undefined}
                      onMouseEnter={
                        range && inBaseView && anchor !== null
                          ? () => {
                              setHover(iso);
                            }
                          : undefined
                      }
                      onClick={() => {
                        pickCell(iso);
                      }}
                    >
                      {cellText(iso)}
                    </button>
                  </td>
                );
              })}
            </tr>
          ))}
        </tbody>
      </table>

      {resolvedPresets.length > 0 && (
        <div className="trazos-date-picker-presets" role="group" aria-label={localization.datePickerPresetsLabel}>
          {resolvedPresets.map((preset) => (
            <button
              key={preset.label}
              type="button"
              className="trazos-date-picker-preset"
              disabled={!isAllowed(normalize(preset.start)) || !isAllowed(normalize(preset.end))}
              onClick={() => {
                pickRange(preset.start, preset.end);
              }}
            >
              {preset.label}
            </button>
          ))}
        </div>
      )}

      <div className="trazos-date-picker-footer">
        {range ? (
          <p className="trazos-date-picker-hint" aria-live="polite">
            {anchor === null ? localization.datePickerRangeStartHint : localization.datePickerRangeEndHint}
          </p>
        ) : (
          <button
            type="button"
            className="trazos-date-picker-now"
            disabled={!isAllowed(normalize(today))}
            onClick={() => {
              onPick?.(normalize(today));
            }}
          >
            {monthOnly ? localization.datePickerThisMonthText : localization.datePickerTodayText}
          </button>
        )}
      </div>
    </div>
  );
}
