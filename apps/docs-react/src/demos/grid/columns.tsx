import { Card, Grid, GridItem } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  return (
    <div className="docs-stack">
      <Grid columns={1} columnsSm={2} columnsLg={4}>
        <GridItem span={1} spanSm={2}>
          <Card>{t('Takes two columns', 'Ocupa dos columnas')}</Card>
        </GridItem>
        <Card>{t('Employees', 'Empleados')}</Card>
        <Card>{t('Payroll', 'Nómina')}</Card>
      </Grid>
    </div>
  );
}
