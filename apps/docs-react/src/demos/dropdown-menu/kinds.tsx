import { useState } from 'react';
import { DropdownMenu, type DropdownMenuItem } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  const [chosen, setChosen] = useState<string | null>(null);

  // An entry with an href is a link, danger draws the entry in red and a disabled
  // entry is shown but cannot be chosen.
  const items: DropdownMenuItem[] = [
    { id: 'open', text: t('Open in the browser', 'Abrir en el navegador'), href: 'components/dropdown-menu' },
    { id: 'duplicate', text: t('Duplicate', 'Duplicar') },
    { id: 'sync', text: t('Sync', 'Sincronizar'), loading: true },
    { id: 'sep', text: '', isSeparator: true },
    { id: 'delete', text: t('Delete', 'Eliminar'), danger: true },
    {
      id: 'renew',
      text: t('Renew', 'Renovar'),
      disabled: true,
      disabledReason: t('Already renewed for this period', 'Ya renovado para este periodo'),
    },
  ];

  return (
    <div className="docs-stack">
      <DropdownMenu
        text={t('Payslip', 'Desprendible')}
        items={items}
        onSelect={(item) => setChosen(item.text)}
      />
      <p className="docs-demo-output">
        {t('Chosen:', 'Elegido:')} <strong>{chosen ?? t('none', 'ninguno')}</strong>
      </p>
    </div>
  );
}
