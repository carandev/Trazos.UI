import { useState } from 'react';
import { DateInput } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  // With a locale the field reads and writes the date the way the culture does: 27/11/2026.
  const [start, setStart] = useState<string | null>('2026-11-27');
  const [period, setPeriod] = useState<string | null>('2026-11-01');

  return (
    <div className="docs-stack">
      <div className="docs-grid-2">
        <DateInput label={t('Start date', 'Fecha de ingreso')} locale="es-CO" value={start} onValueChange={setStart} />
        <DateInput label={t('Payroll period', 'Periodo de nómina')} locale="es-CO" monthOnly value={period} onValueChange={setPeriod} />
      </div>
      <p className="docs-demo-output">
        {t('Values:', 'Valores:')} <strong>{JSON.stringify(start)}</strong> · <strong>{JSON.stringify(period)}</strong>
      </p>
    </div>
  );
}
