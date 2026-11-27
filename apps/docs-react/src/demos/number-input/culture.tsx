import { useState } from 'react';
import { NumberInput } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  // With a locale the field reads and writes the number the way the culture does: 7,5.
  const [amount, setAmount] = useState<number | null>(7.5);

  return (
    <div className="docs-stack">
      <NumberInput label={t('Amount', 'Monto')} locale="es-CO" value={amount} onValueChange={setAmount} />
      <p className="docs-demo-output">
        {t('Value:', 'Valor:')} <strong>{JSON.stringify(amount)}</strong>
      </p>
    </div>
  );
}
