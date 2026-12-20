import { useId, useRef, useState, type ComponentPropsWithRef } from 'react';
import { cx } from '../../internal/cx';
import { DateInput, type DateRangePreset } from '../DateInput';
import { DatePickerPopup } from '../DateInput/DatePickerPopup';
import { localeFirstDay } from '../DateInput/calendar';
import { useTrazosLocalization } from '../../localization';
import './DateRangeInput.css';

/** The two dates of a range. */
export interface DateRangeValue {
  /** First date of the range, as `'yyyy-MM-dd'`. */
  start: string | null;
  /** Second date of the range, as `'yyyy-MM-dd'`. */
  end: string | null;
}

export interface DateRangeInputProps
  extends Omit<ComponentPropsWithRef<'fieldset'>, 'onChange' | 'prefix' | 'value' | 'defaultValue'> {
  label?: string;
  /** First date of the range, as `'yyyy-MM-dd'`; `null` is an empty field. */
  start?: string | null;
  /** Second date of the range, as `'yyyy-MM-dd'`; `null` is an empty field. */
  end?: string | null;
  /** Called with both dates whenever one of them changes. */
  onChange?: (range: DateRangeValue) => void;
  /** Called with the first date when it changes. */
  onStartChange?: (start: string | null) => void;
  /** Called with the second date when it changes. */
  onEndChange?: (end: string | null) => void;
  /** BCP 47 locale used to show and parse the dates, such as `'es-CO'`. */
  locale?: string;
  /** Keeps the native date pickers even when a locale is configured. */
  native?: boolean;
  /** Picks a month instead of a day in both fields. */
  monthOnly?: boolean;
  /** Earliest date the two fields offer, as `'yyyy-MM-dd'`. */
  min?: string;
  /** Latest date the two fields offer, as `'yyyy-MM-dd'`. */
  max?: string;
  /** First day of the week of the calendar: 0 is Sunday, 1 is Monday. Defaults to the one of the locale. */
  firstDayOfWeek?: 0 | 1 | 2 | 3 | 4 | 5 | 6;
  /**
   * Days that cannot be the start or the end of the range, besides the ones out
   * of `min` and `max`. Receives `'yyyy-MM-dd'`. A range can still go across them.
   */
  isDateDisabled?: (date: string) => boolean;
  /**
   * Shortcuts of the calendar, such as `dateRangePresets.lastDays('Last 7 days', 7)`.
   * Shown only with a locale, where the range has its own calendar.
   */
  presets?: readonly DateRangePreset[];
  helperText?: string;
  /** Error message; when set it replaces the message of the range. */
  error?: string;
  /** Message shown when the end date falls before the start date. */
  rangeErrorMessage?: string;
  /** Shows the required marker next to the label. */
  required?: boolean;
  disabled?: boolean;
  readOnly?: boolean;
}

/**
 * Two dates, a start and an end, in one field with one label: a period of
 * vacations, a billing range, a report between two days.
 *
 * The two dates are `DateInput` fields, so they read and write the date the
 * way the culture of the app writes it. The range shows a single error: the
 * one of the range itself, when the end date falls before the start date.
 *
 * With a locale the range has one calendar for both dates: the first click
 * picks the start, the second the end, and the days between them are
 * highlighted. `presets` adds shortcuts such as "Last 7 days".
 */
