import { TabItem, Tabs } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  return (
    <div className="docs-stack">
      <Tabs bindToQuery queryParameter="tab">
        <TabItem tabKey="resultado" title={t('Result', 'Resultado')}>
          <p>{t('The URL keeps ?tab=resultado, so Back restores this tab.', 'La URL conserva ?tab=resultado, así que Atrás restaura esta pestaña.')}</p>
        </TabItem>
        <TabItem tabKey="pendiente" title={t('Pending', 'Pendiente')}>
          <p>{t('The pending tab lives in ?tab=pendiente.', 'La pestaña pendiente vive en ?tab=pendiente.')}</p>
        </TabItem>
      </Tabs>
    </div>
  );
}
