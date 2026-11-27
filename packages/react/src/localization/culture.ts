/**
 * Helpers to show and parse dates the way the culture of the app writes them.
 *
 * The native date picker of the browser follows the language of the browser,
 * not the one of the app, so a `DateInput` with a culture shows a text box
 * instead: the date is written and read with the pattern of the culture
 * (`27/11/2026` in `es-CO`, `11/27/2026` in `en-US`).
 */

/** The parts a date pattern is made of. */
export type DatePatternPartType = 'day' | 'month' | 'year' | 'literal';

/** One part of the pattern of a culture: a field or the text between fields. */
export interface DatePatternPart {
  type: DatePatternPartType;
  value: string;
}

/** The letters used in the placeholder of a culture-aware date field. */
export interface DatePlaceholderLetters {
  day: string;
  month: string;
  year: string;
}

/** A date read from a text box, with the day set to 1 in month mode. */
export interface ParsedDate {
  year: number;
  month: number;
  day: number;
}

// A fixed day in UTC, so the parts of the pattern never move with the time zone.
const REFERENCE_DATE = new Date(Date.UTC(2026, 10, 27));

/**
 * The formatter of the short date of a culture, in UTC so the day never shifts.
 * In month mode it writes the month and the year only.
 */
export function shortDateFormatter(locale: string, monthOnly = false): Intl.DateTimeFormat {
  return new Intl.DateTimeFormat(locale, {
    day: monthOnly ? undefined : '2-digit',
    month: '2-digit',
    year: 'numeric',
    timeZone: 'UTC',
  });
}

/** The ordered parts of the short date of a culture: its fields and the text between them. */
export function datePatternParts(formatter: Intl.DateTimeFormat): DatePatternPart[] {
  return formatter.formatToParts(REFERENCE_DATE).map((part) => ({
    type: part.type as DatePatternPartType,
    value: part.value,
  }));
}

/** The date of the culture, as the text a person reads and writes. */
export function formatDate(formatter: Intl.DateTimeFormat, year: number, month: number, day: number): string {
  return formatter.format(new Date(Date.UTC(year, month - 1, day)));
}

/** The placeholder of a culture-aware date field: the pattern of the culture with localized letters. */
export function datePlaceholder(formatter: Intl.DateTimeFormat, letters: DatePlaceholderLetters): string {
  return datePatternParts(formatter)
    .map((part) => {
      if (part.type === 'day') return letters.day;
      if (part.type === 'month') return letters.month;
      if (part.type === 'year') return letters.year;
      return part.value;
    })
    .join('');
}

const escapeRegExp = (text: string): string => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

/**
 * Reads a date written the way the culture writes it, such as `27/11/2026` in
 * `es-CO`. Returns `undefined` when the text is not a date of that pattern.
 */
export function parseDateWithPattern(formatter: Intl.DateTimeFormat, text: string): ParsedDate | undefined {
  const parts = datePatternParts(formatter);
  const pattern = parts
    .map((part) => {
      if (part.type === 'day') return '(\\d{1,2})';
      if (part.type === 'month') return '(\\d{1,2})';
      if (part.type === 'year') return '(\\d{4})';
      return escapeRegExp(part.value);
    })
    .join('');

  const match = new RegExp(`^${pattern}$`).exec(text.trim());
  if (!match) return undefined;

  const date: ParsedDate = { year: 0, month: 0, day: 1 };
  let group = 1;
  for (const part of parts) {
    if (part.type === 'literal') continue;
    const value = Number(match[group]);
    group += 1;
    if (!Number.isFinite(value)) return undefined;
    if (part.type === 'day') date.day = value;
    else if (part.type === 'month') date.month = value;
    else date.year = value;
  }

  if (date.month < 1 || date.month > 12) return undefined;
  if (date.day < 1 || date.day > 31) return undefined;
  if (!isRealDate(date.year, date.month, date.day)) return undefined;

  return date;
}

/** Whether the year, month and day point to a day that exists. */
export function isRealDate(year: number, month: number, day: number): boolean {
  const date = new Date(Date.UTC(year, month - 1, day));
  return date.getUTCFullYear() === year && date.getUTCMonth() === month - 1 && date.getUTCDate() === day;
}

/** The ISO date of a parsed date, such as `2026-11-27`. */
export function toIsoDate(date: ParsedDate): string {
  const year = String(date.year).padStart(4, '0');
  const month = String(date.month).padStart(2, '0');
  const day = String(date.day).padStart(2, '0');
  return `${year}-${month}-${day}`;
}
