import { useState } from 'react';
import { Button, ConfirmDialogProvider, useConfirmDelete } from '@carandev/trazos-ui';
import { t } from '../../i18n';
import { TrashIcon } from '../../icons';

function DeleteContract() {
  const confirmDelete = useConfirmDelete();
  const [answer, setAnswer] = useState<'none' | 'confirmed' | 'cancelled'>('none');

  const remove = async () => {
    const confirmed = await confirmDelete('Contrato-001', {
      title: t('Delete contract?', '¿Eliminar contrato?'),
      message: t(
        'This permanently removes the contract and its attachments. This action cannot be undone.',
        'Esto elimina permanentemente el contrato y sus adjuntos. Esta acción no se puede deshacer.',
      ),
      confirmText: t('Delete', 'Eliminar'),
      cancelText: t('Cancel', 'Cancelar'),
      inputLabel: t('Type Contrato-001 to confirm', 'Escribe Contrato-001 para confirmar'),
    });
    setAnswer(confirmed ? 'confirmed' : 'cancelled');
  };

  const labels = {
    none: t('none', 'ninguna'),
    confirmed: t('confirmed', 'confirmado'),
    cancelled: t('cancelled', 'cancelado'),
  };

  return (
    <div className="docs-stack">
      <div className="docs-row">
        <Button variant="wine" leadingIcon={<TrashIcon />} onClick={() => void remove()}>
          {t('Delete contract', 'Eliminar contrato')}
        </Button>
      </div>
      <p className="docs-demo-output">
        {t('Last answer:', 'Última respuesta:')} <strong>{labels[answer]}</strong>
      </p>
    </div>
  );
}

export default function Demo() {
  return (
    <ConfirmDialogProvider>
      <DeleteContract />
    </ConfirmDialogProvider>
  );
}
