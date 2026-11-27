import { WorkflowStatus } from '@carandev/trazos-ui';
import type { WorkflowState } from '@carandev/trazos-ui';
import { t } from '../../i18n';

const states: WorkflowState[] = [
  { key: 'borrador', label: t('Draft', 'Borrador') },
  { key: 'calculado', label: t('Calculated', 'Calculado') },
  { key: 'aprobado', label: t('Approved', 'Aprobado') },
  { key: 'pagado', label: t('Paid', 'Pagado') },
];

export default function Demo() {
  return (
    <WorkflowStatus
      states={states}
      current="pagado"
      label={t('Payroll', 'Nómina')}
      completedText={t('The payroll was paid.', 'La nómina quedó pagada.')}
    />
  );
}
