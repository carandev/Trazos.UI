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
import {
  autoSeparateDate,
  dateMask,
  datePlaceholder,
  formatDate,
  parseDateWithPattern,
  shortDateFormatter,
  toIsoDate,
} from '../../localization/culture';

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
  /**
   * Days that cannot be picked, besides the ones out of `min` and `max`, such as
   * weekends or holidays. Receives `'yyyy-MM-dd'`. The calendar shows them
   * disabled and a typed one shows an error. Not used with `monthOnly`.
   */
  isDateDisabled?: (date: string) => boolean;
  /** Shows the button that opens the calendar of a culture-aware field. On by default. */
  showCalendarButton?: boolean;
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
 * `27/11/2026` in `es-CO`, and a button opens a calendar in that culture. The
 * separators are added while the user types, and the date is also read with
 * other separators or none (`27112026`), so it can be typed with the numeric
 * keyboard of a phone. `native` keeps the picker even with a locale.
 *
 * A typed date before `min`, after `max` or rejected by `isDateDisabled` is
 * kept as typed and shows an error; `onValueChange` is not called.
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
  isDateDisabled,
  showCalendarButton = true,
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
  // The text being typed. It stays as typed while the field has the focus, so a
  // date that is already valid is not rewritten in the middle of an edit.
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

  const mask = useMemo(() => (formatter ? dateMask(formatter) : undefined), [formatter]);

  /** The ISO date of text written the way the culture writes it. */
  const parseCulture = (text: string): string | undefined => {
    if (!formatter) return undefined;
    const parsed = parseDateWithPattern(formatter, text);
    return parsed ? toIsoDate(parsed) : undefined;
  };

  const normalize = (iso: string) => (monthOnly ? `${iso.slice(0, 7)}-01` : iso.slice(0, 10));

  /** Why a date cannot be the value of the field, or undefined when it can. */
  const rejection = (iso: string): 'min' | 'max' | 'unavailable' | undefined => {
    if (min && iso < normalize(min)) return 'min';
    if (max && iso > normalize(max)) return 'max';
    if (!monthOnly && isDateDisabled?.(iso)) return 'unavailable';
    return undefined;
  };

  /** A limit of the field, written the way the field shows dates. */
  const describeLimit = (iso: string): string => {
    const [year = 0, month = 1, day = 1] = normalize(iso).split('-').map(Number);
    return formatDate(formatter ?? shortDateFormatter(undefined, monthOnly), year, month, day);
  };

  /** The text the field shows, or the date as the control writes it. */
  const parseText = (text: string): string | undefined => (withCulture ? parseCulture(text) : parseDate(text, monthOnly));

  /** The message for text the field cannot take, or null when it takes it. */
  const errorFor = (text: string): string | null => {
    if (text.trim().length === 0) return null;
    const parsed = parseText(text.trim());
    if (parsed === undefined) return parseErrorMessage ?? localization.invalidDateMessage;
    const reason = rejection(parsed);
    if (reason === 'min' && min) return localization.dateMinMessageFormat.replace('{0}', describeLimit(min));
    if (reason === 'max' && max) return localization.dateMaxMessageFormat.replace('{0}', describeLimit(max));
    if (reason === 'unavailable') return localization.dateUnavailableMessage;
    return null;
  };

  const commit = (next: string | null, typed: string | null = null) => {
    setDraft(typed);
    setParseError(null);
    if (value === undefined) setInner(next);
    onValueChange?.(next);
  };

  const shown = draft ?? (withCulture ? toCulture(current) : (toControl(current) ?? ''));

  const handleChange = (event: ChangeEvent<HTMLInputElement>) => {
    onChange?.(event);
    let text = event.target.value;
    const input = event.nativeEvent as Partial<InputEvent>;
    if (mask && input.inputType === 'insertText' && event.target.selectionStart === text.length) {
      text = autoSeparateDate(shown, text, mask);
    }
    const trimmed = text.trim();
    if (trimmed.length === 0) {
      commit(null, withCulture ? text : null);
      return;
    }
    const parsed = parseText(trimmed);
    if (parsed !== undefined && rejection(parsed) === undefined) {
      // The culture text box keeps what was typed until the user leaves it.
      if (parsed !== current) commit(parsed, withCulture ? text : null);
      else setDraft(withCulture ? text : null);
      return;
    }
    setDraft(text);
  };

  const handleBlur = (event: FocusEvent<HTMLInputElement>) => {
    if (draft !== null) {
      const message = errorFor(draft);
      setParseError(message);
      // A valid date is written again the way the culture writes it.
      if (message === null) setDraft(null);
    }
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
        value={shown}
        onChange={handleChange}
        onBlur={handleBlur}
        aria-required={required || undefined}
        aria-invalid={ids.hasError ? true : ariaInvalid}
        aria-describedby={ids.describedBy}
      />
      {withCulture && !readOnly && showCalendarButton && (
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
      {withCulture && !readOnly && showCalendarButton && !disabled && isOpen && (
        <DatePickerPopup
          id={pickerId}
          label={pickerLabel}
          trigger={triggerRef}
          value={current}
          min={min}
          max={max}
          monthOnly={monthOnly}
          isDateDisabled={isDateDisabled}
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
