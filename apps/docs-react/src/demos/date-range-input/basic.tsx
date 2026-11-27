import { useState } from 'react';
import { DateRangeInput } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  // The values are ISO date strings: 'yyyy-MM-dd'.
  const [range, setRange] = useState<{ start: string | null; end: string | null }>({
    start: '2026-11-27',
    end: '2026-12-01',
  });

  return (
    <div className="docs-stack">
      <DateRangeInput label={t('Vacations', 'Vacaciones')} start={range.start} end={range.end} onChange={setRange} />
      <p className="docs-demo-output">
        {t('Values:', 'Valores:')} <strong>{JSON.stringify(range.start)}</strong> · <strong>{JSON.stringify(range.end)}</strong>
      </p>
    </div>
  );
}
