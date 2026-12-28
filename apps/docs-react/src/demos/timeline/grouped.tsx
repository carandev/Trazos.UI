import { Timeline, TimelineItem } from '@carandev/trazos-ui';
import { t } from '../../i18n';
import { CalendarIcon, UserIcon } from '../../icons';

export default function Demo() {
  return (
    <Timeline label={t('Work history', 'Historia laboral')} groupByYear order="oldestFirst" locale="es-CO">
      <TimelineItem start="2022-02-09" title={t('Hired', 'Ingreso')} tone="olive" icon={<UserIcon />} />
      <TimelineItem start="2022-08-16" end="2022-08-30" title={t('Vacation', 'Vacaciones')} tone="lavender" icon={<CalendarIcon />} />
      <TimelineItem start="2023-05-02" title={t('Position change', 'Cambio de cargo')} tone="sky">
        {t('From assistant to analyst', 'De auxiliar a analista')}
      </TimelineItem>
      <TimelineItem start="2023-11-20" title={t('Leave', 'Licencia')} tone="wine">
        {t('Unpaid, 3 days', 'No remunerada, 3 días')}
      </TimelineItem>
      <TimelineItem start="2024-07-01" title={t('Salary change', 'Cambio de salario')} />
    </Timeline>
  );
}
