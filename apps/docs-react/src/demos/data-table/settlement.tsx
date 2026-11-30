import { DataTable, TableCell } from '@carandev/trazos-ui';
import { t } from '../../i18n';

interface SettlementConcept {
  name: string;
  amount: number;
}

const concepts: SettlementConcept[] = [
  { name: t('Proportional salary', 'Salario proporcional'), amount: 2_500_000 },
  { name: t('Severance and interest', 'Cesantías e intereses'), amount: 2_000_000 },
  { name: t('Social security withholding', 'Retención seguridad social'), amount: -620_000 },
];

const money = (value: number) => value.toLocaleString();

export default function Demo() {
  return (
    <div className="docs-stack">
      <DataTable
        items={concepts}
        getRowKey={(item) => item.name}
        ariaLabel={t('Termination settlement', 'Liquidación de contrato')}
        tableHeader={
          <>
            <th>{t('Concept', 'Concepto')}</th>
            <th className="trazos-cell-numeric">{t('Amount', 'Valor')}</th>
          </>
        }
        rowTemplate={(item) => (
          <>
            <td>{item.name}</td>
            <TableCell numeric>{money(item.amount)}</TableCell>
          </>
        )}
        tableFooterRows={
          <>
            <tr>
              <td>{t('Total earnings', 'Total devengado')}</td>
              <TableCell numeric>{money(4_500_000)}</TableCell>
            </tr>
            <tr>
              <td>{t('Total deductions', 'Total deducciones')}</td>
              <TableCell numeric>{money(620_000)}</TableCell>
            </tr>
            <tr>
              <td>{t('Net pay', 'Neto a pagar')}</td>
              <TableCell numeric>{money(3_880_000)}</TableCell>
            </tr>
          </>
        }
      />
    </div>
  );
}
