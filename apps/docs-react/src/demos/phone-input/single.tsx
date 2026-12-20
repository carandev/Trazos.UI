import { useState } from 'react';
import { PhoneInput } from '@carandev/trazos-ui';
import { t } from '../../i18n';

const countries = [{ dialCode: '+57', name: 'Colombia' }];

export default function Demo() {
  const [phone, setPhone] = useState<string | null>(null);

  return (
    <PhoneInput label={t('Phone', 'Teléfono')} countries={countries} defaultDialCode="+57" value={phone} onValueChange={setPhone} />
  );
}
