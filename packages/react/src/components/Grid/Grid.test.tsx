import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { Grid, GridItem } from './Grid';

const variable = (name: string) => screen.getByTestId('g').style.getPropertyValue(name);

describe('Grid', () => {
  it('falls back to the columns of the smaller screen, within 1 to 12', () => {
    render(<Grid data-testid="g" columns={2} columnsSm={40} style={{ color: 'red' }} />);
    expect(variable('--trazos-grid-cols')).toBe('2');
    expect(variable('--trazos-grid-cols-sm')).toBe('12');
    expect(variable('--trazos-grid-cols-lg')).toBe('12');
    expect(screen.getByTestId('g').style.color).toBe('red');
  });

  it('fits its columns to a minimum width', () => {
    render(<Grid data-testid="g" minItemWidth="16rem" />);
    expect(screen.getByTestId('g')).toHaveClass('trazos-grid-auto');
    expect(variable('--trazos-grid-min')).toBe('16rem');
  });

  it('spans columns per screen', () => {
    render(<GridItem data-testid="g" span={12} spanLg={4} />);
    expect(variable('--trazos-grid-span-sm')).toBe('12');
    expect(variable('--trazos-grid-span-lg')).toBe('4');
  });
});
