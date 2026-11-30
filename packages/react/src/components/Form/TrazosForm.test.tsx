import { render, screen, fireEvent } from '@testing-library/react';
import { createRef, type SubmitEvent } from 'react';
import { describe, expect, it, vi } from 'vitest';
import { TrazosForm } from './index';
import { DateRangeInput } from '../DateRangeInput';
import { TrazosLocalizationProvider, localizationEs } from '../../localization';
import { expectNoA11yViolations } from '../../../test/a11y';

describe('TrazosForm', () => {
  it('prevents the native submit and calls onSubmit with the event', () => {
    const onSubmit = vi.fn<(event: SubmitEvent<HTMLFormElement>) => void>();
    const { container } = render(
      <TrazosForm onSubmit={onSubmit}>
        <button type="submit">Save</button>
      </TrazosForm>,
    );

    const form = container.querySelector('form');
    if (!(form instanceof HTMLFormElement)) throw new Error('form missing');
    fireEvent.submit(form);

    expect(onSubmit).toHaveBeenCalledTimes(1);
    expect(onSubmit.mock.calls[0]?.[0]?.defaultPrevented).toBe(true);
  });

  it('renders the error summary with each message as a list item', () => {
    render(<TrazosForm errors={['Name is required.', 'Email is invalid.']} />);

    const summary = screen.getByRole('alert');
    expect(summary).toHaveClass('trazos-form-summary');
    expect(screen.getByText('Please fix the following:')).toBeInTheDocument();
    expect(screen.getAllByRole('listitem').map((item) => item.textContent)).toEqual([
      'Name is required.',
      'Email is invalid.',
    ]);
  });

  it('uses a custom error summary label', () => {
    render(<TrazosForm errors={['Oops.']} errorSummaryLabel="Fix these:" />);
    expect(screen.getByText('Fix these:')).toBeInTheDocument();
  });

  it('omits the summary when errors is empty or undefined', () => {
    const { rerender } = render(<TrazosForm />);
    expect(screen.queryByRole('alert')).toBeNull();

    rerender(<TrazosForm errors={[]} />);
    expect(screen.queryByRole('alert')).toBeNull();
  });

  it('forwards the ref, className and native attributes to the root', () => {
    const ref = createRef<HTMLFormElement>();
    render(<TrazosForm ref={ref} className="extra" data-x="1" />);
    expect(ref.current?.tagName).toBe('FORM');
    expect(ref.current).toHaveClass('trazos-form', 'extra');
    expect(ref.current).toHaveAttribute('data-x', '1');
  });

  it('has no accessibility violations without a summary', async () => {
    const { container } = render(
      <TrazosForm>
        <label>
          Name <input />
        </label>
      </TrazosForm>,
    );
    await expectNoA11yViolations(container);
  });

  it('has no accessibility violations with the summary showing', async () => {
    const { container } = render(
      <TrazosForm errors={['Name is required.']}>
        <label>
          Name <input />
        </label>
      </TrazosForm>,
    );
    await expectNoA11yViolations(container);
  });

  it('shows the number of fields that need attention when asked', () => {
    const { container } = render(
      <TrazosLocalizationProvider localization={localizationEs}>
        <TrazosForm showMissingFieldsCount errors={['A', 'B', 'C', 'D', 'E', 'F', 'G']} />
      </TrazosLocalizationProvider>,
    );
    expect(container.querySelector('.trazos-form-summary-title')).toHaveTextContent('Faltan 7 campos');
  });

  it('uses the singular headline and counts invalid fields, not messages', () => {
    const { container, rerender } = render(<TrazosForm showMissingFieldsCount errors={['Name is required']} />);
    expect(container.querySelector('.trazos-form-summary-title')).toHaveTextContent('1 field needs attention');

    rerender(<TrazosForm showMissingFieldsCount invalidFieldCount={1} errors={['Too short', 'Must be unique']} />);
    expect(container.querySelector('.trazos-form-summary-title')).toHaveTextContent('1 field needs attention');
  });

  it('keeps the label as the title without showMissingFieldsCount', () => {
    const { container } = render(<TrazosForm errors={['A', 'B']} />);
    expect(container.querySelector('.trazos-form-summary-title')).toHaveTextContent('Please fix the following:');
  });

  it('moves the focus to the first invalid field after a submit when asked', () => {
    function Form({ invalid }: { invalid: boolean }) {
      return (
        <TrazosForm focusFirstInvalidField>
          <input aria-label="ok" />
          <input aria-label="first" aria-invalid={invalid} />
          <input aria-label="second" aria-invalid={invalid} />
          <button type="submit">Save</button>
        </TrazosForm>
      );
    }
    const { container, rerender } = render(<Form invalid={false} />);
    fireEvent.submit(container.querySelector('form') as HTMLFormElement);
    rerender(<Form invalid />);
    expect(screen.getByLabelText('first')).toHaveFocus();
  });

  it('does not move the focus by default', () => {
    const { container } = render(
      <TrazosForm>
        <input aria-label="first" aria-invalid />
      </TrazosForm>,
    );
    fireEvent.submit(container.querySelector('form') as HTMLFormElement);
    expect(screen.getByLabelText('first')).not.toHaveFocus();
  });

  it('calls a stable callback ref only on mount and unmount', () => {
    const calls: string[] = [];
    const ref = (node: HTMLFormElement | null) => {
      calls.push(node ? 'node' : 'null');
    };
    const { rerender, unmount } = render(<TrazosForm ref={ref} />);
    rerender(<TrazosForm ref={ref} className="x" />);
    unmount();
    expect(calls).toEqual(['node', 'null']);
  });

  it('gives an object ref the form and clears it on unmount', () => {
    const ref = createRef<HTMLFormElement>();
    const { container, unmount } = render(<TrazosForm ref={ref} />);
    expect(ref.current).toBe(container.querySelector('form'));
    unmount();
    expect(ref.current).toBeNull();
  });

  it('moves the focus to the first input of an invalid DateRangeInput when focusFirstInvalidField is on', () => {
    const { container } = render(
      <TrazosForm focusFirstInvalidField>
        <input aria-label="ok" />
        <DateRangeInput label="Vacations" start="2026-11-27" end="2026-11-01" />
        <button type="submit">Save</button>
      </TrazosForm>,
    );
    fireEvent.submit(container.querySelector('form') as HTMLFormElement);
    expect(screen.getByLabelText('Start date')).toHaveFocus();
  });
});
