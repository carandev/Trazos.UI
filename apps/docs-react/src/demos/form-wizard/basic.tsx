import { useState } from 'react';
import { FormWizard, FormWizardStep, TextInput } from '@carandev/trazos-ui';
import { t } from '../../i18n';

export default function Demo() {
  const [name, setName] = useState('');
  const [job, setJob] = useState('');
  const [errors, setErrors] = useState<{ name?: string; job?: string }>({});
  const [saved, setSaved] = useState<string | null>(null);
  const required = t('This field is required.', 'Este campo es obligatorio.');

  const checkName = () => {
    setErrors({ name: name.trim() ? undefined : required });
    return name.trim() !== '';
  };
  const checkJob = async () => {
    setErrors({ job: job.trim() ? undefined : required });
    if (!job.trim()) return false;
    await new Promise((resolve) => setTimeout(resolve, 800)); // A call to your API.
    return true;
  };

  return (
    <div className="docs-stack">
      <FormWizard
        label={t('New employee', 'Nuevo empleado')}
        backText={t('Back', 'Atrás')}
        nextText={t('Next', 'Siguiente')}
        finishText={t('Finish', 'Finalizar')}
        onFinish={() => setSaved(`${name} · ${job}`)}
      >
        <FormWizardStep title={t('Person', 'Persona')} validate={checkName}>
          <TextInput label={t('Full name', 'Nombre completo')} required value={name} onValueChange={setName} error={errors.name} />
        </FormWizardStep>
        <FormWizardStep
          title={t('Job', 'Cargo')}
          description={t('Takes a moment to check', 'Tarda un momento en revisarse')}
          validate={checkJob}
        >
          <TextInput label={t('Position', 'Cargo')} required value={job} onValueChange={setJob} error={errors.job} />
        </FormWizardStep>
        <FormWizardStep title={t('Review', 'Revisión')}>
          <p>
            {name} · {job}
          </p>
        </FormWizardStep>
      </FormWizard>
      <p className="docs-demo-output">
        {t('Saved:', 'Guardado:')} <strong>{saved ?? '—'}</strong>
      </p>
    </div>
  );
}
