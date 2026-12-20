import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { DateInput, type DateInputProps } from './index';
import { addMonths, localeFirstDay, monthWeeks } from './calendar';
import { expectNoA11yViolations } from '../../../test/a11y';

const open = async (props: Partial<DateInputProps> = {}) => {
  const onValueChange = vi.fn();
  const view = render(
    <DateInput id="start" label="Start" locale="es-CO" firstDayOfWeek={1} defaultValue="2026-11-27" onValueChange={onValueChange} {...props} />,
  );
  await userEvent.click(screen.getByRole('button', { name: /^Choose/ }));
  return { ...view, onValueChange };
};
const focusedDay = () => document.activeElement?.textContent;

describe('DateInput calendar', () => {
  it('is offered only by an editable field with a culture', () => {
    const { rerender } = render(<DateInput label="Start" />);
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
    rerender(<DateInput label="Start" locale="es-CO" native />);
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
    rerender(<DateInput label="Start" locale="es-CO" readOnly />);
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
    rerender(<DateInput label="Start" locale="es-CO" disabled />);
    expect(screen.getByRole('button')).toBeDisabled();
  });

  it('opens on the month of the value, in the culture, with the day focused', async () => {
    const { container } = await open();
    const dialog = screen.getByRole('dialog', { name: 'Choose date: Start' });
    expect(within(dialog).getByRole('grid', { name: 'Noviembre 2026' })).toBeInTheDocument();
    expect(within(dialog).getAllByRole('columnheader')[0]).toHaveAttribute('abbr', 'lunes');
    expect(focusedDay()).toBe('27');
    await expectNoA11yViolations(container);
  });

  it('picks a day, writes it in the culture and returns the focus', async () => {
    const { onValueChange } = await open();
    await userEvent.click(screen.getByRole('button', { name: /\b3 de noviembre/ }));
    expect(onValueChange).toHaveBeenCalledWith('2026-11-03');
    expect(screen.getByRole('textbox')).toHaveValue('03/11/2026');
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: /^Choose/ })).toHaveFocus();
  });

  it.each([
    ['{ArrowRight}', '28', 'Noviembre 2026'],
    ['{ArrowUp}', '20', 'Noviembre 2026'],
    ['{Home}', '23', 'Noviembre 2026'],
    ['{End}', '29', 'Noviembre 2026'],
    ['{PageDown}', '27', 'Diciembre 2026'],
    ['{Shift>}{PageUp}{/Shift}', '27', 'Noviembre 2025'],
  ])('moves with %s', async (keys, day, month) => {
    await open();
    await userEvent.keyboard(keys);
    expect(focusedDay()).toBe(day);
    expect(screen.getByRole('grid', { name: month })).toBeInTheDocument();
  });

  it('closes with Escape and with a click outside, without a change', async () => {
    const { onValueChange } = await open();
    await userEvent.keyboard('{Escape}');
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: /^Choose/ }));
    await userEvent.click(document.body);
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(onValueChange).not.toHaveBeenCalled();
  });

  it('does not pick or reach a day out of range', async () => {
    const { onValueChange } = await open({ min: '2026-11-26', max: '2026-11-28' });
    const day = screen.getByRole('button', { name: /10 de noviembre/ });
    expect(day).toHaveAttribute('aria-disabled', 'true');
    await userEvent.click(day);
    expect(onValueChange).not.toHaveBeenCalled();
    screen.getByRole('button', { name: /27 de noviembre/ }).focus();
    await userEvent.keyboard('{PageDown}');
    expect(focusedDay()).toBe('28');
  });

  it('picks the first day of a month in month mode', async () => {
    const { onValueChange } = await open({ monthOnly: true });
    await userEvent.click(screen.getByRole('button', { name: /febrero/ }));
    expect(onValueChange).toHaveBeenCalledWith('2026-02-01');
  });

  it('keeps the last day of shorter months and knows the first day of the week', () => {
    expect(addMonths('2026-01-31', 1)).toBe('2026-02-28');
    expect(addMonths('2026-01-15', -1)).toBe('2025-12-15');
    expect(monthWeeks('2026-11-01', 1)[0]).toEqual([null, null, null, null, null, null, '2026-11-01']);
    expect(localeFirstDay('en-US')).toBe(0);
    expect(localeFirstDay('es-ES')).toBe(1);
  });
});
