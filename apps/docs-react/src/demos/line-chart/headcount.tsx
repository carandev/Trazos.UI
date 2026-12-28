import { useState } from 'react';
import { LineChart, type ChartPointClick } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  const [clicked, setClicked] = useState<ChartPointClick | null>(null);
  const months = t(
    'Jan,Feb,Mar,Apr,May,Jun,Jul,Aug,Sep,Oct,Nov,Dec',
    'ene,feb,mar,abr,may,jun,jul,ago,sep,oct,nov,dic',
  ).split(',');

  return (
    <div className="docs-stack">
      <LineChart
        title={t('Active employees', 'Empleados activos')}
        categories={months}
        // Fictitious data. April has no closing yet: null leaves a gap instead of a drop to zero.
        series={[
          { key: 'active', name: t('Active', 'Activos'), points: [412, 415, 418, null, 421, 425, 430, 428, 433, 436, 440, 444] },
        ]}
        includeZero={false}
        height={220}
        onPointClick={setClicked}
      />
      <p className="docs-demo-output">
        {t('Chosen:', 'Elegido:')}{' '}
        <strong>{clicked ? `${clicked.category} · ${String(clicked.point.value)}` : t('none', 'ninguno')}</strong>
      </p>
    </div>
  );
}
