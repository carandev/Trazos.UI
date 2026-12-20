import { useState } from 'react';
import { DateRangeInput, dateRangePresets, type DateRangePreset } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  // With a locale one calendar picks both dates: the first click is the start, the second the end.
  // Built on render, so the labels follow the language of the page.
  const presets: DateRangePreset[] = [
    dateRangePresets.lastDays(t('Last 7 days', 'Últimos 7 días'), 7),
    dateRangePresets.lastDays(t('Last 30 days', 'Últimos 30 días'), 30),
    dateRangePresets.thisMonth(t('This month', 'Este mes')),
    dateRangePresets.previousMonth(t('Last month', 'Mes pasado')),
    // Your own: a function of today's date, 'yyyy-MM-dd'.
    { label: t('Year to date', 'En lo que va del año'), range: (today) => ({ start: `${today.slice(0, 4)}-01-01`, end: today }) },
  ];
  const [range, setRange] = useState<{ start: string | null; end: string | null }>({ start: null, end: null });

  return (
    <div className="docs-stack">
      <DateRangeInput
        label={t('Report', 'Informe')}
        locale="es-CO"
        presets={presets}
        start={range.start}
        end={range.end}
        onChange={setRange}
      />
      <p className="docs-demo-output">
        {t('Values:', 'Valores:')} <strong>{JSON.stringify(range.start)}</strong> · <strong>{JSON.stringify(range.end)}</strong>
      </p>
    </div>
  );
}
