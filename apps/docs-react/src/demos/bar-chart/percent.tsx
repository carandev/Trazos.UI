import { BarChart } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  return (
    <BarChart
      title={t('Share of non-salary payments', 'Peso de los pagos no salariales')}
      mode="stackedPercent"
      categories={['2022', '2023', '2024', '2025']}
      // Fictitious data. The non-salary payments go first, so they sit under the 40 % line.
      series={[
        { key: 'other', name: t('Non-salary', 'No salariales'), points: [31, 34, 38, 43] },
        { key: 'salary', name: t('Salary', 'Salario'), points: [69, 66, 62, 57] },
      ]}
      referenceValue={40}
      referenceLabel={t('40 % cap', 'Tope del 40 %')}
    />
  );
}
