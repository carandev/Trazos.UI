import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { TrazosLocalizationProvider, localizationEn, localizationEs } from '../../localization';
import { AppShell } from '../AppShell';
import { UserMenu, UserMenuItem } from './index';
import { expectNoA11yViolations } from '../../../test/a11y';

describe('UserMenu', () => {
  it('shows the user name, computed initials, and default localized aria-label', () => {
    render(<UserMenu name="Ana Gómez" email="ana@acme.co" />);

    const trigger = screen.getByRole('button', { name: 'User menu' });
    expect(trigger).toHaveAttribute('aria-haspopup', 'menu');
    expect(trigger).toHaveAttribute('aria-expanded', 'false');
    expect(trigger).toHaveTextContent('AG');
    expect(trigger).toHaveTextContent('Ana Gómez');
  });

  it('falls back to email when name is omitted', () => {
    render(<UserMenu email="ana@acme.co" />);

    const trigger = screen.getByRole('button', { name: 'User menu' });
    expect(trigger).toHaveTextContent('A');
    expect(trigger).toHaveTextContent('ana@acme.co');
  });

  it('shows an avatar image instead of initials when avatarUrl is provided', () => {
    const { container } = render(<UserMenu name="Ana Gómez" avatarUrl="https://example.com/ana.png" />);

    const img = container.querySelector('img.trazos-user-menu-avatar');
    expect(img).toHaveAttribute('src', 'https://example.com/ana.png');
    expect(container.querySelector('.trazos-user-menu-initials')).not.toBeInTheDocument();
  });

  it('uses localized aria-label for English and Spanish presets', () => {
    const { rerender } = render(
      <TrazosLocalizationProvider localization={localizationEn}>
        <UserMenu name="Ana Gómez" />
      </TrazosLocalizationProvider>,
    );
    expect(screen.getByRole('button', { name: 'User menu' })).toBeInTheDocument();

    rerender(
      <TrazosLocalizationProvider localization={localizationEs}>
        <UserMenu name="Ana Gómez" />
      </TrazosLocalizationProvider>,
    );
    expect(screen.getByRole('button', { name: 'Menú de usuario' })).toBeInTheDocument();
  });

  it('renders child menu items with danger style and runs callbacks', async () => {
    const onSignOut = vi.fn();
    render(
      <UserMenu name="Ana Gómez">
        <UserMenuItem href="/account/password">Cambiar contraseña</UserMenuItem>
        <UserMenuItem isSeparator />
        <UserMenuItem danger onSelect={onSignOut}>
          Cerrar sesión
        </UserMenuItem>
      </UserMenu>,
    );

    await userEvent.click(screen.getByRole('button', { name: 'User menu' }));

    const menu = screen.getByRole('menu');
    const menuItems = within(menu).getAllByRole('menuitem');
    expect(menuItems).toHaveLength(2);
    expect(menuItems[0]).toHaveTextContent('Cambiar contraseña');
    expect(menuItems[0]).toHaveAttribute('href', '/account/password');
    expect(within(menu).getByRole('separator')).toBeInTheDocument();
    expect(menuItems[1]).toHaveTextContent('Cerrar sesión');
    expect(menuItems[1]).toHaveClass('trazos-menu-item-danger');

    const dangerItem = menuItems[1];
    if (!dangerItem) throw new Error('Expected danger menu item');
    await userEvent.click(dangerItem);
    expect(onSignOut).toHaveBeenCalledTimes(1);
    expect(screen.queryByRole('menu')).not.toBeInTheDocument();
  });

  it('gives distinct ids to topbar and drawer instances inside AppShell', () => {
    const { container } = render(
      <AppShell
        userMenu={
          <UserMenu name="Ana Gómez">
            <UserMenuItem danger>Sign out</UserMenuItem>
          </UserMenu>
        }
      >
        <p>Page</p>
      </AppShell>,
    );

    const triggers = container.querySelectorAll('button.trazos-menu-trigger');
    expect(triggers).toHaveLength(2);
    const first = triggers[0];
    const second = triggers[1];
    if (!first || !second) throw new Error('Expected two triggers');
    expect(first.id).toBeTruthy();
    expect(second.id).toBeTruthy();
    expect(first.id).not.toBe(second.id);
    expect(first.getAttribute('aria-controls')).not.toBe(second.getAttribute('aria-controls'));
  });

  it('has no accessibility violations', async () => {
    const { container } = render(
      <UserMenu name="Ana Gómez">
        <UserMenuItem href="/account">Profile</UserMenuItem>
        <UserMenuItem danger>Sign out</UserMenuItem>
      </UserMenu>,
    );

    await userEvent.click(screen.getByRole('button', { name: 'User menu' }));
    await expectNoA11yViolations(container);
  });
});
