import { useLayoutEffect, useState, type KeyboardEvent, type RefObject } from 'react';
import { cx } from '../../internal/cx';
import { useTrazosLocalization } from '../../localization';
import { addDays, addMonths, capitalize, formatIso, monthWeeks, todayIso, weekdayIndex, yearRows } from './calendar';
import { usePopover } from './usePopover';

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
  onPick: (iso: string) => void;
  onClose: (returnFocus: boolean) => void;
}

const MONTHS_PER_ROW = 3;

const paths = {
  previousYear: 'm18.75 4.5-7.5 7.5 7.5 7.5m-6-15L5.25 12l7.5 7.5',
  previousMonth: 'M15.75 19.5 8.25 12l7.5-7.5',
  nextMonth: 'm8.25 4.5 7.5 7.5-7.5 7.5',
  nextYear: 'm5.25 4.5 7.5 7.5-7.5 7.5m6-15 7.5 7.5-7.5 7.5',
};

/**
 * The calendar of a culture-aware DateInput. The arrows move by day and by week, Home and End go to
 * the edges of the week, Page Up and Page Down change the month (the year with Shift), Enter or
 * Space picks the day and Escape closes.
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
  onPick,
  onClose,
}: DatePickerPopupProps) {
  const { localization } = useTrazosLocalization();
  const normalize = (iso: string) => (monthOnly ? `${iso.slice(0, 7)}-01` : iso.slice(0, 10));
  const lower = min ? normalize(min) : undefined;
  const upper = max ? normalize(max) : undefined;
  const isAllowed = (iso: string) => (lower === undefined || iso >= lower) && (upper === undefined || iso <= upper);
  const clamp = (iso: string) =>
    lower !== undefined && iso < lower ? lower : upper !== undefined && iso > upper ? upper : iso;

  const today = normalize(todayIso());
  const selected = value ? normalize(value) : null;
  // `moved` counts the moves that take the focus: opening and the keyboard, not the header buttons.
  const [{ focused, moved }, setPosition] = useState(() => ({ focused: clamp(selected ?? today), moved: 0 }));

  const popup = usePopover<HTMLDivElement>(trigger, () => {
    onClose(false);
  });

  useLayoutEffect(() => {
    popup.current?.querySelector<HTMLElement>('[tabindex="0"]')?.focus();
  }, [moved, popup]);

  const shift = (months: number) => {
    setPosition((p) => ({ ...p, focused: clamp(addMonths(p.focused, months)) }));
  };

  const keyTarget = (key: string, shiftKey: boolean): string | undefined => {
    const weekday = weekdayIndex(focused, firstDayOfWeek);
    const month = Number(focused.slice(5, 7));
    switch (key) {
      case 'ArrowLeft':
        return monthOnly ? addMonths(focused, -1) : addDays(focused, -1);
      case 'ArrowRight':
        return monthOnly ? addMonths(focused, 1) : addDays(focused, 1);
      case 'ArrowUp':
        return monthOnly ? addMonths(focused, -MONTHS_PER_ROW) : addDays(focused, -7);
      case 'ArrowDown':
        return monthOnly ? addMonths(focused, MONTHS_PER_ROW) : addDays(focused, 7);
      case 'Home':
        return monthOnly ? addMonths(focused, 1 - month) : addDays(focused, -weekday);
      case 'End':
        return monthOnly ? addMonths(focused, 12 - month) : addDays(focused, 6 - weekday);
      case 'PageUp':
        return addMonths(focused, monthOnly || shiftKey ? -12 : -1);
      case 'PageDown':
        return addMonths(focused, monthOnly || shiftKey ? 12 : 1);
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
    setPosition((p) => ({ focused: clamp(target), moved: p.moved + 1 }));
  };

  const title = monthOnly
    ? focused.slice(0, 4)
    : `${capitalize(formatIso(focused, locale, { month: 'long' }), locale)} ${focused.slice(0, 4)}`;
  const rows: (string | null)[][] = monthOnly ? yearRows(focused) : monthWeeks(focused, firstDayOfWeek);
  // 2023-01-01 was a Sunday.
  const weekDays = Array.from({ length: 7 }, (_, i) => addDays('2023-01-01', firstDayOfWeek + i));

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

  return (
    // The keys are handled here for every control of the dialog.
    // eslint-disable-next-line jsx-a11y/no-noninteractive-element-interactions
    <div ref={popup} id={id} className="trazos-date-picker" role="dialog" aria-label={label} onKeyDown={handleKeyDown}>
      <div className="trazos-date-picker-header">
        {navButton(localization.datePickerPreviousYearLabel, paths.previousYear, -12)}
        {!monthOnly && navButton(localization.datePickerPreviousMonthLabel, paths.previousMonth, -1)}
        <span className="trazos-date-picker-title" aria-live="polite">
          {title}
        </span>
        {!monthOnly && navButton(localization.datePickerNextMonthLabel, paths.nextMonth, 1)}
        {navButton(localization.datePickerNextYearLabel, paths.nextYear, 12)}
      </div>

      <table className="trazos-date-picker-grid" role="grid" aria-label={title}>
        {!monthOnly && (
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
              {row.map((iso, column) =>
                iso === null ? (
                  <td key={column} />
                ) : (
                  <td key={column} role="gridcell" aria-selected={iso === selected}>
                    <button
                      type="button"
                      className={cx(
                        'trazos-date-picker-cell',
                        iso === selected && 'trazos-date-picker-selected',
                        iso === today && 'trazos-date-picker-today',
                      )}
                      tabIndex={iso === focused ? 0 : -1}
                      aria-label={formatIso(
                        iso,
                        locale,
                        monthOnly
                          ? { month: 'long', year: 'numeric' }
                          : { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' },
                      )}
                      aria-current={iso === today ? 'date' : undefined}
                      aria-disabled={!isAllowed(iso) || undefined}
                      onClick={() => {
                        if (isAllowed(iso)) onPick(iso);
                      }}
                    >
                      {monthOnly
                        ? capitalize(formatIso(iso, locale, { month: 'short' }), locale)
                        : Number(iso.slice(8, 10))}
                    </button>
                  </td>
                ),
              )}
            </tr>
          ))}
        </tbody>
      </table>

      <div className="trazos-date-picker-footer">
        <button
          type="button"
          className="trazos-date-picker-now"
          disabled={!isAllowed(today)}
          onClick={() => {
            onPick(today);
          }}
        >
          {monthOnly ? localization.datePickerThisMonthText : localization.datePickerTodayText}
        </button>
      </div>
    </div>
  );
}
