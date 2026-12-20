import { DataTable } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  // Already sorted by team: the table does not move the rows.
  const people = [
    { name: 'Ana María Restrepo', team: t('Design', 'Diseño'), active: true },
    { name: 'Tomás Arango', team: t('Design', 'Diseño'), active: true },
    { name: 'Julián Ospina', team: t('Engineering', 'Ingeniería'), active: false },
  ];

  return (
    <DataTable
      items={people}
      getRowKey={(person) => person.name}
      groupBy={(person) => person.team}
      groupHeaderTemplate={(group) => `${String(group.key)} (${group.items.length})`}
      ariaLabel={t('People by team', 'Personas por equipo')}
      tableHeader={
        <>
          <th>{t('Name', 'Nombre')}</th>
          <th>{t('Status', 'Estado')}</th>
        </>
      }
      rowTemplate={(person) => (
        <>
          <td>{person.name}</td>
          <td>{person.active ? t('Active', 'Activo') : t('Inactive', 'Inactivo')}</td>
        </>
      )}
    />
  );
}
