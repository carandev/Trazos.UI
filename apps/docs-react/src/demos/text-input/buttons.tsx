import { useState } from 'react';
import { Button, CopyButton, TextInput } from '@carandev/trazos-ui';
import { t } from '../../i18n';

const apiKey = 'demo-1234-abcd';

export default function Demo() {
  const [password, setPassword] = useState('trazos');
  const [show, setShow] = useState(false);

  return (
    <div className="docs-grid-2">
      <TextInput
        label={t('Password', 'Contraseña')}
        type={show ? 'text' : 'password'}
        value={password}
        onValueChange={setPassword}
        trailingIcon={
          <Button size="small" variant="ghost" aria-pressed={show} onClick={() => setShow(!show)}>
            {t('Show', 'Mostrar')}
          </Button>
        }
      />
      <TextInput
        label={t('API key', 'Clave de API')}
        value={apiKey}
        readOnly
        trailingIcon={<CopyButton value={apiKey} label={t('Copy the key', 'Copiar la clave')} copiedLabel={t('Copied', 'Copiada')} />}
      />
    </div>
  );
}
