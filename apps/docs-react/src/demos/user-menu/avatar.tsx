import { UserMenu, UserMenuItem } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  return (
    <div className="docs-row">
      <UserMenu email="ana@acme.co">
        <UserMenuItem danger>{t('Sign out', 'Cerrar sesión')}</UserMenuItem>
      </UserMenu>
      <UserMenu name="Ana Gómez" initials="">
        <UserMenuItem danger>{t('Sign out', 'Cerrar sesión')}</UserMenuItem>
      </UserMenu>
    </div>
  );
}
