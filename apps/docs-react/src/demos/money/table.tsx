import { DataTable, Money, SortHeader, TableCell } from '@carandev/trazos-ui';
import { t } from '../../i18n';

interface Payslip {
  name: string;
  net: number;
}

const payslips: Payslip[] = [
  { name: 'Ana María Restrepo', net: 3_210_000 },
  { name: 'Julián Ospina', net: 4_580_000 },
  { name: 'Luisa Fernanda Gil', net: 2_890_000 },
];

export default function Demo() {
  return (
    <DataTable
      items={payslips}
      getRowKey={(slip) => slip.name}
      ariaLabel={t('Payslips', 'Desprendibles')}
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
          <TableCell numeric>
            <Money value={slip.net} currency="COP" locale="es-CO" />
          </TableCell>
        </>
      )}
    />
  );
}
