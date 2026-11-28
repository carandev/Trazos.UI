import { useState } from 'react';
import { ContextSwitcher, type ContextSwitcherItem } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  const [company, setCompany] = useState<string | null>(null);

  const companies: ContextSwitcherItem[] = [
    { id: 'acme', label: 'Acme S.A.S.', description: '900.123.456-7' },
    { id: 'globex', label: 'Globex Ltda.', description: '900.987.654-3' },
    { id: 'initech', label: 'Initech', description: '901.555.111-2' },
  ];

  // With a storageKey the choice is kept in the session storage: it comes back after
  // a reload of the page and disappears when the tab is closed.
  return (
    <div className="docs-stack">
      <ContextSwitcher
        items={companies}
        storageKey="trazos-docs-context"
        value={company}
        onChange={setCompany}
      />
      <p className="docs-demo-output">
        {t('Company:', 'Empresa:')} <strong>{company ?? t('none', 'ninguna')}</strong>
      </p>
    </div>
  );
}
