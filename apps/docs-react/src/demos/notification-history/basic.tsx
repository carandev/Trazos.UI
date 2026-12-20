import { useState } from 'react';
import { Button, Drawer, NotificationHistory, ToastProvider, useToast } from '@carandev/trazos-ui';
import { t } from '../../i18n';

function Notifications() {
  const toast = useToast();
  const [open, setOpen] = useState(false);

  return (
    <>
      <Button onClick={() => toast.showSuccess(t('Your sign-up was saved.', 'Tu inscripción se guardó.'), t('Done', 'Listo'))}>
        {t('Notify', 'Notificar')}
      </Button>
      <Button variant="wine" onClick={() => toast.showError(t('We could not reach the server.', 'No pudimos conectar con el servidor.'))}>
        {t('Fail', 'Fallar')}
      </Button>
      <Button variant="outline" onClick={() => setOpen(true)}>
        {t('See notifications', 'Ver notificaciones')}
      </Button>
      <Drawer open={open} onOpenChange={setOpen} title={t('Recent', 'Recientes')}>
        <NotificationHistory
          title={t('Notifications', 'Notificaciones')}
          emptyText={t('No notifications yet.', 'Aún no hay notificaciones.')}
        />
      </Drawer>
    </>
  );
}

// The history lives in the ToastProvider (AppShell includes one).
export default function Demo() {
  return (
    <ToastProvider>
      <Notifications />
    </ToastProvider>
  );
}
