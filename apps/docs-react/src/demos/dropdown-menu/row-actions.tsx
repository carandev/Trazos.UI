import { useState } from 'react';
import { RowActions, type DropdownMenuItem } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  const [chosen, setChosen] = useState<string | null>(null);

  // RowActions is a DropdownMenu with a ⋯ trigger, so a row shows one button
  // instead of three to six of them.
  const items: DropdownMenuItem[] = [
    { id: 'view', text: t('View detail', 'Ver detalle') },
    { id: 'duplicate', text: t('Duplicate', 'Duplicar') },
    { id: 'sep', text: '', isSeparator: true },
    { id: 'delete', text: t('Delete', 'Eliminar'), danger: true },
  ];

  return (
    <div className="docs-stack">
      <RowActions items={items} onSelect={(item) => setChosen(item.text)} />
      <p className="docs-demo-output">
        {t('Chosen:', 'Elegido:')} <strong>{chosen ?? t('none', 'ninguno')}</strong>
      </p>
    </div>
  );
}
