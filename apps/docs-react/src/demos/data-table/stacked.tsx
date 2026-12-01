import { useState } from 'react';
import { DataTable, RowActions, SortHeader, TableCell } from '@carandev/trazos-ui';
import type { DropdownMenuItem, TableSort } from '@carandev/trazos-ui';
import { t } from '../../i18n';

interface OrderLine {
  id: string;
  item: string;
  qty: number;
  total: number;
}

const initialLines: OrderLine[] = [
  { id: '1', item: t('Sourdough loaf', 'Pan masa madre'), qty: 2, total: 36_000 },
  { id: '2', item: t('Filter coffee', 'Café filtrado'), qty: 3, total: 27_000 },
  { id: '3', item: t('Almond croissant', 'Croissant de almendras'), qty: 1, total: 14_500 },
];

const actions: DropdownMenuItem[] = [
  { id: 'edit', text: t('Edit', 'Editar') },
  { id: 'remove', text: t('Remove', 'Quitar'), danger: true },
];

const money = (value: number) => value.toLocaleString();

export default function Demo() {
  const [sort, setSort] = useState<TableSort | null>(null);
  const [lastAction, setLastAction] = useState<string | null>(null);

  const lines = [...initialLines].sort((a, b) => {
    if (sort == null) return 0;
    const factor = sort.descending ? -1 : 1;
    if (sort.field === 'qty') return (a.qty - b.qty) * factor;
    if (sort.field === 'total') return (a.total - b.total) * factor;
    return a.item.localeCompare(b.item) * factor;
  });

  return (
    <div className="docs-stack">
      <div style={{ maxWidth: '360px', width: '100%' }}>
        <DataTable
          items={lines}
          stacked="auto"
          sort={sort}
          onSortChange={setSort}
          getRowKey={(line) => line.id}
          ariaLabel={t('Order detail', 'Detalle del pedido')}
          actionsLabel={t('Actions', 'Acciones')}
          tableHeader={
            <>
              <SortHeader field="item">{t('Item', 'Producto')}</SortHeader>
              <SortHeader field="qty" numeric>
                {t('Qty', 'Cant.')}
              </SortHeader>
              <SortHeader field="total" numeric>
                {t('Total', 'Total')}
              </SortHeader>
            </>
          }
          rowTemplate={(line) => (
            <>
              <td>{line.item}</td>
              <TableCell numeric>{line.qty}</TableCell>
              <TableCell numeric>{money(line.total)}</TableCell>
            </>
          )}
          rowActions={(line) => (
            <RowActions
              items={actions}
              label={`${t('Actions for', 'Acciones de')} ${line.item}`}
              onSelect={(item) => setLastAction(`${item.text}: ${line.item}`)}
            />
          )}
          tableFooter={
            <>
              <td>{t('Order total', 'Total pedido')}</td>
              <TableCell numeric>{money(77_500)}</TableCell>
            </>
          }
        />
      </div>
      <p className="docs-demo-output">
        {t('Last action:', 'Última acción:')} <strong>{lastAction ?? t('none', 'ninguna')}</strong>
      </p>
    </div>
  );
}
