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

  it('shows a spinner and aria-busy on a loading item and ignores clicks', async () => {
    const onSelect = vi.fn();
    const loadingItems: DropdownMenuItem[] = [
      { id: 'sync', text: 'Sync', loading: true, onSelect },
    ];
    render(<DropdownMenu text="Actions" items={loadingItems} onSelect={onSelect} />);

    await userEvent.click(screen.getByRole('button', { name: 'Actions' }));
    const item = screen.getByRole('menuitem', { name: /Sync/ });

    expect(item).toHaveAttribute('aria-busy', 'true');
    expect(item.querySelector('.trazos-loading-spinner')).not.toBeNull();

    await userEvent.click(item);
    expect(onSelect).not.toHaveBeenCalled();
    expect(screen.getByRole('menu')).toBeInTheDocument();
  });

  it('keeps the menu open with a spinner during an async onSelect and closes when it resolves', async () => {
    let resolveAction!: () => void;
    const onItemSelect = vi.fn(
      () =>
        new Promise<void>((resolve) => {
          resolveAction = resolve;
        }),
    );
    const asyncItems: DropdownMenuItem[] = [
      { id: 'approve', text: 'Approve', onSelect: onItemSelect },
    ];
    render(<DropdownMenu text="Actions" items={asyncItems} />);

    await userEvent.click(screen.getByRole('button', { name: 'Actions' }));
    const item = screen.getByRole('menuitem', { name: 'Approve' });
    await userEvent.click(item);

    expect(onItemSelect).toHaveBeenCalledTimes(1);
    expect(screen.getByRole('menu')).toBeInTheDocument();
    expect(item).toHaveAttribute('aria-busy', 'true');
    expect(item.querySelector('.trazos-loading-spinner')).not.toBeNull();

    // Second click while loading must not re-invoke the handler.
    await userEvent.click(item);
    expect(onItemSelect).toHaveBeenCalledTimes(1);

    resolveAction();
    await waitFor(() => expect(screen.queryByRole('menu')).not.toBeInTheDocument());
  });

  it('exposes disabledReason via aria-describedby and title on a focusable aria-disabled item', async () => {
    const onSelect = vi.fn();
    const itemsWithReason: DropdownMenuItem[] = [
      { id: 'approve', text: 'Approve', disabled: true, disabledReason: 'Already approved' },
    ];
    const { container } = render(
      <DropdownMenu text="Actions" items={itemsWithReason} onSelect={onSelect} />,
    );

    await userEvent.click(screen.getByRole('button', { name: 'Actions' }));
    const item = screen.getByRole('menuitem', { name: /Approve/ });

    expect(item).not.toHaveAttribute('disabled');
    expect(item).toHaveAttribute('aria-disabled', 'true');
    expect(item).toHaveAttribute('tabindex', '-1');
    expect(item).toHaveAttribute('title', 'Already approved');

    const describedBy = item.getAttribute('aria-describedby');
    expect(describedBy).toBeTruthy();
    expect(document.getElementById(describedBy ?? '')).toHaveTextContent('Already approved');

    item.focus();
    expect(item).toHaveFocus();

    await userEvent.click(item);
    expect(onSelect).not.toHaveBeenCalled();
    expect(screen.getByRole('menu')).toBeInTheDocument();

    await expectNoA11yViolations(container);
  });

  it('keeps aria-busy and blocks re-invoke when parent re-renders with new item objects while pending', async () => {
    let resolveAction!: () => void;
    const onItemSelect = vi.fn(
      () =>
        new Promise<void>((resolve) => {
          resolveAction = resolve;
        }),
    );
    const makeItems = (): DropdownMenuItem[] => [
      { id: 'approve', text: 'Approve', onSelect: onItemSelect },
    ];
    const { rerender } = render(<DropdownMenu text="Actions" items={makeItems()} />);

    await userEvent.click(screen.getByRole('button', { name: 'Actions' }));
    await userEvent.click(screen.getByRole('menuitem', { name: 'Approve' }));

    expect(screen.getByRole('menuitem', { name: 'Approve' })).toHaveAttribute('aria-busy', 'true');

    // Re-render with fresh item objects.
    rerender(<DropdownMenu text="Actions" items={makeItems()} />);

    const itemAfterRerender = screen.getByRole('menuitem', { name: 'Approve' });
    expect(itemAfterRerender).toHaveAttribute('aria-busy', 'true');
    expect(itemAfterRerender.querySelector('.trazos-loading-spinner')).not.toBeNull();

    await userEvent.click(itemAfterRerender);
    expect(onItemSelect).toHaveBeenCalledTimes(1);

    resolveAction();
    await waitFor(() => expect(screen.queryByRole('menu')).not.toBeInTheDocument());
  });

  it('clears aria-busy, surfaces error, and leaves menu open when onSelect rejects', async () => {
    const errorSpy = vi.spyOn(console, 'error').mockImplementation(() => {});
    try {
      let rejectAction!: (err: Error) => void;
      const onItemSelect = vi.fn(
        () =>
          new Promise<void>((_, reject) => {
            rejectAction = reject;
          }),
      );
      const asyncItems: DropdownMenuItem[] = [
        { id: 'approve', text: 'Approve', onSelect: onItemSelect },
      ];
      render(<DropdownMenu text="Actions" items={asyncItems} />);

      await userEvent.click(screen.getByRole('button', { name: 'Actions' }));
      const item = screen.getByRole('menuitem', { name: 'Approve' });
      await userEvent.click(item);

      expect(item).toHaveAttribute('aria-busy', 'true');

      rejectAction(new Error('network down'));

      await waitFor(() => expect(item).not.toHaveAttribute('aria-busy'));
      expect(item.querySelector('.trazos-loading-spinner')).toBeNull();
      expect(screen.getByRole('menu')).toBeInTheDocument();
      expect(errorSpy).toHaveBeenCalled();
    } finally {
      errorSpy.mockRestore();
    }
  });

  it('does not throw if unmounted while async onSelect is pending and resolves later', async () => {
    let resolveAction!: () => void;
    const onItemSelect = vi.fn(
      () =>
        new Promise<void>((resolve) => {
          resolveAction = resolve;
        }),
    );
    const asyncItems: DropdownMenuItem[] = [
      { id: 'approve', text: 'Approve', onSelect: onItemSelect },
    ];
    const { unmount } = render(<DropdownMenu text="Actions" items={asyncItems} />);

    await userEvent.click(screen.getByRole('button', { name: 'Actions' }));
    await userEvent.click(screen.getByRole('menuitem', { name: 'Approve' }));

    unmount();
    resolveAction();
    await Promise.resolve();
  });

  it('does not navigate or call onSelect on an aria-disabled link item', async () => {
    const onSelect = vi.fn();
    const linkItems: DropdownMenuItem[] = [
      { id: 'copy', text: 'Duplicate', href: '/payroll/12', disabled: true, onSelect },
    ];
    render(<DropdownMenu text="Actions" items={linkItems} onSelect={onSelect} />);

    await userEvent.click(screen.getByRole('button', { name: 'Actions' }));
    const item = screen.getByRole('menuitem', { name: 'Duplicate' });

    expect(item).toHaveAttribute('aria-disabled', 'true');
    expect(item).not.toHaveAttribute('href');

    await userEvent.click(item);
    expect(onSelect).not.toHaveBeenCalled();
    expect(screen.getByRole('menu')).toBeInTheDocument();
  });

  it('marks the trigger busy with a spinner and disables it when closed via outside click while async onSelect is pending, then restores on resolve', async () => {
    let resolveAction!: () => void;
    const onItemSelect = vi.fn(
      () =>
        new Promise<void>((resolve) => {
          resolveAction = resolve;
        }),
    );
    const asyncItems: DropdownMenuItem[] = [
      { id: 'approve', text: 'Approve', onSelect: onItemSelect },
    ];
    render(
      <div>
        <button type="button">Confirm</button>
        <DropdownMenu text="Actions" items={asyncItems} />
      </div>,
    );

    await userEvent.click(screen.getByRole('button', { name: 'Actions' }));
    await userEvent.click(screen.getByRole('menuitem', { name: 'Approve' }));

    expect(screen.getByRole('menuitem', { name: 'Approve' })).toHaveAttribute('aria-busy', 'true');

    // Clicking outside (e.g. a confirm dialog button) closes the menu while the handler is still running.
    await userEvent.click(screen.getByRole('button', { name: 'Confirm' }));

    expect(screen.queryByRole('menu')).not.toBeInTheDocument();
    const trigger = screen.getByRole('button', { name: 'Actions' });
    expect(trigger).toHaveAttribute('aria-expanded', 'false');
    expect(trigger).toHaveAttribute('aria-busy', 'true');
    expect(trigger).toHaveAttribute('aria-disabled', 'true');
    expect(trigger).toBeEnabled();
    expect(trigger.querySelector('.trazos-loading-spinner')).not.toBeNull();

    // Clicking the busy trigger must not reopen the menu.
    await userEvent.click(trigger);
    expect(screen.queryByRole('menu')).not.toBeInTheDocument();

    resolveAction();
    await waitFor(() => expect(trigger).not.toHaveAttribute('aria-busy'));
    expect(trigger).not.toHaveAttribute('aria-disabled');
    expect(trigger).toBeEnabled();
    expect(trigger.querySelector('.trazos-loading-spinner')).toBeNull();

    await userEvent.click(trigger);
    expect(screen.getByRole('menu')).toBeInTheDocument();
  });

  it('marks the trigger busy when closed via Escape while async onSelect is pending and restores when it rejects', async () => {
    const errorSpy = vi.spyOn(console, 'error').mockImplementation(() => {});
    try {
      let rejectAction!: (err: Error) => void;
      const onItemSelect = vi.fn(
        () =>
          new Promise<void>((_, reject) => {
            rejectAction = reject;
          }),
      );
      const asyncItems: DropdownMenuItem[] = [
        { id: 'fail', text: 'Fail', onSelect: onItemSelect },
      ];
      render(<DropdownMenu text="Actions" items={asyncItems} />);

      await userEvent.click(screen.getByRole('button', { name: 'Actions' }));
      await userEvent.click(screen.getByRole('menuitem', { name: 'Fail' }));

      await userEvent.keyboard('{Escape}');

      expect(screen.queryByRole('menu')).not.toBeInTheDocument();
      const trigger = screen.getByRole('button', { name: 'Actions' });
      expect(trigger).toHaveAttribute('aria-busy', 'true');
      expect(trigger).toHaveAttribute('aria-disabled', 'true');
      expect(trigger).toBeEnabled();
      expect(trigger.querySelector('.trazos-loading-spinner')).not.toBeNull();

      rejectAction(new Error('network down'));

      await waitFor(() => expect(trigger).not.toHaveAttribute('aria-busy'));
      expect(trigger).not.toHaveAttribute('aria-disabled');
      expect(trigger).toBeEnabled();
      expect(trigger.querySelector('.trazos-loading-spinner')).toBeNull();
    } finally {
      errorSpy.mockRestore();
    }
  });

  it('keeps focus on the trigger when closed via Escape while pending and restores focus lost to body without stealing focus moved elsewhere', async () => {
    let resolveFirst!: () => void;
    const asyncItems1: DropdownMenuItem[] = [
      { id: 'approve', text: 'Approve', onSelect: () => new Promise<void>((r) => { resolveFirst = r; }) },
    ];
    const { unmount } = render(<DropdownMenu text="Actions" items={asyncItems1} />);
    const trigger1 = screen.getByRole('button', { name: 'Actions' });
    trigger1.focus();
    await userEvent.keyboard('{Enter}');
    await userEvent.click(screen.getByRole('menuitem', { name: 'Approve' }));

    await userEvent.keyboard('{Escape}');
    expect(trigger1).toHaveFocus();

    resolveFirst();
    await waitFor(() => expect(trigger1).not.toHaveAttribute('aria-busy'));
    expect(trigger1).toHaveFocus();
    unmount();

    // Focus moved elsewhere (e.g. confirm dialog or another control) must not be stolen.
    let resolveSecond!: () => void;
    const asyncItems2: DropdownMenuItem[] = [
      { id: 'approve', text: 'Approve', onSelect: () => new Promise<void>((r) => { resolveSecond = r; }) },
    ];
    const { unmount: unmount2 } = render(
      <div>
        <button type="button">Other</button>
        <DropdownMenu text="Actions" items={asyncItems2} />
      </div>,
    );
    await userEvent.click(screen.getByRole('button', { name: 'Actions' }));
    await userEvent.click(screen.getByRole('menuitem', { name: 'Approve' }));
    const other = screen.getByRole('button', { name: 'Other' });
    await userEvent.click(other);
    expect(other).toHaveFocus();

    resolveSecond();
    await waitFor(() =>
      expect(screen.getByRole('button', { name: 'Actions' })).not.toHaveAttribute('aria-busy'),
    );
    expect(other).toHaveFocus();
    unmount2();

    // Focus lost to document.body while busy is restored to the trigger on completion.
    let resolveThird!: () => void;
    const asyncItems3: DropdownMenuItem[] = [
      { id: 'approve', text: 'Approve', onSelect: () => new Promise<void>((r) => { resolveThird = r; }) },
    ];
    render(
      <div>
        <button type="button">Outside</button>
        <DropdownMenu text="Actions" items={asyncItems3} />
      </div>,
    );
    await userEvent.click(screen.getByRole('button', { name: 'Actions' }));
    await userEvent.click(screen.getByRole('menuitem', { name: 'Approve' }));
    const outside = screen.getByRole('button', { name: 'Outside' });
    await userEvent.click(outside);
    outside.blur();
    expect(document.activeElement).toBe(document.body);

    resolveThird();
    const trigger3 = screen.getByRole('button', { name: 'Actions' });
    await waitFor(() => expect(trigger3).not.toHaveAttribute('aria-busy'));
    expect(trigger3).toHaveFocus();
  });

  it('keeps custom trigger accessible name while busy when no label prop is given', async () => {
    let resolveAction!: () => void;
    const asyncItems: DropdownMenuItem[] = [
      { id: 'approve', text: 'Approve', onSelect: () => new Promise<void>((r) => { resolveAction = r; }) },
    ];
    render(
      <div>
        <button type="button">Confirm</button>
        <DropdownMenu items={asyncItems} trigger={<span>Row menu</span>} />
      </div>,
    );

    await userEvent.click(screen.getByRole('button', { name: 'Row menu' }));
    await userEvent.click(screen.getByRole('menuitem', { name: 'Approve' }));
    await userEvent.click(screen.getByRole('button', { name: 'Confirm' }));

    const trigger = screen.getByRole('button', { name: 'Row menu' });
    expect(trigger).toHaveAttribute('aria-busy', 'true');
    expect(trigger).toHaveAttribute('aria-disabled', 'true');
    expect(trigger.querySelector('.trazos-loading-spinner')).not.toBeNull();
    expect(trigger.querySelector('.trazos-visually-hidden')).toHaveTextContent('Row menu');

    resolveAction();
    await waitFor(() => expect(trigger).not.toHaveAttribute('aria-busy'));
    expect(trigger.querySelector('.trazos-visually-hidden')).toBeNull();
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

  it('shows spinner on the ⋯ trigger, sets aria-busy and disables it when closed while async action is pending, then restores', async () => {
    let resolveAction!: () => void;
    const onItemSelect = vi.fn(
      () =>
        new Promise<void>((resolve) => {
          resolveAction = resolve;
        }),
    );
    const asyncItems: DropdownMenuItem[] = [
      { id: 'delete', text: 'Delete', danger: true, onSelect: onItemSelect },
    ];
    render(
      <div>
        <button type="button">Confirm</button>
        <RowActions items={asyncItems} />
      </div>,
    );

    await userEvent.click(screen.getByRole('button', { name: 'More actions' }));
    await userEvent.click(screen.getByRole('menuitem', { name: 'Delete' }));

    await userEvent.click(screen.getByRole('button', { name: 'Confirm' }));

    expect(screen.queryByRole('menu')).not.toBeInTheDocument();
    const trigger = screen.getByRole('button', { name: 'More actions' });
    expect(trigger).toHaveAttribute('aria-busy', 'true');
    expect(trigger).toHaveAttribute('aria-disabled', 'true');
    expect(trigger).toBeEnabled();
    expect(trigger.querySelector('.trazos-loading-spinner')).not.toBeNull();
    expect(trigger.querySelector('.trazos-visually-hidden .trazos-row-actions-icon')).not.toBeNull();

    resolveAction();
    await waitFor(() => expect(trigger).not.toHaveAttribute('aria-busy'));
    expect(trigger).not.toHaveAttribute('aria-disabled');
    expect(trigger).toBeEnabled();
    expect(trigger.querySelector('.trazos-loading-spinner')).toBeNull();
    expect(trigger.querySelector('.trazos-visually-hidden')).toBeNull();
    expect(trigger.querySelector('.trazos-row-actions-icon')).not.toBeNull();
  });
});
