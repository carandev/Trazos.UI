/** Date arithmetic over ISO dates (`'yyyy-MM-dd'`), always in UTC so a day never shifts. */

const DAYS_PER_WEEK = 7;

const toDate = (iso: string): Date => new Date(`${iso}T00:00:00Z`);

const pad = (value: number, length: number) => String(value).padStart(length, '0');

const toIso = (year: number, month: number, day: number): string => `${pad(year, 4)}-${pad(month, 2)}-${pad(day, 2)}`;

const daysInMonth = (year: number, month: number): number => new Date(Date.UTC(year, month, 0)).getUTCDate();

/** Today in the time zone of the user. */
export function todayIso(): string {
  const now = new Date();
  return toIso(now.getFullYear(), now.getMonth() + 1, now.getDate());
}

export function addDays(iso: string, days: number): string {
  const date = toDate(iso);
  date.setUTCDate(date.getUTCDate() + days);
  return toIso(date.getUTCFullYear(), date.getUTCMonth() + 1, date.getUTCDate());
}

/** Moves by months and keeps the day, or the last one of a shorter month. */
export function addMonths(iso: string, months: number): string {
  const [year = 0, month = 1, day = 1] = iso.split('-').map(Number);
  const index = year * 12 + (month - 1) + months;
  const nextYear = Math.floor(index / 12);
  const nextMonth = (index % 12) + 1;
  return toIso(nextYear, nextMonth, Math.min(day, daysInMonth(nextYear, nextMonth)));
}

/** Position of a day in its week, from 0. */
export function weekdayIndex(iso: string, firstDayOfWeek: number): number {
  return (toDate(iso).getUTCDay() - firstDayOfWeek + DAYS_PER_WEEK) % DAYS_PER_WEEK;
}

/** The days of the month of `iso` by week; the days of other months are `null`. */
export function monthWeeks(iso: string, firstDayOfWeek: number): (string | null)[][] {
  const [year = 0, month = 1] = iso.split('-').map(Number);
  const blanks = weekdayIndex(toIso(year, month, 1), firstDayOfWeek);
  const days = daysInMonth(year, month);
  const weeks = Math.ceil((blanks + days) / DAYS_PER_WEEK);
  return Array.from({ length: weeks }, (_, week) =>
    Array.from({ length: DAYS_PER_WEEK }, (_, i) => {
      const day = week * DAYS_PER_WEEK + i - blanks + 1;
      return day >= 1 && day <= days ? toIso(year, month, day) : null;
    }),
  );
}

/** The months of the year of `iso`, three per row. */
export function yearRows(iso: string): string[][] {
  const year = Number(iso.slice(0, 4));
  return [0, 3, 6, 9].map((start) => [1, 2, 3].map((i) => toIso(year, start + i, 1)));
}

/** Formats an ISO date in a locale. */
export function formatIso(iso: string, locale: string, options: Intl.DateTimeFormatOptions): string {
  return new Intl.DateTimeFormat(locale, { calendar: 'gregory', ...options, timeZone: 'UTC' }).format(toDate(iso));
}

export const capitalize = (text: string, locale: string): string =>
  text.charAt(0).toLocaleUpperCase(locale) + text.slice(1);

// Regions whose week starts on Sunday, for browsers without Intl.Locale week information.
const SUNDAY_REGIONS = new Set(
  'AG AS BR BS BT BW BZ CA CO DM DO ET GT GU HK HN ID IL IN JM JP KE KH KR LA MH MM MO MT MX MZ NI NP PA PE PH PK PR PY SA SG SV TH TT TW UM US VE VI WS YE ZA ZW'.split(' '),
);

interface LocaleWithWeek {
  maximize?: () => { region?: string };
  getWeekInfo?: () => { firstDay: number };
  weekInfo?: { firstDay: number };
}

/** First day of the week of a locale: 0 is Sunday, 1 is Monday. */
export function localeFirstDay(locale: string): number {
  try {
    const info = new Intl.Locale(locale) as unknown as LocaleWithWeek;
    const firstDay = (info.getWeekInfo?.() ?? info.weekInfo)?.firstDay;
    if (firstDay !== undefined) return firstDay % DAYS_PER_WEEK;
    return SUNDAY_REGIONS.has(info.maximize?.().region ?? '') ? 0 : 1;
  } catch {
    // Safari 12 and 13 have no Intl.Locale.
    return SUNDAY_REGIONS.has(/-([A-Z]{2})\b/.exec(locale)?.[1] ?? '') ? 0 : 1;
  }
}

/** The first year of the page of twelve years that holds `iso`. */
export function firstYearOfPage(iso: string): number {
  return Math.max(1, Math.floor(Number(iso.slice(0, 4)) / 12) * 12);
}

/** The first days of the twelve years of the page of `iso`, three per row. */
export function yearPageRows(iso: string): (string | null)[][] {
  const first = firstYearOfPage(iso);
  return [0, 3, 6, 9].map((start) =>
    [0, 1, 2].map((i) => (first + start + i <= 9999 ? toIso(first + start + i, 1, 1) : null)),
  );
}

/** The last day of the month of `iso`. */
export function lastOfMonth(iso: string): string {
  const [year = 0, month = 1] = iso.split('-').map(Number);
  return toIso(year, month, daysInMonth(year, month));
}

/** Moves to another year and month, keeping the day of `iso` or the last one of a shorter month. */
export function withYearMonth(iso: string, year: number, month: number): string {
  const day = Number(iso.slice(8, 10)) || 1;
  return toIso(year, month, Math.min(day, daysInMonth(year, month)));
}
