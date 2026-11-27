import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { DropdownMenu, RowActions } from './index';
import type { DropdownMenuItem } from './index';
import { expectNoA11yViolations } from '../../../test/a11y';

const items: DropdownMenuItem[] = [
  { id: 'view', text: 'View detail' },
  { id: 'copy', text: 'Duplicate', href: '/payroll/12' },
  { id: 'sep', text: '', isSeparator: true },
  { id: 'delete', text: 'Delete', danger: true },
  { id: 'renew', text: 'Renew', disabled: true },
];

describe('DropdownMenu', () => {
  it('announces the menu it opens', () => {
    render(<DropdownMenu text="Actions" items={items} />);

    const trigger = screen.getByRole('button', { name: 'Actions' });
    expect(trigger).toHaveAttribute('aria-haspopup', 'menu');
    expect(trigger).toHaveAttribute('aria-expanded', 'false');
    expect(trigger.getAttribute('aria-controls')).toBeTruthy();
    expect(screen.queryByRole('menu')).not.toBeInTheDocument();
  });

  it('opens with a click and closes with another one', async () => {
    render(<DropdownMenu text="Actions" items={items} />);
    const trigger = screen.getByRole('button', { name: 'Actions' });

    await userEvent.click(trigger);

    const menu = screen.getByRole('menu');
    expect(trigger).toHaveAttribute('aria-expanded', 'true');
    expect(trigger.getAttribute('aria-controls')).toBe(menu.id);
    expect(within(menu).getAllByRole('menuitem')).toHaveLength(4);

    await userEvent.click(trigger);

    expect(screen.queryByRole('menu')).not.toBeInTheDocument();
  });

  it('opens with the keyboard and moves between the items', async () => {
    render(<DropdownMenu text="Actions" items={items} />);
    const trigger = screen.getByRole('button', { name: 'Actions' });

    trigger.focus();
    await userEvent.keyboard('{ArrowDown}');

    expect(screen.getByRole('menu')).toBeInTheDocument();
    expect(screen.getByRole('menuitem', { name: 'View detail' })).toHaveFocus();

    await userEvent.keyboard('{ArrowDown}');

    expect(screen.getByRole('menuitem', { name: 'Duplicate' })).toHaveFocus();

    await userEvent.keyboard('{End}');

    // "Renew" is disabled, so the last one that can be chosen is "Delete".
    expect(screen.getByRole('menuitem', { name: 'Delete' })).toHaveFocus();

    await userEvent.keyboard('{Home}');

    expect(screen.getByRole('menuitem', { name: 'View detail' })).toHaveFocus();
  });

  it('gives the focus back to the trigger when Escape closes the menu', async () => {
    render(<DropdownMenu text="Actions" items={items} />);
    const trigger = screen.getByRole('button', { name: 'Actions' });

    trigger.focus();
    await userEvent.keyboard('{Enter}');

    expect(screen.getByRole('menu')).toBeInTheDocument();
    expect(screen.getByRole('menuitem', { name: 'View detail' })).toHaveFocus();

    await userEvent.keyboard('{Escape}');

    expect(screen.queryByRole('menu')).not.toBeInTheDocument();
    expect(trigger).toHaveFocus();
  });

  it('closes the menu with Tab', async () => {
    render(<DropdownMenu text="Actions" items={items} />);
    const trigger = screen.getByRole('button', { name: 'Actions' });

    trigger.focus();
    await userEvent.keyboard('{Enter}');
    expect(screen.getByRole('menu')).toBeInTheDocument();

    await userEvent.keyboard('{Tab}');

    expect(screen.queryByRole('menu')).not.toBeInTheDocument();
  });

  it('runs the item that is chosen and closes the menu', async () => {
    const onSelect = vi.fn();
    render(<DropdownMenu text="Actions" items={items} onSelect={onSelect} />);

    await userEvent.click(screen.getByRole('button', { name: 'Actions' }));
    await userEvent.click(screen.getByRole('menuitem', { name: 'View detail' }));

    expect(onSelect).toHaveBeenCalledTimes(1);
    expect(onSelect.mock.calls[0]?.[0]).toMatchObject({ id: 'view', text: 'View detail' });
    expect(screen.queryByRole('menu')).not.toBeInTheDocument();
  });

  it('does not run a disabled item', async () => {
    const onSelect = vi.fn();
    render(<DropdownMenu text="Actions" items={items} onSelect={onSelect} />);

    await userEvent.click(screen.getByRole('button', { name: 'Actions' }));
    await userEvent.click(screen.getByRole('menuitem', { name: 'Renew' }));

    expect(onSelect).not.toHaveBeenCalled();
    expect(screen.getByRole('menu')).toBeInTheDocument();
  });

  it('renders a link item with its href', async () => {
    render(<DropdownMenu text="Actions" items={items} />);

    await userEvent.click(screen.getByRole('button', { name: 'Actions' }));

    expect(screen.getByRole('menuitem', { name: 'Duplicate' })).toHaveAttribute('href', '/payroll/12');
  });

  it('closes the menu when the user clicks outside of it', async () => {
    render(
      <div>
        <button type="button">Outside</button>
        <DropdownMenu text="Actions" items={items} />
      </div>,
    );

    await userEvent.click(screen.getByRole('button', { name: 'Actions' }));
    expect(screen.getByRole('menu')).toBeInTheDocument();

    await userEvent.click(screen.getByRole('button', { name: 'Outside' }));

    expect(screen.queryByRole('menu')).not.toBeInTheDocument();
  });

  it('has no accessibility violations', async () => {
    const { container } = render(<DropdownMenu text="Actions" items={items} />);

    await userEvent.click(screen.getByRole('button', { name: 'Actions' }));

    await expectNoA11yViolations(container);
  });
});

describe('RowActions', () => {
  it('names its trigger more actions', () => {
    render(<RowActions items={items} />);

    const trigger = screen.getByRole('button', { name: 'More actions' });
    expect(trigger).toHaveAttribute('aria-haspopup', 'menu');
    expect(trigger).toHaveAttribute('aria-expanded', 'false');
  });

  it('takes the name of the row when the app gives one', () => {
    render(<RowActions items={items} label="Actions of Juan" />);

    expect(screen.getByRole('button', { name: 'Actions of Juan' })).toBeInTheDocument();
  });

  it('opens the actions of the row', async () => {
    const onSelect = vi.fn();
    render(<RowActions items={items} onSelect={onSelect} />);

    await userEvent.click(screen.getByRole('button', { name: 'More actions' }));
    await userEvent.click(screen.getByRole('menuitem', { name: 'Delete' }));

    expect(onSelect).toHaveBeenCalledTimes(1);
    await waitFor(() => expect(screen.queryByRole('menu')).not.toBeInTheDocument());
  });
});