export function DateRangeInput({
  id,
  label,
  start,
  end,
  onChange,
  onStartChange,
  onEndChange,
  locale,
  native = false,
  monthOnly = false,
  min,
  max,
  firstDayOfWeek,
  isDateDisabled,
  presets,
  helperText,
  error,
  rangeErrorMessage,
  required = false,
  disabled = false,
  readOnly = false,
  className,
  ...rest
}: DateRangeInputProps) {
  const { localization, locale: providerLocale } = useTrazosLocalization();
  const effectiveLocale = locale ?? providerLocale;
  const usesRangeCalendar = Boolean(effectiveLocale) && !native && !readOnly;
  const [isOpen, setIsOpen] = useState(false);
  // Changes when a range is picked, so both fields drop the text and the error they had.
  const [pickVersion, setPickVersion] = useState(0);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const generatedId = useId();
  const groupId = id ?? `trazos-date-range-${generatedId}`;
  const errorId = `${groupId}-error`;

  const controlled = start !== undefined || end !== undefined;
  const [inner, setInner] = useState<DateRangeValue>({ start: start ?? null, end: end ?? null });
  const current = controlled ? { start: start ?? null, end: end ?? null } : inner;

  const hasRangeError = Boolean(current.start && current.end && current.end < current.start);
  const isInvalid = Boolean(error) || hasRangeError;
  const messages = error
    ? [error]
    : hasRangeError
      ? [rangeErrorMessage ?? localization.dateRangeInvalidMessage]
      : [];

  const update = (next: DateRangeValue, changed: 'start' | 'end', value: string | null) => {
    if (!controlled) setInner(next);
    if (changed === 'start') onStartChange?.(value);
    else onEndChange?.(value);
    onChange?.(next);
  };

  const pickerId = `${groupId}-picker`;
  const pickerLabel = label ? `${localization.datePickerOpenRangeLabel}: ${label}` : localization.datePickerOpenRangeLabel;

  const closePicker = (returnFocus: boolean) => {
    setIsOpen(false);
    if (returnFocus) triggerRef.current?.focus();
  };

  const pickRange = (startDate: string, endDate: string) => {
    const next = { start: startDate, end: endDate };
    setPickVersion((version) => version + 1);
    if (!controlled) setInner(next);
    onStartChange?.(startDate);
    onEndChange?.(endDate);
    onChange?.(next);
    closePicker(true);
  };

  return (
    <fieldset {...rest} id={groupId} className={cx('trazos-date-range', className)} aria-describedby={messages.length ? errorId : undefined}>
      <legend className="trazos-date-range-legend">
        {label}
        {required && (
          <span className="trazos-input-required" aria-hidden="true">
            *
          </span>
        )}
      </legend>

      <div className={cx('trazos-date-range-fields', usesRangeCalendar && 'trazos-date-range-fields-with-calendar')}>
        <DateInput
          key={`start-${String(pickVersion)}`}
          aria-label={localization.dateRangeStartLabel}
          value={current.start}
          onValueChange={(value) => {
            update({ ...current, start: value }, 'start', value);
          }}
          locale={locale}
          native={native}
          monthOnly={monthOnly}
          min={min}
          max={max}
          firstDayOfWeek={firstDayOfWeek}
          isDateDisabled={isDateDisabled}
          showCalendarButton={!usesRangeCalendar}
          disabled={disabled}
          readOnly={readOnly}
          aria-invalid={isInvalid || undefined}
        />
        <DateInput
          key={`end-${String(pickVersion)}`}
          aria-label={localization.dateRangeEndLabel}
          value={current.end}
          onValueChange={(value) => {
            update({ ...current, end: value }, 'end', value);
          }}
          locale={locale}
          native={native}
          monthOnly={monthOnly}
          min={min}
          max={max}
          firstDayOfWeek={firstDayOfWeek}
          isDateDisabled={isDateDisabled}
          showCalendarButton={!usesRangeCalendar}
          disabled={disabled}
          readOnly={readOnly}
          aria-invalid={isInvalid || undefined}
        />
        {usesRangeCalendar && (
          <div className="trazos-date-range-calendar">
            <button
              type="button"
              ref={triggerRef}
              className="trazos-date-trigger trazos-date-range-trigger"
              disabled={disabled}
              aria-label={pickerLabel}
              aria-haspopup="dialog"
              aria-expanded={isOpen}
              aria-controls={isOpen ? pickerId : undefined}
              onClick={() => {
                setIsOpen((open) => !open);
              }}
            >
              <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth="2" stroke="currentColor" aria-hidden="true">
                <path strokeLinecap="round" strokeLinejoin="round" d="M6.75 3v2.25M17.25 3v2.25M3 18.75V7.5a2.25 2.25 0 0 1 2.25-2.25h13.5A2.25 2.25 0 0 1 21 7.5v11.25m-18 0A2.25 2.25 0 0 0 5.25 21h13.5A2.25 2.25 0 0 0 21 18.75m-18 0v-7.5A2.25 2.25 0 0 1 5.25 9h13.5A2.25 2.25 0 0 1 21 11.25v7.5" />
              </svg>
            </button>
            {isOpen && !disabled && (
              <DatePickerPopup
                id={pickerId}
                label={pickerLabel}
                trigger={triggerRef}
                value={null}
                range
                rangeStart={current.start}
                rangeEnd={current.end}
                presets={presets}
                min={min}
                max={max}
                monthOnly={monthOnly}
                isDateDisabled={isDateDisabled}
                locale={effectiveLocale as string}
                firstDayOfWeek={firstDayOfWeek ?? localeFirstDay(effectiveLocale as string)}
                onPickRange={pickRange}
                onClose={closePicker}
              />
            )}
          </div>
        )}
      </div>

      {helperText && !messages.length && (
        <p className="trazos-input-helper">{helperText}</p>
      )}

      {messages.map((message, index) => (
        <p key={message} id={index === 0 ? errorId : `${errorId}-${index}`} className="trazos-input-error" role="alert">
          {message}
        </p>
      ))}
    </fieldset>
  );
}
