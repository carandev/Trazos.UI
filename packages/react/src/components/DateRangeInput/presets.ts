import type { DateRangePreset } from '../DateInput';
import { addDays, addMonths, lastOfMonth } from '../DateInput/calendar';

const monthOf = (iso: string) => ({ start: `${iso.slice(0, 7)}-01`, end: lastOfMonth(iso) });

/** Ready-made shortcuts for the calendar of a `DateRangeInput`. */
export const dateRangePresets = {
  /** The last `days` days, today included. */
  lastDays(label: string, days: number): DateRangePreset {
    if (!Number.isInteger(days) || days < 1) throw new RangeError('days must be a whole number of at least 1.');
    return { label, range: (today) => ({ start: addDays(today, 1 - days), end: today }) };
  },
  /** From the first to the last day of the current month. */
  thisMonth(label: string): DateRangePreset {
    return { label, range: (today) => monthOf(today) };
  },
  /** From the first to the last day of the previous month. */
  previousMonth(label: string): DateRangePreset {
    return { label, range: (today) => monthOf(addMonths(`${today.slice(0, 7)}-01`, -1)) };
  },
};
