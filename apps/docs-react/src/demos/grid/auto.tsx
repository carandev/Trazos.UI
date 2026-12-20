import { Card, Grid } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  return (
    <div className="docs-stack">
      <Grid minItemWidth="12rem" gap="sm">
        <Card>{t('Design', 'Diseño')}</Card>
        <Card>{t('Engineering', 'Ingeniería')}</Card>
        <Card>{t('Marketing', 'Mercadeo')}</Card>
        <Card>{t('Finance', 'Finanzas')}</Card>
      </Grid>
    </div>
  );
}
