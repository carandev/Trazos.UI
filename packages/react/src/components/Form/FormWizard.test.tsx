import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';
import { describe, expect, it, vi } from 'vitest';
import { TextInput } from '../Input';
import { FormWizard, FormWizardStep } from './FormWizard';
import { expectNoA11yViolations } from '../../../test/a11y';

function Employee({ onFinish, validateJob }: { onFinish?: () => unknown; validateJob?: () => Promise<boolean> }) {
  const [name, setName] = useState('');
  const [error, setError] = useState<string>();
  return (
    <FormWizard label="New employee" onFinish={onFinish}>
      <FormWizardStep
        title="Person"
        validate={() => {
          setError(name ? undefined : 'Name is required.');
          return name !== '';
        }}
      >
        <TextInput label="Name" value={name} error={error} onChange={(e) => { setName(e.target.value); }} />
      </FormWizardStep>
      <FormWizardStep title="Job" validate={validateJob}>
        <TextInput label="Job" />
      </FormWizardStep>
    </FormWizard>
  );
}

const toJob = async () => {
  await userEvent.type(screen.getByLabelText('Name'), 'Ana{Enter}');
  await screen.findByRole('group', { name: 'Job' });
};

describe('FormWizard', () => {
  it('stays on an invalid step and focuses its first invalid field', async () => {
    const { container } = render(<Employee />);
    await userEvent.click(screen.getByRole('button', { name: 'Next' }));
    expect(await screen.findByText('Name is required.')).toBeInTheDocument();
    await waitFor(() => { expect(screen.getByLabelText('Name')).toHaveFocus(); });
    expect(screen.queryByRole('button', { name: 'Back' })).not.toBeInTheDocument();
    await expectNoA11yViolations(container);
  });

  it('moves with Enter, goes back keeping the values and finishes', async () => {
    const onFinish = vi.fn();
    render(<Employee onFinish={onFinish} />);
    await toJob();
    await waitFor(() => { expect(screen.getByRole('group', { name: 'Job' })).toHaveFocus(); });
    await userEvent.type(screen.getByRole('textbox', { name: 'Job' }), 'Cook');
    await userEvent.click(screen.getByRole('button', { name: 'Back' }));
    expect(screen.getByLabelText('Name')).toHaveValue('Ana');
    await userEvent.click(screen.getByRole('button', { name: 'Next' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Finish' }));
    await waitFor(() => { expect(onFinish).toHaveBeenCalledOnce(); });
    expect(screen.getByRole('textbox', { name: 'Job' })).toHaveValue('Cook');
  });

  it('is busy while a step validates', async () => {
    let finish: (valid: boolean) => void = () => {};
    const onFinish = vi.fn();
    render(<Employee onFinish={onFinish} validateJob={() => new Promise((resolve) => { finish = resolve; })} />);
    await toJob();
    await userEvent.click(screen.getByRole('button', { name: 'Finish' }));
    await waitFor(() => { expect(screen.getByRole('button', { name: 'Finish' })).toBeDisabled(); });
    finish(false);
    await waitFor(() => { expect(screen.getByRole('button', { name: 'Finish' })).toBeEnabled(); });
    expect(onFinish).not.toHaveBeenCalled();
  });
});
