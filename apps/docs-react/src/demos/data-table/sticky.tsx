import { useState } from 'react';
import { DataTable, RowActions, SortHeader, TableCell } from '@carandev/trazos-ui';
import type { DropdownMenuItem } from '@carandev/trazos-ui';
import { t } from '../../i18n';

interface Payslip {
  name: string;
  net: number;
}

const payslips: Payslip[] = [
  { name: 'Ana María Restrepo', net: 3_210_000 },
  { name: 'Julián Ospina', net: 4_580_000 },
  { name: 'Luisa Fernanda Gil', net: 2_890_000 },
  { name: 'Tomás Arango', net: 5_120_000 },
  { name: 'Valentina Ríos', net: 3_760_000 },
  { name: 'Mateo Cárdenas', net: 2_450_000 },
  { name: 'Sofía Londoño', net: 6_030_000 },
  { name: 'Samuel Duque', net: 3_340_000 },
];

const actions: DropdownMenuItem[] = [
  { id: 'view', text: t('View detail', 'Ver detalle') },
  { id: 'duplicate', text: t('Duplicate', 'Duplicar') },
  { id: 'delete', text: t('Delete', 'Eliminar'), danger: true },
];

const money = (value: number) => value.toLocaleString();

export default function Demo() {
  const [opened, setOpened] = useState<string | null>(null);

  return (
    <div className="docs-stack">
      <DataTable
        items={payslips}
        getRowKey={(slip) => slip.name}
        ariaLabel={t('Payslips', 'Desprendibles')}
        stickyLastColumn
        actionsLabel={t('Actions', 'Acciones')}
        tableHeader={
          <>
            <SortHeader field="name">{t('Employee', 'Empleado')}</SortHeader>
            <SortHeader field="net" numeric>
              {t('Net pay', 'Neto a pagar')}
            </SortHeader>
          </>
        }
        rowTemplate={(slip) => (
          <>
            <td>{slip.name}</td>
            <TableCell numeric>{money(slip.net)}</TableCell>
          </>
        )}
        rowActions={(slip) => (
          <RowActions
            items={actions}
            label={t('Actions of', 'Acciones de') + ' ' + slip.name}
            onSelect={(item) => setOpened(item.text)}
          />
        )}
      />
      <p className="docs-demo-output">
        {t('Opened:', 'Abierto:')} <strong>{opened ?? t('none', 'ninguno')}</strong>
      </p>
    </div>
  );
}
