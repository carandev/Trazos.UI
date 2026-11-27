import { useState } from 'react';
import { DropdownMenu, type DropdownMenuItem } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  const [chosen, setChosen] = useState<string | null>(null);

  const items: DropdownMenuItem[] = [
    { id: 'view', text: t('View detail', 'Ver detalle') },
    { id: 'duplicate', text: t('Duplicate', 'Duplicar') },
    { id: 'sep', text: '', isSeparator: true },
    { id: 'delete', text: t('Delete', 'Eliminar'), danger: true },
    { id: 'renew', text: t('Renew', 'Renovar'), disabled: true },
  ];

  return (
    <div className="docs-stack">
      <DropdownMenu
        text={t('Actions', 'Acciones')}
        items={items}
        onSelect={(item) => setChosen(item.text)}
      />
      <p className="docs-demo-output">
        {t('Chosen:', 'Elegido:')} <strong>{chosen ?? t('none', 'ninguno')}</strong>
      </p>
    </div>
  );
}
