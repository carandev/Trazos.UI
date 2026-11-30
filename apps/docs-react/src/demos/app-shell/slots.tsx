import { AppShell, UserMenu, UserMenuItem } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  return (
    // Framed for the docs preview: in an app, AppShell is the root of the page.
    <div style={{ width: '100%', height: '24rem', overflow: 'auto', transform: 'translateZ(0)' }}>
      <AppShell
        brand={<strong>{t('My app', 'Mi app')}</strong>}
        context={<span>{t('Company: Acme', 'Empresa: Acme')}</span>}
        userMenu={
          <UserMenu name="Ana Gómez" email="ana@acme.co">
            <UserMenuItem href="#account">{t('Change password', 'Cambiar contraseña')}</UserMenuItem>
            <UserMenuItem isSeparator />
            <UserMenuItem danger>{t('Sign out', 'Cerrar sesión')}</UserMenuItem>
          </UserMenu>
        }
        sidebar={
          <nav aria-label={t('Main', 'Principal')} className="docs-stack" style={{ padding: '1rem' }}>
            <a href="#home">{t('Home', 'Inicio')}</a>
          </nav>
        }
      >
        <p>{t('Page content goes here.', 'Aquí va el contenido de la página.')}</p>
      </AppShell>
    </div>
  );
}
