import { BarChart } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  const note = t('Year in progress', 'Año en curso');
  return (
    <BarChart
      title={t('Contracts started and ended', 'Contratos iniciados y terminados')}
      categories={['2022', '2023', '2024', '2025', '2026']}
      // Fictitious data.
      series={[
        { key: 'started', name: t('Started', 'Iniciados'), points: [48, 61, 57, 70, { value: 32, partial: true, note }] },
        { key: 'ended', name: t('Ended', 'Terminados'), points: [39, 44, 52, 58, { value: 20, partial: true, note }] },
      ]}
    />
  );
}
