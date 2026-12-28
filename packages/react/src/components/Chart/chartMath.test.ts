import { describe, expect, it } from 'vitest';
import { localizationDefault, localizationEs } from '../../localization';
import { colorSlots, compactNumber, fitText, labelStep, niceStep, niceTicks, percentText, slotColor } from './chartMath';
import type { ChartSeries } from './types';

const series = (keys: string[]): ChartSeries[] => keys.map((key) => ({ key, name: key, points: [] }));

describe('chart math', () => {
  it('rounds the step of the axis to 1, 2, 2.5 or 5 times a power of ten', () => {
    expect(niceStep(0.7)).toBe(1);
    expect(niceStep(1.6)).toBe(2);
    expect(niceStep(2.2)).toBe(2.5);
    expect(niceStep(37)).toBe(50);
    expect(niceStep(7_300_000)).toBe(10_000_000);
  });

  it('covers the domain with round ticks that start at its low end', () => {
    expect(niceTicks({ min: 0, max: 47 }, 5)).toEqual([0, 10, 20, 30, 40, 50]);
    expect(niceTicks({ min: -12, max: 30 }, 4)).toEqual([-20, 0, 20, 40]);
    expect(niceTicks({ min: 0, max: 0.3 }, 3)).toEqual([0, 0.1, 0.2, 0.3]);
    expect(niceTicks({ min: 0, max: 0 }, 4)).toEqual([0, 0.25, 0.5, 0.75, 1]);
  });

  it('writes compact numbers with the texts of the localization', () => {
    expect(compactNumber(12_000_000, 'en-US', localizationDefault)).toBe('12M');
    expect(compactNumber(12_000_000, 'es-CO', localizationEs)).toBe('12 M');
    expect(compactNumber(2_500, 'es-CO', localizationEs)).toBe('2,5 mil');
    expect(compactNumber(1_250_000_000, 'es-CO', localizationEs)).toBe('1,25 mil M');
    expect(compactNumber(-400_000, 'en-US', localizationDefault)).toBe('-400K');
    expect(compactNumber(750, 'en-US', localizationDefault)).toBe('750');
  });

  it('writes percents of the locale', () => {
    expect(percentText(40, 'en-US')).toBe('40%');
  });

  it('gives each series the color of its position, and gray past the fifth', () => {
    const slots = colorSlots(series(['a', 'b', 'c', 'd', 'e', 'f']), undefined);
    expect(slots).toEqual([0, 1, 2, 3, 4, null]);
    expect(slotColor(slots[0] ?? null)).toBe('var(--trazos-chart-1)');
    expect(slotColor(null)).toBe('var(--trazos-chart-muted)');
  });

  it('colors only the emphasized series, in their order, and mutes the rest', () => {
    expect(colorSlots(series(['2021', '2022', '2023', '2024']), ['2024', '2022'])).toEqual([null, 0, null, 1]);
  });

  it('ignores emphasized keys that match no series', () => {
    expect(colorSlots(series(['a', 'b']), ['zzz'])).toEqual([0, 1]);
  });

  it('skips category labels that would overlap', () => {
    expect(labelStep(['Jan', 'Feb', 'Mar'], 80)).toBe(1);
    expect(labelStep(['Jan', 'Feb', 'Mar'], 14)).toBe(2);
  });

  it('shortens a text to the room it has', () => {
    expect(fitText('Short', 100)).toBe('Short');
    expect(fitText('A very long employee name', 40)).toBe('A ver…');
  });
});
