import { describe, expect, it } from 'vitest';
import { autoSeparateDate, dateMask, parseDateWithPattern, shortDateFormatter } from './culture';

/** Types `keys` one by one into a field that holds `start`; `<` is Backspace. */
const type = (keys: string, mask = 'dd/MM/yyyy', start = '') => {
  let text = start;
  for (const key of keys) text = key === '<' ? text.slice(0, -1) : autoSeparateDate(text, text + key, mask);
  return text;
};

describe('date culture helpers', () => {
  it('builds the mask of a culture', () => {
    expect(dateMask(shortDateFormatter('es-CO'))).toBe('dd/MM/yyyy');
    expect(dateMask(shortDateFormatter('en-US'))).toBe('MM/dd/yyyy');
    expect(dateMask(shortDateFormatter('es-CO', true))).toBe('MM/yyyy');
  });

  it.each([
    ['27112026', '27/11/2026', ''],
    ['27/11/2026', '27/11/2026', ''],
    ['271120269', '27/11/2026', ''],
    ['27<1', '27/1', ''],
    ['27/<<5', '25/', ''],
    ['1/5/2026', '1/5/2026', ''],
    ['1990', '15/03/1990', '1503'],
  ])('typing %s gives %s', (keys, expected, start) => {
    expect(type(keys, 'dd/MM/yyyy', start)).toBe(expected);
  });

  it('leaves a change in the middle of the text as it is', () => {
    expect(autoSeparateDate('27/11/2026', '2/11/2026', 'dd/MM/yyyy')).toBe('2/11/2026');
    expect(autoSeparateDate('27/11', '27/115', 'dd/MM/yyyy')).toBe('27/11/5');
  });

  it('reads a date with other separators or none, in the order of the culture', () => {
    const colombia = shortDateFormatter('es-CO');
    expect(parseDateWithPattern(colombia, '27-11-2026')).toEqual({ year: 2026, month: 11, day: 27 });
    expect(parseDateWithPattern(colombia, '27112026')).toEqual({ year: 2026, month: 11, day: 27 });
    expect(parseDateWithPattern(shortDateFormatter('en-US'), '11272026')).toEqual({ year: 2026, month: 11, day: 27 });
    expect(parseDateWithPattern(colombia, '27/11/26')).toBeUndefined();
    expect(parseDateWithPattern(colombia, '27/11/2026 abc')).toBeUndefined();
  });
});
