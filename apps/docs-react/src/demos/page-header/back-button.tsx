import { useState } from 'react';
import { PageHeader } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  const [wentBack, setWentBack] = useState(false);

  return (
    <>
      <PageHeader title={t('Payroll run', 'Nómina')} level={2} onBack={() => setWentBack(true)} />
      {wentBack && <p className="docs-demo-output">{t('The app would go back here.', 'La app volvería aquí.')}</p>}
    </>
  );
}
