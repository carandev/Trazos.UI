import { fireEvent, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';
import { describe, expect, it, vi } from 'vitest';
import { DateRangeInput, dateRangePresets, type DateRangeInputProps } from './index';
import { TrazosLocalizationProvider } from '../../localization';
import { expectNoA11yViolations } from '../../../test/a11y';

function Controlled({ initialStart = null, initialEnd = null, ...props }: Omit<DateRangeInputProps, 'start' | 'end'> & {
  initialStart?: string | null;
  initialEnd?: string | null;
}) {
  const [range, setRange] = useState({ start: initialStart, end: initialEnd });
  return (
    <>
      <DateRangeInput
        label="Vacations"
        {...props}
        start={range.start}
        end={range.end}
        onChange={(next) => {
          props.onChange?.(next);
          setRange(next);
        }}
      />
      <output>{JSON.stringify(range)}</output>
    </>
  );
}

const inputs = () => [screen.getByLabelText('Start date'), screen.getByLabelText('End date')] as const;

describe('DateRangeInput', () => {
  it('shows one label for the two dates', () => {
    render(<DateRangeInput label="Vacations" />);
    expect(screen.getByText('Vacations')).toBeInTheDocument();
    expect(inputs()).toHaveLength(2);
    expect(inputs()[0]).toHaveAccessibleName('Start date');
    expect(inputs()[1]).toHaveAccessibleName('End date');
  });

  it('shows one error when the end date is before the start date', () => {
    render(<DateRangeInput label="Vacations" start="2026-11-27" end="2026-11-01" />);
    const errors = screen.getAllByRole('alert');
    expect(errors).toHaveLength(1);
    expect(errors[0]).toHaveTextContent('The end date must be on or after the start date.');
  });

  it('shows no error when the dates are in order', () => {
    render(<DateRangeInput label="Vacations" start="2026-11-01" end="2026-11-27" />);
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('names the group for the screen readers', () => {
    render(<DateRangeInput label="Vacations" start="2026-11-27" end="2026-11-01" />);
    const error = screen.getByRole('alert');
    const errorId = error.getAttribute('id') ?? '';
    expect(errorId).not.toBe('');
    expect(screen.getByRole('group')).toHaveAttribute('aria-describedby', errorId);
  });

  it('binds both dates', () => {
    const onChange = vi.fn();
    render(<Controlled onChange={onChange} />);
    fireEvent.change(inputs()[0], { target: { value: '2026-11-27' } });
    expect(onChange).toHaveBeenCalledWith({ start: '2026-11-27', end: null });
    fireEvent.change(inputs()[1], { target: { value: '2026-12-01' } });
    expect(onChange).toHaveBeenLastCalledWith({ start: '2026-11-27', end: '2026-12-01' });
  });

  it('reads the dates the way the culture writes them', () => {
    render(
      <TrazosLocalizationProvider locale="es-CO">
        <DateRangeInput label="Vacations" start="2026-11-27" end="2026-12-01" />
      </TrazosLocalizationProvider>,
    );
    expect(inputs()[0]).toHaveValue('27/11/2026');
    expect(inputs()[1]).toHaveValue('01/12/2026');
  });

  it('shows the error of the app when it is given', () => {
    render(<DateRangeInput label="Vacations" error="Pick the period." />);
    expect(screen.getAllByRole('alert')).toHaveLength(1);
    expect(screen.getByRole('alert')).toHaveTextContent('Pick the period.');
    expect(inputs()[0]).toHaveAttribute('aria-invalid', 'true');
    expect(inputs()[1]).toHaveAttribute('aria-invalid', 'true');
  });

  it('sets aria-invalid on both inputs when the end date is before the start date, and omits it when valid', () => {
    const { rerender } = render(<DateRangeInput label="Vacations" start="2026-11-27" end="2026-11-01" />);
    expect(inputs()[0]).toHaveAttribute('aria-invalid', 'true');
    expect(inputs()[1]).toHaveAttribute('aria-invalid', 'true');

    rerender(<DateRangeInput label="Vacations" start="2026-11-01" end="2026-11-27" />);
    expect(inputs()[0]).not.toHaveAttribute('aria-invalid');
    expect(inputs()[1]).not.toHaveAttribute('aria-invalid');
  });

  it('has no accessibility violations', async () => {
    const { container } = render(
      <DateRangeInput label="Vacations" start="2026-11-27" end="2026-12-01" helperText="The days you take off" required />,
    );
    await expectNoA11yViolations(container);
  });

  it('has one calendar for both dates with a locale, and none with native fields', () => {
    const { rerender } = render(<DateRangeInput label="Trip" locale="es-CO" />);
    expect(screen.getAllByRole('button')).toHaveLength(1);
    expect(screen.getByRole('button', { name: 'Choose dates: Trip' })).toBeInTheDocument();
    rerender(<DateRangeInput label="Trip" locale="es-CO" native />);
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
  });

  it('picks the start and the end with two clicks, in order', async () => {
    const onChange = vi.fn();
    render(<Controlled locale="es-CO" initialStart="2026-11-10" onChange={onChange} />);
    await userEvent.click(screen.getByRole('button', { name: /^Choose dates/ }));
    await userEvent.click(screen.getByRole('button', { name: /20 de noviembre/ }));
    expect(screen.getByText('Choose the end date.')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: /\b4 de noviembre/ }));
    expect(onChange).toHaveBeenLastCalledWith({ start: '2026-11-04', end: '2026-11-20' });
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(inputs()[0]).toHaveValue('04/11/2026');
    expect(inputs()[1]).toHaveValue('20/11/2026');
  });

  it('highlights the current range and previews the hovered end', async () => {
    render(<Controlled locale="es-CO" initialStart="2026-11-10" initialEnd="2026-11-13" firstDayOfWeek={0} />);
    await userEvent.click(screen.getByRole('button', { name: /^Choose dates/ }));
    expect(screen.getByRole('button', { name: /10 de noviembre/ })).toHaveClass('trazos-date-picker-range-start');
    expect(screen.getByRole('button', { name: /11 de noviembre/ })).toHaveClass('trazos-date-picker-in-range');
    expect(screen.getByRole('button', { name: /13 de noviembre/ })).toHaveClass('trazos-date-picker-range-end');
    expect(screen.getAllByRole('gridcell', { selected: true })).toHaveLength(4);
    expect(screen.getAllByRole('columnheader')[0]).toHaveAttribute('abbr', 'domingo');

    await userEvent.click(screen.getByRole('button', { name: /\b2 de noviembre/ }));
    await userEvent.hover(screen.getByRole('button', { name: /\b5 de noviembre/ }));
    expect(screen.getAllByRole('gridcell', { selected: true })).toHaveLength(4);
  });

  it('picks a preset from the day of the user and disables one out of the limits', () => {
    vi.useFakeTimers({ toFake: ['Date'], now: new Date(2026, 10, 27, 12) });
    try {
      const onChange = vi.fn();
      render(
        <Controlled
          locale="es-CO"
          max="2026-11-28"
          presets={[dateRangePresets.lastDays('Last 7 days', 7), dateRangePresets.thisMonth('This month')]}
          onChange={onChange}
        />,
      );
      fireEvent.click(screen.getByRole('button', { name: /^Choose dates/ }));
      expect(screen.getByRole('button', { name: 'This month' })).toBeDisabled();
      fireEvent.click(screen.getByRole('button', { name: 'Last 7 days' }));
      expect(onChange).toHaveBeenLastCalledWith({ start: '2026-11-21', end: '2026-11-27' });
    } finally {
      vi.useRealTimers();
    }
  });

  it('builds the ranges of the ready-made presets', () => {
    expect(dateRangePresets.lastDays('x', 7).range('2026-03-31')).toEqual({ start: '2026-03-25', end: '2026-03-31' });
    expect(dateRangePresets.thisMonth('x').range('2026-03-31')).toEqual({ start: '2026-03-01', end: '2026-03-31' });
    expect(dateRangePresets.previousMonth('x').range('2026-03-31')).toEqual({ start: '2026-02-01', end: '2026-02-28' });
    expect(() => dateRangePresets.lastDays('x', 0)).toThrow(RangeError);
  });

  it('has no accessibility violations with the calendar open', async () => {
    const { container } = render(<Controlled locale="es-CO" initialStart="2026-11-10" initialEnd="2026-11-13" presets={[dateRangePresets.lastDays('Last 7 days', 7)]} />);
    await userEvent.click(screen.getByRole('button', { name: /^Choose dates/ }));
    await expectNoA11yViolations(container);
  });
});
