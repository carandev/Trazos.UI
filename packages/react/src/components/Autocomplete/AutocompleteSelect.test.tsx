import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';
import { describe, expect, it, vi } from 'vitest';
import { AutocompleteSelect } from './index';
import { TrazosLocalizationProvider, localizationEs } from '../../localization';
import { expectNoA11yViolations } from '../../../test/a11y';

interface Employee {
  id: number;
  name: string;
}

const employees: Employee[] = [
  { id: 1, name: 'Ana María Restrepo' },
  { id: 2, name: 'Julián Ospina' },
  { id: 3, name: 'Luisa Fernanda Gil' },
];

function Picker(props: { initial?: number | null; onValue?: (v: number | null) => void; error?: string }) {
  const [value, setValue] = useState<number | null>(props.initial ?? null);
  return (
    <>
      <AutocompleteSelect<Employee, number>
        id="employee"
        label="Employee"
        items={employees}
        itemText={(e) => e.name}
        valueSelector={(e) => e.id}
        value={value}
        error={props.error}
        onValueChange={(v) => {
          props.onValue?.(v);
          setValue(v);
        }}
      />
      <output>{value ?? 'none'}</output>
    </>
  );
}

describe('AutocompleteSelect', () => {
  it('lists every preloaded item on focus (minChars defaults to 0)', async () => {
    render(<Picker />);
    await userEvent.click(screen.getByRole('combobox', { name: 'Employee' }));
    expect(await screen.findAllByRole('option')).toHaveLength(3);
  });

  it('filters the preloaded list and binds the id of the chosen item', async () => {
    const onValue = vi.fn();
    render(<Picker onValue={onValue} />);
    const input = screen.getByRole('combobox');
    await userEvent.click(input);
    await userEvent.type(input, 'ospi');
    await waitFor(() => {
      expect(screen.getAllByRole('option')).toHaveLength(1);
    });
    await userEvent.click(screen.getByRole('option'));
    expect(onValue).toHaveBeenCalledWith(2);
    expect(screen.getByRole('status')).toHaveTextContent('2');
    expect(screen.getByText('Julián Ospina')).toHaveClass('trazos-autocomplete-selected-content');
  });

  it('shows the item of an existing value and clearing resets the value to null', async () => {
    const onValue = vi.fn();
    render(<Picker initial={3} onValue={onValue} />);
    expect(screen.getByText('Luisa Fernanda Gil')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Clear selection' }));
    expect(onValue).toHaveBeenCalledWith(null);
    expect(screen.getByRole('status')).toHaveTextContent('none');
    expect(screen.getByRole('combobox')).toBeInTheDocument();
  });

  it('uses English default texts', async () => {
    render(
      <AutocompleteSelect<Employee, number>
        label="Employee"
        items={employees}
        itemText={(e) => e.name}
        valueSelector={(e) => e.id}
      />,
    );
    await userEvent.type(screen.getByRole('combobox'), 'zzz');
    expect(await screen.findByText('No results')).toBeInTheDocument();
  });

  it('works uncontrolled from defaultValue', async () => {
    const onValueChange = vi.fn();
    render(
      <AutocompleteSelect<Employee, number>
        label="Employee"
        items={employees}
        itemText={(e) => e.name}
        valueSelector={(e) => e.id}
        defaultValue={1}
        onValueChange={onValueChange}
      />,
    );
    expect(screen.getByText('Ana María Restrepo')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Clear selection' }));
    expect(onValueChange).toHaveBeenCalledWith(null);
    expect(screen.queryByText('Ana María Restrepo')).not.toBeInTheDocument();
  });

  it('uses a search function and resolves an existing value that is not in the items', async () => {
    const resolveItem = vi.fn((id: number) => Promise.resolve(employees.find((e) => e.id === id) ?? null));
    const searchFn = vi.fn((q: string) => employees.filter((e) => e.name.toLowerCase().includes(q.toLowerCase())));
    function Remote() {
      const [value, setValue] = useState<number | null>(2);
      return (
        <AutocompleteSelect<Employee, number>
          label="Employee"
          searchFn={searchFn}
          resolveItem={resolveItem}
          itemText={(e) => e.name}
          valueSelector={(e) => e.id}
          value={value}
          onValueChange={setValue}
          debounceMs={0}
        />
      );
    }
    render(<Remote />);
    expect(await screen.findByText('Julián Ospina')).toBeInTheDocument();
    expect(resolveItem).toHaveBeenCalledWith(2, expect.any(AbortSignal));

    await userEvent.click(screen.getByRole('button', { name: 'Clear selection' }));
    const input = screen.getByRole('combobox');
    await userEvent.type(input, 'gil');
    await waitFor(() => {
      expect(searchFn).toHaveBeenLastCalledWith('gil', expect.any(AbortSignal));
    });
    await userEvent.click(await screen.findByRole('option', { name: 'Luisa Fernanda Gil' }));
    expect(screen.getByText('Luisa Fernanda Gil')).toHaveClass('trazos-autocomplete-selected-content');
    expect(resolveItem).toHaveBeenCalledTimes(1);
  });

  it('ignores a resolved item whose value does not match', async () => {
    render(
      <AutocompleteSelect<Employee, number>
        label="Employee"
        items={[]}
        resolveItem={() => employees[0]}
        itemText={(e) => e.name}
        valueSelector={(e) => e.id}
        value={9}
      />,
    );
    await new Promise((r) => setTimeout(r, 10));
    expect(screen.queryByText('Ana María Restrepo')).not.toBeInTheDocument();
    expect(screen.getByRole('combobox')).toBeInTheDocument();
  });

  it('shows the error in .trazos-input-error and wires aria attributes like TextInput', () => {
    const { container, rerender } = render(
      <AutocompleteSelect<Employee, number>
        id="employee"
        label="Employee"
        items={employees}
        itemText={(e) => e.name}
        valueSelector={(e) => e.id}
        helperText="Pick one"
      />,
    );
    const input = screen.getByRole('combobox');
    const helper = container.querySelector('.trazos-input-helper');
    expect(helper).toHaveClass('trazos-input-helper', 'trazos-autocomplete-helper');
    expect(helper).toHaveTextContent('Pick one');
    expect(helper).toHaveAttribute('id', 'employee-helper');
    expect(input).toHaveAttribute('aria-describedby', 'employee-helper');
    expect(input).not.toHaveAttribute('aria-invalid');

    rerender(
      <AutocompleteSelect<Employee, number>
        id="employee"
        label="Employee"
        items={employees}
        itemText={(e) => e.name}
        valueSelector={(e) => e.id}
        helperText="Pick one"
        error="Choose an employee."
      />,
    );
    const alert = screen.getByRole('alert');
    expect(alert).toHaveClass('trazos-input-error', 'trazos-autocomplete-error');
    expect(alert).toHaveAttribute('id', 'employee-error');
    expect(alert).toHaveTextContent('Choose an employee.');
    expect(container.querySelector('.trazos-input-helper')).not.toBeInTheDocument();
    expect(container.querySelector('.trazos-autocomplete-helper')).not.toBeInTheDocument();
    expect(input).toHaveAttribute('id', 'employee');
    expect(input).toHaveAttribute('aria-invalid', 'true');
    expect(input).toHaveAttribute('aria-describedby', 'employee-error');
  });

  it('has no accessibility violations', async () => {
    const { container } = render(<Picker initial={1} />);
    await expectNoA11yViolations(container);
  });

  it('does not show a create row when onCreate is omitted', async () => {
    render(<Picker />);
    const input = screen.getByRole('combobox');
    await userEvent.type(input, 'Gerente');
    expect(await screen.findByText('No results')).toBeInTheDocument();
    expect(screen.queryAllByRole('option')).toHaveLength(0);
  });

  it('shows a create row for unmatched text and invokes onCreate on click', async () => {
    const onCreate = vi.fn();
    render(
      <AutocompleteSelect<Employee, number>
        label="Employee"
        items={employees}
        itemText={(e) => e.name}
        valueSelector={(e) => e.id}
        debounceMs={0}
        onCreate={onCreate}
      />,
    );
    const input = screen.getByRole('combobox');
    await userEvent.type(input, '  Ana  ');

    const options = await screen.findAllByRole('option');
    expect(options).toHaveLength(2);
    expect(options[1]).toHaveTextContent('Create «Ana»');

    await userEvent.click(screen.getByRole('option', { name: 'Create «Ana»' }));
    expect(onCreate).toHaveBeenCalledWith('Ana');
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
  });

  it('replaces no results with create row and supports keyboard ArrowDown and Enter', async () => {
    const onCreate = vi.fn();
    render(
      <AutocompleteSelect<Employee, number>
        label="Employee"
        items={employees}
        itemText={(e) => e.name}
        valueSelector={(e) => e.id}
        debounceMs={0}
        onCreate={onCreate}
      />,
    );
    const input = screen.getByRole('combobox');
    await userEvent.type(input, 'Ana');
    await waitFor(() => {
      expect(screen.getAllByRole('option')).toHaveLength(2);
    });

    await userEvent.keyboard('{ArrowDown}{Enter}');
    expect(onCreate).toHaveBeenCalledWith('Ana');
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();

    await userEvent.click(input);
    await userEvent.type(input, 'Carlos');
    const createOption = await screen.findByRole('option', { name: 'Create «Carlos»' });
    expect(createOption).toBeInTheDocument();
    expect(screen.queryByText('No results')).not.toBeInTheDocument();

    await userEvent.keyboard('{Enter}');
    expect(onCreate).toHaveBeenCalledWith('Carlos');
  });

  it('hides the create row for exact match (case-insensitive, trimmed) or whitespace', async () => {
    render(
      <AutocompleteSelect<Employee, number>
        label="Employee"
        items={employees}
        itemText={(e) => e.name}
        valueSelector={(e) => e.id}
        debounceMs={0}
        onCreate={vi.fn()}
      />,
    );
    const input = screen.getByRole('combobox');
    await userEvent.click(input);
    await userEvent.type(input, '   ');
    expect(await screen.findAllByRole('option')).toHaveLength(3);

    await userEvent.clear(input);
    await userEvent.type(input, '  ana maría restrepo  ');
    await waitFor(() => {
      const options = screen.getAllByRole('option');
      expect(options).toHaveLength(1);
      expect(options[0]).toHaveTextContent('Ana María Restrepo');
    });
  });

  it('uses Spanish localization for the create row', async () => {
    render(
      <TrazosLocalizationProvider localization={localizationEs}>
        <AutocompleteSelect<Employee, number>
          label="Empleado"
          items={employees}
          itemText={(e) => e.name}
          valueSelector={(e) => e.id}
          debounceMs={0}
          onCreate={vi.fn()}
        />
      </TrazosLocalizationProvider>,
    );
    const input = screen.getByRole('combobox');
    await userEvent.type(input, 'Coordinador');
    expect(await screen.findByRole('option', { name: 'Crear «Coordinador»' })).toBeInTheDocument();
  });

  it('resolves an existing value and ignores stale resolution when AbortController is undefined (Safari 12.0)', async () => {
    vi.stubGlobal('AbortController', undefined);
    try {
      let resolveFirst!: (item: Employee | null) => void;
      const resolveItem = vi
        .fn<(value: number, signal: AbortSignal) => Promise<Employee | null>>()
        .mockImplementationOnce(
          () =>
            new Promise<Employee | null>((resolve) => {
              resolveFirst = resolve;
            }),
        )
        .mockResolvedValueOnce(employees[2] ?? null);

      const { rerender } = render(
        <AutocompleteSelect<Employee, number>
          label="Employee"
          items={[]}
          itemText={(e) => e.name}
          valueSelector={(e) => e.id}
          value={2}
          resolveItem={resolveItem}
        />,
      );

      rerender(
        <AutocompleteSelect<Employee, number>
          label="Employee"
          items={[]}
          itemText={(e) => e.name}
          valueSelector={(e) => e.id}
          value={3}
          resolveItem={resolveItem}
        />,
      );

      expect(await screen.findByText('Luisa Fernanda Gil')).toBeInTheDocument();

      resolveFirst(employees[1] ?? null);
      await new Promise((r) => setTimeout(r, 0));
      expect(screen.getByText('Luisa Fernanda Gil')).toBeInTheDocument();
      expect(screen.queryByText('Julián Ospina')).not.toBeInTheDocument();
    } finally {
      vi.unstubAllGlobals();
    }
  });

  describe('while onCreate is pending', () => {
    const renderPending = async (onCreate: (text: string) => Promise<void>) => {
      const view = render(
        <AutocompleteSelect<Employee, number>
          label="Employee"
          items={employees}
          itemText={(e) => e.name}
          valueSelector={(e) => e.id}
          debounceMs={0}
          onCreate={onCreate}
        />,
      );
      await userEvent.type(screen.getByRole('combobox'), 'Carlos');
      await userEvent.click(await screen.findByRole('option', { name: 'Create «Carlos»' }));
      return view;
    };

    it('keeps the row busy, runs once and closes at the end', async () => {
      let finish = () => {};
      const onCreate = vi.fn(() => new Promise<void>((resolve) => { finish = resolve; }));
      const { container } = await renderPending(onCreate);

      const row = screen.getByRole('option', { name: 'Creating «Carlos»…' });
      expect(row).toHaveAttribute('aria-disabled', 'true');
      expect(screen.getByRole('status')).toHaveTextContent('Creating «Carlos»…');
      expect(container.querySelector('.trazos-autocomplete-spinner')).not.toBeNull();
      await userEvent.click(row);
      await userEvent.type(screen.getByRole('combobox'), 'x{Enter}');
      expect(onCreate).toHaveBeenCalledTimes(1);

      finish();
      await waitFor(() => { expect(screen.queryByRole('listbox')).not.toBeInTheDocument(); });
      expect(screen.getByRole('combobox')).toHaveValue('');
    });

    it('keeps the text when it fails, to try again', async () => {
      const log = vi.spyOn(console, 'error').mockImplementation(() => {});
      await renderPending(() => Promise.reject(new Error('No connection')));
      const row = await screen.findByRole('option', { name: 'Create «Carlos»' });
      expect(row).not.toHaveAttribute('aria-disabled');
      expect(screen.getByRole('combobox')).toHaveValue('Carlos');
      expect(log).toHaveBeenCalledOnce();
      log.mockRestore();
    });
  });
});
