import { PhotoFrame } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  return (
    <>
      {(['contain', 'cover', 'fill'] as const).map((fit) => (
        <PhotoFrame
          key={fit}
          src="demo-photo.svg"
          alt={t('A sun over the mountains', 'Un sol sobre las montañas')}
          fit={fit}
          caption={fit}
          style={{ width: '12rem', height: '9rem' }}
        />
      ))}
    </>
  );
}
