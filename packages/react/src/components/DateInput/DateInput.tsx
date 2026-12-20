import {
  useMemo,
  useRef,
  useState,
  type ChangeEvent,
  type ComponentPropsWithRef,
  type FocusEvent,
  type ReactNode,
} from 'react';
import { FieldShell, useFieldIds } from '../../internal/field/FieldShell';
import { useTrazosLocalization } from '../../localization';
import { DatePickerPopup } from './DatePickerPopup';
import { localeFirstDay } from './calendar';
import './DateInput.css';
import { datePlaceholder, formatDate, parseDateWithPattern, shortDateFormatter, toIsoDate } from '../../localization/culture';

export interface DateInputProps
  extends Omit<ComponentPropsWithRef<'input'>, 'value' | 'defaultValue' | 'type' | 'min' | 'max' | 'prefix'> {
  label?: string;
  /** Keeps the label as written instead of uppercase, for labels that hold data (a name, an amount). */
  keepCase?: boolean;
  /** Controlled value as an ISO date string, `'yyyy-MM-dd'`; `null` is an empty field. */
  value?: string | null;
  /** Initial value for uncontrolled use, as `'yyyy-MM-dd'`. */
  defaultValue?: string | null;
  /** Called with the picked date as `'yyyy-MM-dd'`, or `null` when the field is cleared. */
  onValueChange?: (value: string | null) => void;
  /** Picks a month instead of a day. The reported value is the first day of that month. */
  monthOnly?: boolean;
  /** Earliest date the picker offers, as `'yyyy-MM-dd'`. */
  min?: string;
  /** Latest date the picker offers, as `'yyyy-MM-dd'`. */
  max?: string;
  /**
   * BCP 47 locale used to show and parse the date, such as `'es-CO'`. It wins over the
   * locale of the provider. With a locale the field shows a text box that reads and
   * writes the date the way the culture writes it.
   */
  locale?: string;
  /** Keeps the native date picker even when a locale is configured. */
  native?: boolean;
  /** First day of the week in the calendar of a culture-aware field: 0 is Sunday, 1 is Monday. Defaults to the one of the locale. */
  firstDayOfWeek?: 0 | 1 | 2 | 3 | 4 | 5 | 6;
  helperText?: string;
  /** Error message; when set it replaces the helper text and the parse error. */
  error?: string;
  /** Shown when the text is not a date (browsers without a native picker show a text box). */
  parseErrorMessage?: string;
  /** Shows the required marker next to the label. */
  required?: boolean;
  leadingIcon?: ReactNode;
  trailingIcon?: ReactNode;
}

function isRealDate(year: number, month: number, day: number): boolean {
  const date = new Date(Date.UTC(year, month - 1, day));
  return date.getUTCFullYear() === year && date.getUTCMonth() === month - 1 && date.getUTCDate() === day;
}

/** The ISO date for text from the control, or undefined when it is not a date. */
function parseDate(text: string, monthOnly: boolean): string | undefined {
  const match = monthOnly ? /^(\d{4})-(\d{2})$/.exec(text) : /^(\d{4})-(\d{2})-(\d{2})$/.exec(text);
  if (!match) return undefined;
  const day = monthOnly ? 1 : Number(match[3]);
  if (!isRealDate(Number(match[1]), Number(match[2]), day)) return undefined;
  return monthOnly ? `${text}-01` : text;
}

/**
 * Date field built on the native date picker, so it follows the browser's
 * locale and works with the keyboard and mobile pickers. Values are ISO date
 * strings, `'yyyy-MM-dd'`. `monthOnly` turns it into a month picker that
 * reports the first day of the month.
 *
 * With a `locale` (or the locale of the provider) the field shows a text box
 * instead: the date is read and written the way the culture writes it, such as
 * `27/11/2026` in `es-CO`, and a button opens a calendar in that culture. `native` keeps the picker even with a locale.
 */
