import { useState } from 'react';
import { DateInput } from '@carandev/trazos-ui';
import { t } from '../../i18n';

// 'yyyy-MM-dd' is read in UTC, so the day of the week never shifts.
const isWeekend = (date: string) => [0, 6].includes(new Date(`${date}T00:00:00Z`).getUTCDay());

export default function Demo() {
  // The title of the calendar opens the months and the years; a typed date out of range shows an error.
  const [birthDate, setBirthDate] = useState<string | null>(null);
  const [delivery, setDelivery] = useState<string | null>(null);

  return (
    <div className="docs-stack">
      <div className="docs-grid-2">
        <DateInput
          label={t('Birth date', 'Fecha de nacimiento')}
          locale="es-CO"
          min="1920-01-01"
          max="2008-12-31"
          value={birthDate}
          onValueChange={setBirthDate}
        />
        <DateInput
          label={t('Delivery day', 'Día de entrega')}
          locale="es-CO"
          min="2026-11-02"
          isDateDisabled={isWeekend}
          value={delivery}
          onValueChange={setDelivery}
        />
      </div>
      <p className="docs-demo-output">
        {t('Values:', 'Valores:')} <strong>{JSON.stringify(birthDate)}</strong> · <strong>{JSON.stringify(delivery)}</strong>
      </p>
    </div>
  );
}
