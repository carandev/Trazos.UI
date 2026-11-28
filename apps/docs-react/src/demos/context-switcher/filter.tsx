import { useState } from 'react';
import { ContextSwitcher, type ContextSwitcherItem } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  const [company, setCompany] = useState<string | null>(null);

  // With more than eight contexts a filter box appears above the list.
  const companies: ContextSwitcherItem[] = Array.from({ length: 12 }, (_, index) => ({
    id: `c${index}`,
    label: `${t('Company', 'Empresa')} ${index + 1}`,
    description: `900.${String(index + 1).padStart(3, '0')}.000-0`,
  }));

  return <ContextSwitcher items={companies} value={company} onChange={setCompany} />;
}
