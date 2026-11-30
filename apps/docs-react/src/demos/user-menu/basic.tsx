import { useState } from 'react';
import { UserMenu, UserMenuItem } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  const [chosen, setChosen] = useState<string | null>(null);

  return (
    <div className="docs-stack">
      <UserMenu name="Ana Gómez" email="ana@acme.co">
        <UserMenuItem onSelect={() => setChosen(t('Change password', 'Cambiar contraseña'))}>
          {t('Change password', 'Cambiar contraseña')}
        </UserMenuItem>
        <UserMenuItem isSeparator />
        <UserMenuItem danger onSelect={() => setChosen(t('Sign out', 'Cerrar sesión'))}>
          {t('Sign out', 'Cerrar sesión')}
        </UserMenuItem>
      </UserMenu>
      <p className="docs-demo-output">
        {t('Chosen:', 'Elegido:')} <strong>{chosen ?? t('none', 'ninguno')}</strong>
      </p>
    </div>
  );
}
