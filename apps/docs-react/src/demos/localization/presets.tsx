import { useState } from 'react';
import { Button, Pagination, TrazosLocalizationProvider, localizationEn, localizationEs } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  // One provider at the root of the app changes every default text at once.
  const [language, setLanguage] = useState<'en' | 'es'>('es');
  const [page, setPage] = useState(1);

  return (
    <div className="docs-stack">
      <div className="docs-row">
        <Button variant={language === 'es' ? 'primary' : 'outline'} onClick={() => setLanguage('es')}>
          {t('Spanish preset', 'Preajuste en español')}
        </Button>
        <Button variant={language === 'en' ? 'primary' : 'outline'} onClick={() => setLanguage('en')}>
          {t('English preset', 'Preajuste en inglés')}
        </Button>
      </div>
      <TrazosLocalizationProvider localization={language === 'es' ? localizationEs : localizationEn}>
        <Pagination page={page} onPageChange={setPage} pageSize={6} totalCount={20} />
      </TrazosLocalizationProvider>
    </div>
  );
}
