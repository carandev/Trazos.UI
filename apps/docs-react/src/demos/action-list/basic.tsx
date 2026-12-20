import { useState } from 'react';
import { ActionList, ActionListItem, Badge } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  const [selected, setSelected] = useState<string | null>(null);

  return (
    <div className="docs-stack">
      <ActionList>
        {['Ana María Restrepo', 'Julián Ospina'].map((name) => (
          <ActionListItem
            key={name}
            onClick={() => setSelected(name)}
            selected={selected === name}
            trailing={<Badge variant="success">{t('Active', 'Activo')}</Badge>}
          >
            <strong>{name}</strong>
          </ActionListItem>
        ))}
        <ActionListItem href="components/data-table">{t('See everyone in a table', 'Ver a todos en una tabla')}</ActionListItem>
      </ActionList>
      <p className="docs-demo-output">
        {t('Selected:', 'Seleccionado:')} <strong>{selected ?? '—'}</strong>
      </p>
    </div>
  );
}
