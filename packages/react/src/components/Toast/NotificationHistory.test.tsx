import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { NotificationHistory, ToastProvider, useToast } from './index';
import { expectNoA11yViolations } from '../../../test/a11y';

function Demo() {
  const { showSuccess, showError } = useToast();
  return (
    <>
      <button type="button" onClick={() => { showSuccess('Saved', 'Done'); }}>ok</button>
      <button type="button" onClick={() => { showError('No connection'); }}>fail</button>
      <NotificationHistory />
    </>
  );
}

describe('NotificationHistory', () => {
  it('lists the notifications newest first, within the limit, and clears them', async () => {
    const { container } = render(<ToastProvider historyLimit={2}><Demo /></ToastProvider>);
    expect(screen.getByText('No notifications yet.')).toBeInTheDocument();
    await userEvent.click(screen.getByText('ok'));
    await userEvent.click(screen.getByText('ok'));
    await userEvent.click(screen.getByText('fail'));
    const messages = () => Array.from(container.querySelectorAll('.trazos-notifications-message'), (m) => m.textContent);
    expect(messages()).toEqual(['No connection', 'Saved']);
    await expectNoA11yViolations(container);
    await userEvent.click(screen.getByRole('button', { name: 'Clear all' }));
    expect(messages()).toEqual([]);
  });

  it('is empty outside a provider', () => {
    render(<NotificationHistory title="Recent" emptyText="Nothing" />);
    expect(screen.getByRole('region', { name: 'Recent' })).toHaveTextContent('Nothing');
  });
});
