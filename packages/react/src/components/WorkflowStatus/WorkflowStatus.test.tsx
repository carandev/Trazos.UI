import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { WorkflowStatus } from './index';
import type { WorkflowAction, WorkflowState } from './index';
import { expectNoA11yViolations } from '../../../test/a11y';

const states: WorkflowState[] = [
  { key: 'borrador', label: 'Borrador' },
  { key: 'calculado', label: 'Calculado' },
  { key: 'aprobado', label: 'Aprobado' },
  { key: 'pagado', label: 'Pagado' },
];

describe('WorkflowStatus', () => {
  it('shows the path of states and marks the current one', () => {
    render(<WorkflowStatus states={states} current="calculado" label="Nómina" />);

    const list = screen.getByRole('list', { name: 'Nómina' });
    const items = within(list).getAllByRole('listitem');
    expect(items).toHaveLength(4);
    expect(items[0]).toHaveClass('trazos-stepper-complete');
    expect(items[1]).toHaveClass('trazos-stepper-current');
    expect(items[1]).toHaveAttribute('aria-current', 'step');
    expect(items[2]).not.toHaveAttribute('aria-current');
    expect(items[0]).toHaveTextContent('Borrador');
  });

  it('shows only the actions allowed from the current state', () => {
    const actions: WorkflowAction[] = [
      { label: 'Aprobar', target: 'aprobado', allowedFrom: ['calculado'] },
      { label: 'Pagar', target: 'pagado', allowedFrom: ['aprobado'] },
    ];

    render(<WorkflowStatus states={states} current="calculado" actions={actions} />);

    const buttons = screen.getAllByRole('button');
    expect(buttons).toHaveLength(1);
    expect(buttons[0]).toHaveTextContent('Aprobar');
  });

  it('shows an action without allowedFrom in every state', () => {
    render(<WorkflowStatus states={states} current="borrador" actions={[{ label: 'Calcular', target: 'calculado' }]} />);

    expect(screen.getAllByRole('button')).toHaveLength(1);
  });

  it('calls the action with its target', async () => {
    const user = userEvent.setup();
    const onAction = vi.fn();

    render(
      <WorkflowStatus
        states={states}
        current="calculado"
        actions={[{ label: 'Aprobar', target: 'aprobado' }]}
        onAction={onAction}
      />,
    );

    await user.click(screen.getByRole('button', { name: 'Aprobar' }));

    expect(onAction).toHaveBeenCalledTimes(1);
    expect(onAction.mock.calls[0]?.[0]).toMatchObject({ label: 'Aprobar', target: 'aprobado' });
  });

  it('runs the callback of the action itself', async () => {
    const user = userEvent.setup();
    const onAction = vi.fn();

    render(
      <WorkflowStatus
        states={states}
        current="calculado"
        actions={[{ label: 'Aprobar', target: 'aprobado', onAction: onAction }]}
      />,
    );

    await user.click(screen.getByRole('button', { name: 'Aprobar' }));

    expect(onAction).toHaveBeenCalledTimes(1);
  });

  it('draws a dangerous action in the danger style', () => {
    render(<WorkflowStatus states={states} current="calculado" actions={[{ label: 'Rechazar', target: 'borrador', danger: true }]} />);

    expect(screen.getByRole('button', { name: 'Rechazar' })).toHaveClass('trazos-btn-wine');
  });

  it('shows a disabled action but does not run it', async () => {
    const user = userEvent.setup();
    const onAction = vi.fn();

    render(
      <WorkflowStatus
        states={states}
        current="calculado"
        actions={[{ label: 'Aprobar', target: 'aprobado', disabled: true }]}
        onAction={onAction}
      />,
    );

    const button = screen.getByRole('button', { name: 'Aprobar' });
    expect(button).toBeDisabled();

    await user.click(button);

    expect(onAction).not.toHaveBeenCalled();
  });

  it('has no actions and shows the note at a terminal state', () => {
    render(
      <WorkflowStatus
        states={states}
        current="pagado"
        actions={[{ label: 'Aprobar', target: 'aprobado', allowedFrom: ['calculado'] }]}
        completedText="La nómina quedó pagada."
      />,
    );

    expect(screen.queryAllByRole('button')).toHaveLength(0);
    expect(screen.getByText('La nómina quedó pagada.')).toHaveClass('trazos-workflow-note');
  });

  it('has no accessibility violations', async () => {
    const { container } = render(
      <WorkflowStatus
        states={states}
        current="calculado"
        label="Nómina"
        actions={[{ label: 'Aprobar', target: 'aprobado' }]}
      />,
    );

    await expectNoA11yViolations(container);
  });
});
