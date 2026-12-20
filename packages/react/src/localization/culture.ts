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
export function shortDateFormatter(locale: string | undefined, monthOnly = false): Intl.DateTimeFormat {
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

// Separators a person may type instead of the one of the culture.
const USUAL_SEPARATORS = '/-., ';

/**
 * Reads a date written in the order of the culture, such as `27/11/2026` in
 * `es-CO`. It also takes another usual separator (`/ - . ,` or a space) or none
 * at all, `27112026`, so the date can be typed with the numeric keyboard of a
 * phone. Returns `undefined` when the text is not a whole date.
 */
export function parseDateWithPattern(formatter: Intl.DateTimeFormat, text: string): ParsedDate | undefined {
  const parts = datePatternParts(formatter);
  const order = parts.filter((part) => part.type !== 'literal').map((part) => part.type);
  const literals = parts.filter((part) => part.type === 'literal').map((part) => part.value).join('');
  const trimmed = text.trim();

  for (const character of trimmed) {
    const isDigit = character >= '0' && character <= '9';
    if (!isDigit && !USUAL_SEPARATORS.includes(character) && !/\s/.test(character) && !literals.includes(character)) {
      return undefined;
    }
  }

  let groups: string[] = trimmed.match(/\d+/g) ?? [];
  // Only digits: two for the day and the month, four for the year.
  const size = (type: DatePatternPartType) => (type === 'year' ? 4 : 2);
  const whole = order.reduce((total, type) => total + size(type), 0);
  const only = groups[0];
  if (groups.length === 1 && only !== undefined && only.length === whole && order.length > 1) {
    let index = 0;
    groups = order.map((type) => {
      const group = only.slice(index, index + size(type));
      index += size(type);
      return group;
    });
  }
  if (groups.length !== order.length) return undefined;

  const date: ParsedDate = { year: 0, month: 0, day: 1 };
  for (const [index, type] of order.entries()) {
    const group = groups[index] ?? '';
    if (type === 'year' ? group.length !== 4 : group.length > 2) return undefined;
    const value = Number(group);
    if (type === 'day') date.day = value;
    else if (type === 'month') date.month = value;
    else date.year = value;
  }

  if (date.month < 1 || date.month > 12) return undefined;
  if (date.day < 1 || date.day > 31) return undefined;
  if (!isRealDate(date.year, date.month, date.day)) return undefined;

  return date;
}

/**
 * The pattern of the culture with `d`, `M` and `y` for its fields, such as
 * `dd/MM/yyyy`, which tells where the separators go while a date is typed.
 */
export function dateMask(formatter: Intl.DateTimeFormat): string {
  return datePatternParts(formatter)
    .map((part) => {
      if (part.type === 'day') return 'dd';
      if (part.type === 'month') return 'MM';
      if (part.type === 'year') return 'yyyy';
      return part.value;
    })
    .join('');
}

const isMaskField = (character: string) => character === 'd' || character === 'M' || character === 'y';
const isDigit = (character: string) => character !== '' && character >= '0' && character <= '9';

/** Lays digits into a mask, with the separator after every complete part: `27` is `27/`. */
function layDigits(digits: string, mask: string): string {
  let text = '';
  let next = 0;
  for (const character of mask) {
    if (isMaskField(character)) {
      if (next >= digits.length) return text;
      text += digits.charAt(next);
      next += 1;
    } else {
      text += character;
    }
  }
  return text;
}

/**
 * The text of a date field after one character was typed at its end. Digits
 * get their separators (`27112026` becomes `27/11/2026`); a separator typed
 * right after one that was added is dropped. Anything else is left as typed, so
 * text written by hand (a day of one digit, `1/5/2026`) is never rewritten.
 */
export function autoSeparateDate(previous: string, next: string, mask: string): string {
  if (next.length !== previous.length + 1 || !next.startsWith(previous)) return next;
  const digitsOf = (text: string) => text.replace(/\D/g, '');
  const laid = layDigits(digitsOf(previous), mask);
  // The text so far is the one the field writes (complete, or without its last separator), or
  // digits alone, as pasted or typed before.
  const onlyDigits = /^\d*$/.test(previous);
  const written = onlyDigits || laid === previous || (laid.startsWith(previous) && isDigit(previous.charAt(previous.length - 1)));
  if (!written) return next;
  if (isDigit(next.charAt(next.length - 1))) return layDigits(digitsOf(next), mask);
  return previous !== '' && !isDigit(previous.charAt(previous.length - 1)) ? previous : next;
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
