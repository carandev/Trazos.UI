import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ContextSwitcher } from './index';
import type { ContextSwitcherItem } from './index';
import { expectNoA11yViolations } from '../../../test/a11y';

const items: ContextSwitcherItem[] = [
  { id: 'acme', label: 'Acme S.A.S.', description: '900.123.456-7' },
  { id: 'globex', label: 'Globex Ltda.', description: '900.987.654-3' },
  { id: 'initech', label: 'Initech', description: '901.555.111-2' },
];

describe('ContextSwitcher', () => {
  it('is a listbox button named by its label', () => {
    render(<ContextSwitcher items={items} />);

    const trigger = screen.getByRole('button', { name: /Active context/ });
    expect(trigger).toHaveAttribute('aria-haspopup', 'listbox');
    expect(trigger).toHaveAttribute('aria-expanded', 'false');
    expect(trigger).toHaveTextContent('Select…');
  });

  it('reports the context that is chosen', async () => {
    const onChange = vi.fn();
    render(<ContextSwitcher items={items} onChange={onChange} />);

    await userEvent.click(screen.getByRole('button', { name: /Active context/ }));
    await userEvent.click(screen.getByRole('option', { name: /Globex Ltda\./ }));

    expect(onChange).toHaveBeenCalledWith('globex');
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
  });

  it('marks the chosen context', async () => {
    render(<ContextSwitcher items={items} value="globex" />);

    await userEvent.click(screen.getByRole('button', { name: /Active context/ }));

    const listbox = screen.getByRole('listbox');
    const chosen = within(listbox).getAllByRole('option').filter((option) => option.getAttribute('aria-selected') === 'true');
    expect(chosen).toHaveLength(1);
    expect(chosen[0]).toHaveTextContent('Globex Ltda.');
    expect(screen.getByRole('button', { name: /Active context/ })).toHaveTextContent('Globex Ltda.');
  });

  it('keeps the choice in the session storage', async () => {
    const onChange = vi.fn();
    render(<ContextSwitcher items={items} onChange={onChange} storageKey="trazos-context" />);

    await userEvent.click(screen.getByRole('button', { name: /Active context/ }));
    await userEvent.click(screen.getByRole('option', { name: /Globex Ltda\./ }));

    expect(window.sessionStorage.getItem('trazos-context')).toBe('globex');
  });

  it('restores the choice from the session storage', () => {
    window.sessionStorage.setItem('trazos-context', 'globex');
    const onChange = vi.fn();

    render(<ContextSwitcher items={items} onChange={onChange} storageKey="trazos-context" />);

    expect(onChange).toHaveBeenCalledWith('globex');
    expect(screen.getByRole('button', { name: /Active context/ })).toHaveTextContent('Globex Ltda.');
  });

  it('shows no filter box with a short list', async () => {
    render(<ContextSwitcher items={items} />);

    await userEvent.click(screen.getByRole('button', { name: /Active context/ }));

    expect(screen.queryByRole('textbox')).not.toBeInTheDocument();
  });

  it('shows a filter box with more than eight contexts', async () => {
    const many = Array.from({ length: 9 }, (_, index) => ({ id: `c${index}`, label: `Company ${index}` }));
    render(<ContextSwitcher items={many} />);

    await userEvent.click(screen.getByRole('button', { name: /Active context/ }));

    expect(screen.getByRole('textbox')).toBeInTheDocument();
  });

  it('has no accessibility violations', async () => {
    const { container } = render(<ContextSwitcher items={items} value="globex" />);

    await userEvent.click(screen.getByRole('button', { name: /Active context/ }));

    await expectNoA11yViolations(container);
  });
});
