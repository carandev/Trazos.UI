import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { Stack } from './Stack';

describe('Stack', () => {
  it('is a vertical column with medium gap by default', () => {
    render(<Stack data-testid="s" />);
    expect(screen.getByTestId('s')).toHaveClass('trazos-stack-vertical', 'trazos-stack-gap-md');
    expect(screen.getByTestId('s')).not.toHaveClass('trazos-stack-wrap');
  });

  it('applies direction, gap, alignment and wrap', () => {
    render(<Stack data-testid="s" direction="horizontal" gap="xs" align="center" justify="between" wrap className="extra" />);
    expect(screen.getByTestId('s')).toHaveClass(
      'trazos-stack-horizontal', 'trazos-stack-gap-xs', 'trazos-stack-align-center',
      'trazos-stack-justify-between', 'trazos-stack-wrap', 'extra',
    );
  });

  it('only stacks on mobile when it is horizontal', () => {
    const { rerender } = render(<Stack data-testid="s" direction="horizontal" stackOnMobile />);
    expect(screen.getByTestId('s')).toHaveClass('trazos-stack-responsive');
    rerender(<Stack data-testid="s" stackOnMobile />);
    expect(screen.getByTestId('s')).toHaveClass('trazos-stack-vertical');
  });
});