export function DateInput({
  id,
  label,
  keepCase = false,
  value,
  defaultValue = null,
  onValueChange,
  onChange,
  onBlur,
  monthOnly = false,
  min,
  max,
  locale,
  native = false,
  firstDayOfWeek,
  helperText,
  error,
  parseErrorMessage,
  required = false,
  disabled = false,
  readOnly = false,
  leadingIcon,
  trailingIcon,
  className,
  'aria-describedby': ariaDescribedBy,
  'aria-invalid': ariaInvalid,
  'aria-label': ariaLabel,
  ...rest
}: DateInputProps) {
  const { localization, locale: providerLocale } = useTrazosLocalization();
  const [inner, setInner] = useState<string | null>(defaultValue);
  // Text that is not a date yet; shown until it becomes one or is cleared.
  const [draft, setDraft] = useState<string | null>(null);
  const [parseError, setParseError] = useState<string | null>(null);
  const current = value !== undefined ? value : inner;

  const effectiveLocale = locale ?? providerLocale;
  const withCulture = Boolean(effectiveLocale) && !native;

  const shownError = error || parseError || undefined;
  const ids = useFieldIds('trazos-date', id, helperText, shownError, ariaDescribedBy);

  const formatter = useMemo(
    () => (withCulture ? shortDateFormatter(effectiveLocale as string, monthOnly) : undefined),
    [effectiveLocale, monthOnly, withCulture],
  );

  const placeholder = useMemo(
    () =>
      formatter
        ? datePlaceholder(formatter, {
            day: localization.datePlaceholderDay,
            month: localization.datePlaceholderMonth,
            year: localization.datePlaceholderYear,
          })
        : undefined,
    [formatter, localization],
  );

  const toControl = (date: string | null | undefined): string | undefined =>
    date ? date.slice(0, monthOnly ? 7 : 10) : date === undefined ? undefined : '';

  /** The date the way the culture writes it. */
  const toCulture = (date: string | null | undefined): string => {
    if (!date) return '';
    const [year = 0, month = 1, day = 1] = date.split('-').map(Number);
    return formatter ? formatDate(formatter, year, month, day) : '';
  };

  /** Keeps the limits of the field, the way the native picker does. */
  const clamp = (iso: string): string => {
    const length = monthOnly ? 7 : 10;
    const value = iso.slice(0, length);
    if (min) {
      const lower = min.slice(0, length);
      if (value < lower) return monthOnly ? `${lower}-01` : lower;
    }
    if (max) {
      const upper = max.slice(0, length);
      if (value > upper) return monthOnly ? `${upper}-01` : upper;
    }
    return iso;
  };

  /** The ISO date of text written the way the culture writes it. */
  const parseCulture = (text: string): string | undefined => {
    if (!formatter) return undefined;
    const parsed = parseDateWithPattern(formatter, text);
    return parsed ? clamp(toIsoDate(parsed)) : undefined;
  };

  const commit = (next: string | null) => {
    setDraft(null);
    setParseError(null);
    if (value === undefined) setInner(next);
    onValueChange?.(next);
  };

  const handleChange = (event: ChangeEvent<HTMLInputElement>) => {
    onChange?.(event);
    const text = event.target.value.trim();
    if (text.length === 0) {
      commit(null);
      return;
    }
    const parsed = withCulture ? parseCulture(text) : parseDate(text, monthOnly);
    if (parsed === undefined) setDraft(event.target.value);
    else commit(parsed);
  };

  const handleBlur = (event: FocusEvent<HTMLInputElement>) => {
    if (draft !== null) setParseError(parseErrorMessage ?? localization.invalidDateMessage);
    onBlur?.(event);
  };

  const [isOpen, setIsOpen] = useState(false);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const pickerId = `${ids.inputId}-picker`;
  // With the name of the field, so two calendars on a page have different names.
  const pickerLabel = [
    monthOnly ? localization.datePickerOpenMonthLabel : localization.datePickerOpenLabel,
    label || ariaLabel,
  ]
    .filter(Boolean)
    .join(': ');

  const closePicker = (returnFocus: boolean) => {
    setIsOpen(false);
    if (returnFocus) triggerRef.current?.focus();
  };

  // The user can type a date out of range, so the field keeps the limits itself.
  const cultureProps = withCulture ? { inputMode: 'numeric' as const, placeholder } : {};

  return (
    <FieldShell
      ids={ids}
      label={label}
      keepCase={keepCase}
      required={required}
      disabled={disabled}
      helperText={helperText}
      error={shownError}
      className={className}
      leadingIcon={leadingIcon}
      trailingIcon={trailingIcon}
    >
      <input
        {...rest}
        {...cultureProps}
        aria-label={ariaLabel}
        id={ids.inputId}
        type={withCulture ? 'text' : monthOnly ? 'month' : 'date'}
        className="trazos-input-control"
        disabled={disabled}
        readOnly={readOnly}
        min={toControl(min)}
        max={toControl(max)}
        value={draft ?? (withCulture ? toCulture(current) : (toControl(current) ?? ''))}
        onChange={handleChange}
        onBlur={handleBlur}
        aria-required={required || undefined}
        aria-invalid={ids.hasError ? true : ariaInvalid}
        aria-describedby={ids.describedBy}
      />
      {withCulture && !readOnly && (
        <button
          type="button"
          ref={triggerRef}
          className="trazos-date-trigger"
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
      )}
      {withCulture && !readOnly && !disabled && isOpen && (
        <DatePickerPopup
          id={pickerId}
          label={pickerLabel}
          trigger={triggerRef}
          value={current}
          min={min}
          max={max}
          monthOnly={monthOnly}
          locale={effectiveLocale as string}
          firstDayOfWeek={firstDayOfWeek ?? localeFirstDay(effectiveLocale as string)}
          onPick={(iso) => {
            commit(iso);
            closePicker(true);
          }}
          onClose={closePicker}
        />
      )}
    </FieldShell>
  );
}
