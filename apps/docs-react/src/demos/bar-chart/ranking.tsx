import { BarChart } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  return (
    <BarChart
      title={t('Overtime hours by department', 'Horas extra por área')}
      orientation="horizontal"
      categories={[
        t('Plant operations and logistics', 'Operaciones de planta y logística'),
        t('Customer service', 'Atención al cliente'),
        t('Maintenance', 'Mantenimiento'),
        t('Administration and finance', 'Administración y finanzas'),
        t('Sales', 'Ventas'),
      ]}
      // Fictitious data, sorted from the most hours to the fewest.
      series={[{ key: 'hours', name: t('Hours', 'Horas'), points: [1240, 860, 640, 210, 180] }]}
      axisSuffix=" h"
    />
  );
}
