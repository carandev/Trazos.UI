import { useState } from 'react';
import { WorkflowStatus } from '@carandev/trazos-ui';
import type { WorkflowAction, WorkflowState } from '@carandev/trazos-ui';
import { t } from '../../i18n';

const states: WorkflowState[] = [
  { key: 'borrador', label: t('Draft', 'Borrador') },
  { key: 'calculado', label: t('Calculated', 'Calculado') },
  { key: 'aprobado', label: t('Approved', 'Aprobado') },
  { key: 'pagado', label: t('Paid', 'Pagado') },
];

export default function Demo() {
  const [current, setCurrent] = useState('calculado');
  const [chosen, setChosen] = useState<string | null>(null);

  const actions: WorkflowAction[] = [
    { label: t('Approve', 'Aprobar'), target: 'aprobado', allowedFrom: ['calculado'] },
    { label: t('Pay', 'Pagar'), target: 'pagado', allowedFrom: ['aprobado'] },
    { label: t('Reject', 'Rechazar'), target: 'borrador', allowedFrom: ['calculado'], danger: true },
  ];

  return (
    <div className="docs-stack">
      <WorkflowStatus
        states={states}
        current={current}
        actions={actions}
        label={t('Payroll', 'Nómina')}
        completedText={t('The payroll was paid.', 'La nómina quedó pagada.')}
        onAction={(action) => {
          setChosen(action.label);
          setCurrent(action.target);
        }}
      />
      <p className="docs-demo-output">
        {t('Chosen:', 'Elegida:')} <strong>{chosen ?? t('none', 'ninguna')}</strong>
      </p>
    </div>
  );
}
