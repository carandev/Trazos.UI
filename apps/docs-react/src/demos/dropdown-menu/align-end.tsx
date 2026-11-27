import { DropdownMenu, type DropdownMenuItem } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  const items: DropdownMenuItem[] = [
    { id: 'view', text: t('View detail', 'Ver detalle') },
    { id: 'duplicate', text: t('Duplicate', 'Duplicar') },
    { id: 'delete', text: t('Delete', 'Eliminar'), danger: true },
  ];

  // "end" opens the menu toward the left, so a menu at the end of a row does not
  // leave the table.
  return <DropdownMenu text={t('Actions', 'Acciones')} items={items} align="end" />;
}
