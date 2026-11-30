import { useId, useState, type ComponentPropsWithRef } from 'react';
import { cx } from '../../internal/cx';
import { DateInput } from '../DateInput';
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
  helperText,
  error,
  rangeErrorMessage,
  required = false,
  disabled = false,
  readOnly = false,
  className,
  ...rest
}: DateRangeInputProps) {
  const { localization } = useTrazosLocalization();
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

      <div className="trazos-date-range-fields">
        <DateInput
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
          disabled={disabled}
          readOnly={readOnly}
          aria-invalid={isInvalid || undefined}
        />
        <DateInput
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
          disabled={disabled}
          readOnly={readOnly}
          aria-invalid={isInvalid || undefined}
        />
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
