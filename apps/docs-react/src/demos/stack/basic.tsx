import { Alert, Button, Stack } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  return (
    <div className="docs-stack">
      <Stack>
        <Alert tone="info">{t('The contract ends this month.', 'El contrato termina este mes.')}</Alert>
        <Stack direction="horizontal" gap="sm" justify="end" stackOnMobile>
          <Button variant="outline">{t('Cancel', 'Cancelar')}</Button>
          <Button>{t('Renew', 'Renovar')}</Button>
        </Stack>
      </Stack>
    </div>
  );
}
