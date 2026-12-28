import { Timeline, TimelineItem } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  // Fictitious data, written in any order: the timeline sorts it, newest first.
  return (
    <Timeline label={t('Work history', 'Historia laboral')} locale="es-CO">
      <TimelineItem start="2019-03-01" end="2021-12-31" title={t('Fixed-term contract', 'Contrato a término fijo')} tone="gold">
        {t('Payroll assistant', 'Auxiliar de nómina')}
      </TimelineItem>
      <TimelineItem start="2022-02-09" ongoing title={t('Permanent contract', 'Contrato a término indefinido')} tone="olive">
        {t('Payroll analyst', 'Analista de nómina')}
      </TimelineItem>
      <TimelineItem start="2024-07-01" title={t('Salary change', 'Cambio de salario')} tone="sky">
        $ 4.200.000 → $ 4.650.000
      </TimelineItem>
    </Timeline>
  );
}
