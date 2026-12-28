import { BarChart, formatMoney } from '@carandev/trazos-ui';
import { t } from '../../i18n';

const million = 1_000_000;

export default function Demo() {
  return (
    <BarChart
      title={t('What the payroll paid', 'Composición del pago')}
      description={t('Per year, in Colombian pesos', 'Por año, en pesos colombianos')}
      mode="stacked"
      categories={['2022', '2023', '2024', '2025']}
      // Fictitious data.
      series={[
        { key: 'salary', name: t('Salary', 'Salario'), points: [2100, 2280, 2460, 2650].map((v) => v * million) },
        { key: 'overtime', name: t('Overtime', 'Horas extra'), points: [180, 210, 195, 240].map((v) => v * million) },
        { key: 'bonuses', name: t('Bonuses', 'Bonificaciones'), points: [240, 260, 300, 320].map((v) => v * million) },
      ]}
      locale="es-CO"
      axisPrefix="$ "
      valueFormat={(value) => formatMoney(value, { currency: 'COP', locale: 'es-CO' })}
    />
  );
}
