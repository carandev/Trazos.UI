import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ActionList, ActionListItem } from './ActionList';
import { expectNoA11yViolations } from '../../../test/a11y';

describe('ActionList', () => {
  it('renders links, buttons and plain rows', async () => {
    const onClick = vi.fn();
    const { container } = render(
      <ActionList>
        <ActionListItem href="/a" selected>Link</ActionListItem>
        <ActionListItem onClick={onClick} trailing={<button type="button">More</button>}>Button</ActionListItem>
        <ActionListItem>Plain</ActionListItem>
      </ActionList>,
    );
    expect(screen.getByRole('link', { name: 'Link' })).toHaveAttribute('href', '/a');
    expect(screen.getByRole('link', { name: 'Link' })).toHaveAttribute('aria-current', 'true');
    await userEvent.click(screen.getByRole('button', { name: 'More' }));
    expect(onClick).not.toHaveBeenCalled();
    await userEvent.click(screen.getByRole('button', { name: 'Button' }));
    expect(onClick).toHaveBeenCalledOnce();
    expect(screen.getByText('Plain').closest('a, button')).toBeNull();
    await expectNoA11yViolations(container);
  });

  it('turns a disabled link into a disabled button', () => {
    render(<ActionList><ActionListItem href="/a" disabled>Link</ActionListItem></ActionList>);
    expect(screen.queryByRole('link')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Link' })).toBeDisabled();
  });
});
