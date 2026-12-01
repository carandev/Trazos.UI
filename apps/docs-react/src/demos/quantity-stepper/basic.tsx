import { useState } from 'react';
import { QuantityStepper } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  const [units, setUnits] = useState(1);
  const [packs, setPacks] = useState(2);

  return (
    <div className="docs-stack">
      <div className="docs-grid-2">
        <QuantityStepper label={t('Units', 'Unidades')} min={0} max={10} value={units} onValueChange={setUnits} />
        <QuantityStepper
          label={t('Pack of 2', 'Paquete de 2')}
          min={0}
          max={12}
          step={2}
          helperText={t('Steps by 2, up to 12.', 'Avanza de 2 en 2, hasta 12.')}
          value={packs}
          onValueChange={setPacks}
        />
      </div>
      <p className="docs-demo-output">
        {t('Values:', 'Valores:')} <strong>{units}</strong> · <strong>{packs}</strong>
      </p>
    </div>
  );
}
