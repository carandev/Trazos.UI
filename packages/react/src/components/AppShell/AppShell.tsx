import { useState } from 'react';
import type { ComponentPropsWithRef, MouseEvent, ReactNode } from 'react';
import { cx } from '../../internal/cx';
import { useTrazosLocalization } from '../../localization';
import { ConfirmDialogProvider } from '../ConfirmDialog';
import { Drawer } from '../Drawer';
import { ToastProvider } from '../Toast';
import './AppShell.css';

/**
 * Layout shell (Razor `Trazos.UI.Layout.AppShell`). The Razor `TrazosUIOptions`
 * injected through DI are plain props here (`isDevelopment`,
 * `environmentName`, `showEnvironmentBadge`) with the same defaults.
 */
export interface AppShellProps extends ComponentPropsWithRef<'div'> {
  brand?: ReactNode;
  sidebar?: ReactNode;
  topBar?: ReactNode;
  /** Content of the context slot of the top bar, such as the active company switcher. */
  context?: ReactNode;
  /** Content of the user menu, at the right end of the top bar and at the end of the mobile drawer. */
  userMenu?: ReactNode;
  /** Repeats the brand at the top of the desktop sidebar. Off by default, so existing layouts do not change. */
  showBrandInSidebar?: boolean;
  /** Mobile drawer header; defaults to `brand`. */
  drawerHeader?: ReactNode;
  /** Mobile drawer content; defaults to `sidebar`. */
  drawerContent?: ReactNode;
  /** Extra classes for the content container. */
  containerClass?: string;
  /** Razor `TrazosUIOptions.IsDevelopment`. Defaults to false. */
  isDevelopment?: boolean;
  /** Razor `TrazosUIOptions.EnvironmentName` (e.g. "DEV", "STAGING"). */
  environmentName?: string;
  /** Razor `TrazosUIOptions.ShowEnvironmentBadge`. Defaults to true. */
  showEnvironmentBadge?: boolean;
  sidebarAriaLabel?: string;
  hamburgerAriaLabel?: string;
  /** Closes the mobile drawer when a link inside it is clicked. Defaults to true. */
  closeDrawerOnNavigation?: boolean;
}

export function AppShell({
  brand,
  sidebar,
  topBar,
  context,
  userMenu,
  showBrandInSidebar = false,
  drawerHeader,
  drawerContent,
  containerClass = '',
  isDevelopment = false,
  environmentName,
  showEnvironmentBadge = true,
  sidebarAriaLabel,
  hamburgerAriaLabel,
  closeDrawerOnNavigation = true,
  className,
  children,
  ...rest
}: AppShellProps) {
  const { localization } = useTrazosLocalization();
  const [drawerOpen, setDrawerOpen] = useState(false);

  const brandBlock = brand != null && <div className="trazos-shell-brand">{brand}</div>;

  const handleDrawerClick = (event: MouseEvent<HTMLDivElement>) => {
    if (closeDrawerOnNavigation && (event.target as HTMLElement).closest('a')) {
      setDrawerOpen(false);
    }
  };

  return (
    <div {...rest} className={cx('trazos-app-shell', className)}>
      {/* Global confirm dialog and toast slots render after the drawer, as in Razor. */}
      <ConfirmDialogProvider>
        <ToastProvider>
          <aside className="trazos-shell-sidebar" aria-label={sidebarAriaLabel ?? localization.shellNavigationLabel}>
            {showBrandInSidebar && brand != null && <div className="trazos-shell-sidebar-brand">{brand}</div>}
            {sidebar}
          </aside>

          <div className="trazos-shell-main-wrapper">
            <header className="trazos-shell-topbar">
              <div className="trazos-shell-topbar-left">
                <button
                  type="button"
                  className="trazos-hamburger-btn"
                  onClick={() => {
                    setDrawerOpen((value) => !value);
                  }}
                  aria-label={hamburgerAriaLabel ?? localization.shellOpenMenuLabel}
                >
                  <svg
                    xmlns="http://www.w3.org/2000/svg"
                    fill="none"
                    viewBox="0 0 24 24"
                    strokeWidth="2"
                    stroke="currentColor"
                    className="w-6 h-6"
                    aria-hidden="true"
                  >
                    <path
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      d="M3.75 6.75h16.5M3.75 12h16.5m-16.5 5.25h16.5"
                    />
                  </svg>
                </button>

                {brandBlock}

                {isDevelopment && showEnvironmentBadge && (
                  <span
                    className="trazos-env-badge"
                    title={localization.shellEnvironmentBadgeFormat.replace('{0}', environmentName ?? 'Development')}
                  >
                    {environmentName ?? 'DEV'}
                  </span>
                )}
              </div>

              {context != null && <div className="trazos-shell-topbar-context">{context}</div>}

              <div className="trazos-shell-topbar-right">
                {topBar}
                {userMenu != null && <div className="trazos-shell-topbar-user">{userMenu}</div>}
              </div>
            </header>

            <main className="trazos-shell-content">
              <div className={cx('trazos-shell-container', containerClass)}>{children}</div>
            </main>
          </div>

          <Drawer
            open={drawerOpen}
            onOpenChange={setDrawerOpen}
            header={drawerHeader ?? (brandBlock || undefined)}
            ariaLabel={localization.drawerNavigationLabel}
          >
            {/* Delegates clicks from the real links/buttons inside; it is not itself interactive. */}
            {/* eslint-disable-next-line jsx-a11y/click-events-have-key-events, jsx-a11y/no-static-element-interactions */}
            <div onClick={handleDrawerClick}>{drawerContent ?? sidebar}</div>
            {userMenu != null && <div className="trazos-shell-drawer-user">{userMenu}</div>}
          </Drawer>
        </ToastProvider>
      </ConfirmDialogProvider>
    </div>
  );
}
