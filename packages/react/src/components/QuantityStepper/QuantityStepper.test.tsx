import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createRef, useState } from 'react';
import { describe, expect, it, vi } from 'vitest';
import { QuantityStepper, type QuantityStepperProps } from './index';
import { TrazosLocalizationProvider, localizationEn, localizationEs } from '../../localization';
import { expectNoA11yViolations } from '../../../test/a11y';

function Controlled({ initial = 1, ...props }: Omit<QuantityStepperProps, 'value'> & { initial?: number }) {
  const [value, setValue] = useState<number>(initial);
  return (
    <>
      <QuantityStepper
        label="Units"
        {...props}
        value={value}
        onValueChange={(next) => {
          props.onValueChange?.(next);
          setValue(next);
        }}
      />
      <output>{value}</output>
    </>
  );
}

describe('QuantityStepper', () => {
  it('increments and decrements and announces the value via aria-live', async () => {
    const user = userEvent.setup();
    render(<Controlled initial={2} />);

    const group = screen.getByRole('group', { name: 'Units' });
    const live = group.querySelector('[aria-live="polite"]');
    expect(live).toHaveTextContent('2');

    await user.click(screen.getByRole('button', { name: 'Increase' }));
    expect(live).toHaveTextContent('3');
    expect(screen.getByRole('status')).toHaveTextContent('3');

    await user.click(screen.getByRole('button', { name: 'Decrease' }));
    expect(live).toHaveTextContent('2');
  });

  it('clamps to min/max, respects step, and disables buttons at the bounds', async () => {
    const user = userEvent.setup();
    render(<Controlled initial={0} min={0} max={3} step={2} />);

    const dec = screen.getByRole('button', { name: 'Decrease' });
    const inc = screen.getByRole('button', { name: 'Increase' });

    expect(dec).toBeDisabled();
    expect(inc).toBeEnabled();

    await user.click(inc);
    expect(screen.getByRole('status')).toHaveTextContent('2');
    expect(dec).toBeEnabled();

    await user.click(inc);
    expect(screen.getByRole('status')).toHaveTextContent('3');
    expect(inc).toBeDisabled();

    await user.click(dec);
    expect(screen.getByRole('status')).toHaveTextContent('1');

    await user.click(dec);
    expect(screen.getByRole('status')).toHaveTextContent('0');
    expect(dec).toBeDisabled();
  });

  it('disables both buttons when disabled', async () => {
    const user = userEvent.setup();
    const onValueChange = vi.fn();
    render(<QuantityStepper label="Units" defaultValue={5} disabled onValueChange={onValueChange} />);

    const dec = screen.getByRole('button', { name: 'Decrease' });
    const inc = screen.getByRole('button', { name: 'Increase' });

    expect(dec).toBeDisabled();
    expect(inc).toBeDisabled();

    await user.click(inc);
    await user.click(dec);
    expect(onValueChange).not.toHaveBeenCalled();
  });

  it('works uncontrolled from defaultValue', async () => {
    const user = userEvent.setup();
    const onValueChange = vi.fn();
    render(<QuantityStepper aria-label="Row units" defaultValue={4} onValueChange={onValueChange} />);

    const group = screen.getByRole('group', { name: 'Row units' });
    expect(group.querySelector('[aria-live="polite"]')).toHaveTextContent('4');

    await user.click(screen.getByRole('button', { name: 'Increase' }));
    expect(onValueChange).toHaveBeenCalledWith(5);
    expect(group.querySelector('[aria-live="polite"]')).toHaveTextContent('5');
  });

  it('uses localized Decrease and Increase labels in English and Spanish', () => {
    const { rerender } = render(
      <TrazosLocalizationProvider localization={localizationEn}>
        <QuantityStepper label="Units" defaultValue={1} />
      </TrazosLocalizationProvider>,
    );
    expect(screen.getByRole('button', { name: 'Decrease' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Increase' })).toBeInTheDocument();

    rerender(
      <TrazosLocalizationProvider localization={localizationEs}>
        <QuantityStepper label="Unidades" defaultValue={1} />
      </TrazosLocalizationProvider>,
    );
    expect(screen.getByRole('button', { name: 'Disminuir' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Aumentar' })).toBeInTheDocument();
  });

  it('forwards ref, helperText, error and has no accessibility violations', async () => {
    const ref = createRef<HTMLDivElement>();
    const { container, rerender } = render(
      <QuantityStepper ref={ref} id="qty" label="Units" defaultValue={1} min={0} helperText="Max 10" required />,
    );
    const group = screen.getByRole('group', { name: /Units/ });
    expect(ref.current).toBe(group);
    expect(group).toHaveAttribute('id', 'qty');
    expect(group).toHaveAccessibleDescription('Max 10');
    await expectNoA11yViolations(container);

    rerender(<QuantityStepper label="Units" defaultValue={0} error="Select at least 1." />);
    expect(screen.getByRole('alert')).toHaveTextContent('Select at least 1.');
    expect(screen.getByRole('group', { name: 'Units' })).toHaveAccessibleDescription('Select at least 1.');
    await expectNoA11yViolations(container);
  });

  it('has no accessibility violations in compact table-row mode without visible label', async () => {
    const { container } = render(<QuantityStepper aria-label="Order line quantity" defaultValue={2} min={0} max={5} />);
    await expectNoA11yViolations(container);
  });
});
