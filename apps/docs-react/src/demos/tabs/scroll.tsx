import { TabItem, Tabs } from '@carandev/trazos-ui';
import { t } from '../../i18n';

const tabs = [
  [t('Overview', 'Resumen'), t('General information about the event.', 'Información general del evento.')],
  [t('Attendees', 'Asistentes'), t('Twenty-four people signed up.', 'Se inscribieron veinticuatro personas.')],
  [t('Schedule', 'Horario'), t('Saturday from 9:00 to 13:00.', 'Sábado de 9:00 a 13:00.')],
  [t('Payments', 'Pagos'), t('Eighteen paid, six pending.', 'Dieciocho pagaron, seis pendientes.')],
  [t('Documents', 'Documentos'), t('Program and map of the venue.', 'Programa y mapa del lugar.')],
  [t('History', 'Historial'), t('Created on 2 March.', 'Creado el 2 de marzo.')],
] as const;

export default function Demo() {
  return (
    <div className="docs-stack" style={{ maxWidth: '22rem' }}>
      <Tabs overflow="scroll">
        {tabs.map(([title, text]) => (
          <TabItem key={title} title={title}>
            <p>{text}</p>
          </TabItem>
        ))}
      </Tabs>
    </div>
  );
}
