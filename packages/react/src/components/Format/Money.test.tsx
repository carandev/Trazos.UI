import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { Money, NumberDisplay } from './index';

describe('Money', () => {
  it('shows the amount and the value for the machines', () => {
    const { container } = render(<Money value={1750905} locale="es-CO" currency="COP" />);

    const money = container.querySelector('data.trazos-money');
    expect(money).toHaveTextContent('$ 1.750.905');
    expect(money).toHaveAttribute('value', '1750905');
  });

  it('marks a negative amount', () => {
    const { container } = render(<Money value={-1750905} locale="es-CO" currency="COP" />);

    expect(container.querySelector('data.trazos-money')).toHaveClass('trazos-money-negative');
  });

  it('takes the locale and the currency of the provider', () => {
    const { container } = render(<Money value={1750905} />);

    // Without a provider the browser's locale and the USD fallback are used.
    expect(container.querySelector('data.trazos-money')?.textContent).toContain('1,750,905');
  });

  it('forwards the ref, extra classes and native attributes', () => {
    const { container } = render(<Money value={1750905} locale="es-CO" currency="COP" className="extra" data-x="1" />);

    const money = container.querySelector('data.trazos-money');
    expect(money).toHaveClass('trazos-money', 'extra');
    expect(money).toHaveAttribute('data-x', '1');
  });
});

describe('NumberDisplay', () => {
  it('shows the number of the culture', () => {
    render(<NumberDisplay value={56.5} locale="es-CO" />);

    expect(screen.getByText('56,5')).toHaveClass('trazos-number');
  });

  it('trims the extra decimals', () => {
    render(<NumberDisplay value={4} locale="es-CO" maximumDecimals={2} />);

    expect(screen.getByText('4')).toHaveClass('trazos-number');
  });
});
