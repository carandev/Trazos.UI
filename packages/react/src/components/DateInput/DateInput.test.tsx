import { fireEvent, render, screen } from '@testing-library/react';
import { createRef, useState } from 'react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { DateInput, type DateInputProps } from './index';
import { localizationEs } from '../../localization';
import { TrazosLocalizationProvider } from '../../localization';
import { expectNoA11yViolations } from '../../../test/a11y';

function Controlled({ initial = null, ...props }: Omit<DateInputProps, 'value'> & { initial?: string | null }) {
  const [value, setValue] = useState<string | null>(initial);
  return (
    <>
      <DateInput
        label="Start"
        {...props}
        value={value}
        onValueChange={(v) => {
          props.onValueChange?.(v);
          setValue(v);
        }}
      />
      <output>{JSON.stringify(value)}</output>
    </>
  );
}

const input = () => screen.getByLabelText('Start');

describe('DateInput', () => {
  it('renders a native date input with min and max inside the shared field frame', () => {
    const { container } = render(<DateInput label="Start" min="2026-01-01" max="2026-12-31" value="2026-03-15" />);
    expect(input()).toHaveAttribute('type', 'date');
    expect(input()).toHaveAttribute('min', '2026-01-01');
    expect(input()).toHaveAttribute('max', '2026-12-31');
    expect(input()).toHaveValue('2026-03-15');
    expect(input()).toHaveClass('trazos-input-control');
    expect(input().id).toMatch(/^trazos-date-/);
    expect(container.firstElementChild).toHaveClass('trazos-input-group');
  });

  it('reports the picked date as a yyyy-MM-dd string and clears to null', () => {
    render(<Controlled />);
    fireEvent.change(input(), { target: { value: '2026-05-04' } });
    expect(screen.getByRole('status')).toHaveTextContent('"2026-05-04"');
    fireEvent.change(input(), { target: { value: '' } });
    expect(screen.getByRole('status')).toHaveTextContent('null');
  });

  it('picks a month in monthOnly mode and binds the first day of that month', () => {
    render(<Controlled monthOnly initial="2026-03-15" min="2026-01-20" max="2026-12-31" />);
    expect(input()).toHaveAttribute('type', 'month');
    expect(input()).toHaveValue('2026-03');
    expect(input()).toHaveAttribute('min', '2026-01');
    expect(input()).toHaveAttribute('max', '2026-12');
    fireEvent.change(input(), { target: { value: '2026-07' } });
    expect(screen.getByRole('status')).toHaveTextContent('"2026-07-01"');
  });

  it('shows the parse error for text that is not a date and keeps the previous value', () => {
    const onValueChange = vi.fn();
    // Browsers without a native date picker fall back to a text box.
    render(<DateInput label="Start" defaultValue="2026-01-02" onValueChange={onValueChange} parseErrorMessage="Use yyyy-mm-dd." />);
    input().setAttribute('type', 'text');
    fireEvent.change(input(), { target: { value: '2026-13-45' } });
    fireEvent.blur(input());
    expect(onValueChange).not.toHaveBeenCalled();
    expect(screen.getByRole('alert')).toHaveTextContent('Use yyyy-mm-dd.');
    expect(input()).toHaveAttribute('aria-invalid', 'true');
    fireEvent.change(input(), { target: { value: '2026-02-03' } });
    expect(onValueChange).toHaveBeenCalledWith('2026-02-03');
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('uses the default parse error message and the error prop wins', () => {
    const { rerender } = render(<DateInput label="Start" />);
    input().setAttribute('type', 'text');
    fireEvent.change(input(), { target: { value: 'tomorrow' } });
    fireEvent.blur(input());
    expect(screen.getByRole('alert')).toHaveTextContent('Enter a valid date.');
    rerender(<DateInput label="Start" error="Pick a start date." />);
    expect(screen.getByRole('alert')).toHaveTextContent('Pick a start date.');
  });

  it('works uncontrolled with defaultValue', () => {
    render(<DateInput label="Start" defaultValue="2026-04-01" />);
    expect(input()).toHaveValue('2026-04-01');
    fireEvent.change(input(), { target: { value: '2026-04-09' } });
    expect(input()).toHaveValue('2026-04-09');
  });

  it('wires helper text, required, read-only, ref and attributes', () => {
    const ref = createRef<HTMLInputElement>();
    const onChange = vi.fn();
    render(
      <DateInput ref={ref} id="start" name="start" label="Start" helperText="Monday" required readOnly onChange={onChange} />,
    );
    const field = screen.getByLabelText(/Start/);
    expect(ref.current).toBe(field);
    expect(field).toHaveAttribute('id', 'start');
    expect(field).toHaveAttribute('name', 'start');
    expect(field).toHaveAttribute('readonly');
    expect(field).toHaveAttribute('aria-required', 'true');
    expect(field).toHaveAccessibleDescription('Monday');
    fireEvent.change(field, { target: { value: '2026-01-01' } });
    expect(onChange).toHaveBeenCalledTimes(1);
  });

  it('has no accessibility violations', async () => {
    const { container } = render(<DateInput label="Start" value="2026-01-01" helperText="Help" required />);
    await expectNoA11yViolations(container);
  });

  it('keeps the native picker without a culture', () => {
    render(<DateInput label="Start" value="2026-11-27" />);
    expect(input()).toHaveAttribute('type', 'date');
    expect(input()).toHaveValue('2026-11-27');
    expect(input()).not.toHaveAttribute('placeholder');
    expect(input()).not.toHaveAttribute('inputmode');
  });

  it('shows the date the way the culture writes it', () => {
    render(<DateInput label="Start" locale="es-CO" value="2026-11-27" />);
    expect(input()).toHaveAttribute('type', 'text');
    expect(input()).toHaveValue('27/11/2026');
    expect(input()).toHaveAttribute('inputmode', 'numeric');
    expect(input()).toHaveAttribute('placeholder', 'dd/mm/yyyy');
  });

  it('localizes the letters of the placeholder', () => {
    render(
      <TrazosLocalizationProvider localization={localizationEs}>
        <DateInput label="Start" locale="es-CO" value="2026-11-27" />
      </TrazosLocalizationProvider>,
    );
    expect(input()).toHaveAttribute('placeholder', 'dd/mm/aaaa');
  });

  it('uses the locale of the provider when the prop is not given', () => {
    render(
      <TrazosLocalizationProvider locale="es-CO">
        <DateInput label="Start" value="2026-11-27" />
      </TrazosLocalizationProvider>,
    );
    expect(input()).toHaveAttribute('type', 'text');
    expect(input()).toHaveValue('27/11/2026');
  });

  it('parses the date the way the culture writes it', () => {
    const onValueChange = vi.fn();
    render(<DateInput label="Start" locale="es-CO" onValueChange={onValueChange} />);
    fireEvent.change(input(), { target: { value: '27/11/2026' } });
    expect(onValueChange).toHaveBeenCalledWith('2026-11-27');
  });

  it('reads a day or a month with one digit', () => {
    const onValueChange = vi.fn();
    render(<DateInput label="Start" locale="es-CO" onValueChange={onValueChange} />);
    fireEvent.change(input(), { target: { value: '1/12/2026' } });
    expect(onValueChange).toHaveBeenCalledWith('2026-12-01');
  });

  it('shows the month and the year of the culture in monthOnly mode', () => {
    render(<DateInput label="Start" locale="es-CO" monthOnly value="2026-11-01" />);
    expect(input()).toHaveValue('11/2026');
    expect(input()).toHaveAttribute('placeholder', 'mm/yyyy');
  });

  it('keeps the native picker when native is set, even with a culture', () => {
    render(<DateInput label="Start" locale="es-CO" native value="2026-11-27" />);
    expect(input()).toHaveAttribute('type', 'date');
    expect(input()).toHaveValue('2026-11-27');
    expect(input()).not.toHaveAttribute('placeholder');
  });

  it('shows the parse error for text that is not a date of the culture', () => {
    const onValueChange = vi.fn();
    render(<DateInput label="Start" locale="es-CO" onValueChange={onValueChange} />);
    fireEvent.change(input(), { target: { value: '27/11/26' } });
    fireEvent.blur(input());
    expect(onValueChange).not.toHaveBeenCalled();
    expect(screen.getByRole('alert')).toHaveTextContent('Enter a valid date.');
  });

  it('keeps a typed date out of the limits with an error that names the limit', () => {
    const onValueChange = vi.fn();
    render(<DateInput label="Start" locale="es-CO" min="2026-01-01" max="2026-12-31" onValueChange={onValueChange} />);
    fireEvent.change(input(), { target: { value: '01/01/2020' } });
    fireEvent.blur(input());
    expect(onValueChange).not.toHaveBeenCalled();
    expect(input()).toHaveValue('01/01/2020');
    expect(screen.getByText('Enter a date on or after 01/01/2026.')).toBeInTheDocument();
    fireEvent.change(input(), { target: { value: '01/01/2030' } });
    fireEvent.blur(input());
    expect(screen.getByText('Enter a date on or before 31/12/2026.')).toBeInTheDocument();
    fireEvent.change(input(), { target: { value: '15/06/2026' } });
    expect(onValueChange).toHaveBeenCalledWith('2026-06-15');
  });

  it('rejects a typed day that the field does not allow', () => {
    const onValueChange = vi.fn();
    render(
      <TrazosLocalizationProvider localization={localizationEs}>
        <DateInput label="Start" locale="es-CO" isDateDisabled={(d) => new Date(`${d}T00:00:00Z`).getUTCDay() === 0} onValueChange={onValueChange} />
      </TrazosLocalizationProvider>,
    );
    fireEvent.change(input(), { target: { value: '29/11/2026' } });
    fireEvent.blur(input());
    expect(onValueChange).not.toHaveBeenCalled();
    expect(screen.getByText('Esta fecha no está disponible.')).toBeInTheDocument();
  });

  it('keeps the limits of a native field too', () => {
    const onValueChange = vi.fn();
    render(<DateInput label="Start" max="2026-12-31" onValueChange={onValueChange} />);
    fireEvent.change(input(), { target: { value: '2030-01-01' } });
    fireEvent.blur(input());
    expect(onValueChange).not.toHaveBeenCalled();
    expect(screen.getByRole('alert')).toBeInTheDocument();
  });

  it.each(['27112026', '27-11-2026', '27.11.2026', '27 11 2026'])('reads %s with another separator or none', (text) => {
    const onValueChange = vi.fn();
    render(<DateInput label="Start" locale="es-CO" onValueChange={onValueChange} />);
    fireEvent.change(input(), { target: { value: text } });
    expect(onValueChange).toHaveBeenCalledWith('2026-11-27');
  });

  it.each(['2711202', '27/11/2026x', '31/02/2026', '27/11'])('rejects %s', (text) => {
    const onValueChange = vi.fn();
    render(<DateInput label="Start" locale="es-CO" onValueChange={onValueChange} />);
    fireEvent.change(input(), { target: { value: text } });
    fireEvent.blur(input());
    expect(onValueChange).not.toHaveBeenCalled();
    expect(screen.getByText('Enter a valid date.')).toBeInTheDocument();
  });

  it('reads digits in the order of the culture', () => {
    const onValueChange = vi.fn();
    render(<DateInput label="Start" locale="en-US" onValueChange={onValueChange} />);
    fireEvent.change(input(), { target: { value: '11272026' } });
    expect(onValueChange).toHaveBeenCalledWith('2026-11-27');
  });

  it('adds the separators while the date is typed', async () => {
    const onValueChange = vi.fn();
    render(<DateInput label="Start" locale="es-CO" onValueChange={onValueChange} />);
    await userEvent.type(input(), '27112026');
    expect(input()).toHaveValue('27/11/2026');
    expect(onValueChange).toHaveBeenLastCalledWith('2026-11-27');
  });

  it('does not rewrite a separator the user typed, nor a day of one digit', async () => {
    render(<DateInput label="Start" locale="es-CO" />);
    await userEvent.type(input(), '27/');
    expect(input()).toHaveValue('27/');
    await userEvent.clear(input());
    await userEvent.type(input(), '1/5/2026');
    expect(input()).toHaveValue('1/5/2026');
  });

  it('does not rewrite the date while it is being edited', async () => {
    const onValueChange = vi.fn();
    render(<Controlled locale="es-CO" initial="2026-11-27" onValueChange={onValueChange} />);
    await userEvent.click(input());
    // Delete the 7 of 27: the day 2 is already a date, but the text stays as typed.
    (input() as HTMLInputElement).setSelectionRange(2, 2);
    await userEvent.keyboard('{Backspace}');
    expect(input()).toHaveValue('2/11/2026');
    expect(onValueChange).toHaveBeenLastCalledWith('2026-11-02');
    fireEvent.blur(input());
    expect(input()).toHaveValue('02/11/2026');
  });

  it('can hide the calendar button', () => {
    render(<DateInput label="Start" locale="es-CO" showCalendarButton={false} />);
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
  });
});
