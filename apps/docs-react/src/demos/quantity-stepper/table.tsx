import { useState } from 'react';
import { QuantityStepper } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  const [espresso, setEspresso] = useState(2);

  return (
    <div className="docs-stack">
      <div className="docs-row" style={{ alignItems: 'center', justifyContent: 'space-between', maxWidth: '24rem' }}>
        <span>{t('House espresso', 'Espresso de la casa')}</span>
        <QuantityStepper
          aria-label={t('House espresso quantity', 'Cantidad de espresso de la casa')}
          min={0}
          max={8}
          value={espresso}
          onValueChange={setEspresso}
        />
      </div>
      <p className="docs-demo-output">
        {t('Selected:', 'Seleccionado:')} <strong>{espresso}</strong>
      </p>
    </div>
  );
}
