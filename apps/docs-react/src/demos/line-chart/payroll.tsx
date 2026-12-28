import { LineChart, formatMoney, type ChartSeries } from '@carandev/trazos-ui';
import { t } from '../../i18n';

const million = 1_000_000;
const values = (list: (number | null)[]) => list.map((value) => (value === null ? null : value * million));

export default function Demo() {
  const months = t(
    'Jan,Feb,Mar,Apr,May,Jun,Jul,Aug,Sep,Oct,Nov,Dec',
    'ene,feb,mar,abr,may,jun,jul,ago,sep,oct,nov,dic',
  ).split(',');
  // Fictitious data. The month in progress is partial; the months to come are null, so the line stops.
  const series: ChartSeries[] = [
    { key: '2023', name: '2023', points: values([182, 184, 183, 186, 188, 190, 189, 191, 192, 194, 196, 231]) },
    { key: '2024', name: '2024', points: values([195, 197, 196, 199, 201, 203, 204, 205, 207, 209, 211, 248]) },
    { key: '2025', name: '2025', points: values([210, 212, 214, 215, 218, 220, 219, 222, 224, 226, 229, 268]) },
    {
      key: '2026',
      name: '2026',
      points: [
        ...values([226, 229, 231, 233]),
        { value: 140 * million, partial: true, note: t('Month in progress', 'Mes en curso') },
      ],
    },
  ];

  return (
    <LineChart
      title={t('Payroll cost per month', 'Costo de nómina por mes')}
      description={t('One line per year, in Colombian pesos', 'Una línea por año, en pesos colombianos')}
      categories={months}
      series={series}
      emphasizedKeys={['2026']}
      locale="es-CO"
      axisPrefix="$ "
      valueFormat={(value) => formatMoney(value, { currency: 'COP', locale: 'es-CO' })}
    />
  );
}
