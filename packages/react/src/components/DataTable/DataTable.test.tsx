import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createRef, useState } from 'react';
import { describe, expect, it, vi } from 'vitest';
import { DataTable, SortHeader, TableCell } from './index';
import type { TableSort } from './index';
import { expectNoA11yViolations } from '../../../test/a11y';
import { TrazosOptionsProvider } from '../../options';

interface Person {
  id: number;
  name: string;
}

const people: Person[] = [
  { id: 1, name: 'Ana' },
  { id: 2, name: 'Luis' },
];

const header = (
  <>
    <th>Id</th>
    <th>Name</th>
  </>
);

const row = (p: Person) => (
  <>
    <td>{p.id}</td>
    <td>{p.name}</td>
  </>
);

describe('DataTable', () => {
  it('renders wrapper, container, table, header and one row per item', () => {
    const { container } = render(<DataTable items={people} tableHeader={header} rowTemplate={row} />);
    const wrapper = container.firstElementChild;
    expect(wrapper).toHaveClass('trazos-table-wrapper');
    expect(wrapper?.firstElementChild).toHaveClass('trazos-table-container');
    const table = screen.getByRole('table');
    expect(table).toHaveClass('trazos-table');
    expect(container.querySelector('thead')).toHaveClass('trazos-table-head');
    expect(container.querySelector('tbody')).toHaveClass('trazos-table-body');
    expect(screen.getAllByRole('columnheader').map((h) => h.textContent)).toEqual(['Id', 'Name']);
    const rows = container.querySelectorAll('tbody tr');
    expect(rows).toHaveLength(2);
    expect(rows[0]).toHaveClass('trazos-table-row');
    expect(rows[0]).not.toHaveClass('trazos-table-row-interactive');
    expect(rows[0]).not.toHaveAttribute('tabindex');
    expect(within(rows[1] as HTMLElement).getByText('Luis')).toBeInTheDocument();
  });

  it('omits the thead when no header is given', () => {
    const { container } = render(<DataTable items={people} rowTemplate={row} />);
    expect(container.querySelector('thead')).toBeNull();
  });

  it('shows the default Spanish empty message when items are missing or empty', () => {
    const { container, rerender } = render(<DataTable<Person> rowTemplate={row} />);
    const cell = container.querySelector('td.trazos-table-empty');
    expect(cell).toHaveAttribute('colspan', '100');
    expect(cell?.querySelector('p.trazos-table-empty-text')).toHaveTextContent('No hay registros disponibles.');
    rerender(<DataTable items={[]} rowTemplate={row} emptyMessage="Nothing here" />);
    expect(screen.getByText('Nothing here')).toHaveClass('trazos-table-empty-text');
  });

  it('renders custom empty content instead of the message', () => {
    const { container } = render(
      <DataTable items={[]} rowTemplate={row} emptyContent={<strong>Empty!</strong>} />,
    );
    expect(container.querySelector('.trazos-table-empty')).toContainElement(screen.getByText('Empty!'));
    expect(container.querySelector('.trazos-table-empty-text')).toBeNull();
  });

  it('renders loadingRows skeleton rows while loading, ignoring items', () => {
    const { container, rerender } = render(<DataTable items={people} rowTemplate={row} loading />);
    let rows = container.querySelectorAll('tbody tr');
    expect(rows).toHaveLength(3);
    for (const r of rows) {
      expect(r).toHaveClass('trazos-table-loading-row');
      const td = r.querySelector('td');
      expect(td).toHaveAttribute('colspan', '100');
      const skeleton = td?.querySelector<HTMLElement>('.trazos-skeleton');
      expect(skeleton).toHaveClass('trazos-skeleton-text');
      expect(skeleton?.style.height).toBe('1.25rem');
    }
    expect(screen.queryByText('Ana')).toBeNull();
    rerender(<DataTable items={people} rowTemplate={row} loading loadingRows={5} />);
    rows = container.querySelectorAll('tbody tr');
    expect(rows).toHaveLength(5);
  });

  it('makes rows interactive and calls onRowClick with the item on click, Enter and Space', async () => {
    const onRowClick = vi.fn();
    const user = userEvent.setup();
    const { container } = render(<DataTable items={people} rowTemplate={row} onRowClick={onRowClick} />);
    const rows = container.querySelectorAll<HTMLElement>('tbody tr');
    expect(rows[0]).toHaveClass('trazos-table-row', 'trazos-table-row-interactive');
    expect(rows[0]).toHaveAttribute('tabindex', '0');
    await user.click(screen.getByText('Luis'));
    expect(onRowClick).toHaveBeenLastCalledWith(people[1]);
    rows[0]?.focus();
    await user.keyboard('{Enter}');
    expect(onRowClick).toHaveBeenLastCalledWith(people[0]);
    await user.keyboard(' ');
    expect(onRowClick).toHaveBeenCalledTimes(3);
    expect(onRowClick).toHaveBeenLastCalledWith(people[0]);
  });

  it('sets the accessible name of interactive rows from rowAriaLabel', () => {
    render(
      <DataTable
        items={people}
        rowTemplate={row}
        onRowClick={() => undefined}
        rowAriaLabel={(p) => `Ver detalle de ${p.name}`}
      />,
    );
    expect(screen.getByRole('row', { name: 'Ver detalle de Ana' })).toBeInTheDocument();
    expect(screen.getByRole('row', { name: 'Ver detalle de Luis' })).toBeInTheDocument();
  });

  it('ignores rowAriaLabel on non-interactive rows', () => {
    const { container } = render(
      <DataTable items={people} rowTemplate={row} rowAriaLabel={(p) => `Ver detalle de ${p.name}`} />,
    );
    const rows = container.querySelectorAll<HTMLElement>('tbody tr');
    expect(rows[0]).not.toHaveAttribute('aria-label');
  });

  it('uses getRowKey for row keys without warnings', () => {
    const errors = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    render(<DataTable items={people} rowTemplate={row} getRowKey={(p) => p.id} />);
    expect(errors).not.toHaveBeenCalled();
    errors.mockRestore();
  });

  it('forwards ref, class and native attributes to the wrapper', () => {
    const ref = createRef<HTMLDivElement>();
    const { container } = render(
      <DataTable ref={ref} items={people} rowTemplate={row} className="extra" data-x="1" />,
    );
    const wrapper = container.firstElementChild;
    expect(ref.current).toBe(wrapper);
    expect(wrapper).toHaveClass('trazos-table-wrapper', 'extra');
    expect(wrapper).toHaveAttribute('data-x', '1');
  });

  it('has no accessibility violations', async () => {
    const { container } = render(
      <DataTable items={people} tableHeader={header} rowTemplate={row} onRowClick={() => undefined} />,
    );
    await expectNoA11yViolations(container);
  });
});

interface Employee {
  name: string;
  salary: number;
}

const employees: Employee[] = [
  { name: 'Ada', salary: 10 },
  { name: 'Grace', salary: 20 },
];

function EmployeeTable({
  onSortChange,
  onRowClick,
  onEdit,
  initialSort = null,
}: {
  onSortChange?: (sort: TableSort) => void;
  onRowClick?: (item: Employee) => void;
  onEdit?: (item: Employee) => void;
  initialSort?: TableSort | null;
}) {
  const [sort, setSort] = useState<TableSort | null>(initialSort);
  return (
    <DataTable
      items={employees}
      ariaLabel="Employees"
      sort={sort}
      onSortChange={(next) => {
        setSort(next);
        onSortChange?.(next);
      }}
      onRowClick={onRowClick}
      actionsLabel="Acciones"
      toolbar={<input aria-label="Filter" className="filter" />}
      tableHeader={
        <>
          <SortHeader field="name">Name</SortHeader>
          <SortHeader field="salary" align="end">
            Salary
          </SortHeader>
        </>
      }
      rowTemplate={(e) => (
        <>
          <td>{e.name}</td>
          <td className="trazos-cell-numeric">{e.salary}</td>
        </>
      )}
      rowActions={(e) => (
        <button type="button" className="edit" onClick={() => onEdit?.(e)}>
          Edit {e.name}
        </button>
      )}
      tableFooter={
        <>
          <td>Total</td>
          <td className="trazos-cell-numeric">30</td>
        </>
      }
      pagination={<nav aria-label="Pager" className="pager" />}
    />
  );
}

describe('DataTable sorting and slots', () => {
  it('exposes aria-sort and reports a new column ascending and the same column flipped', async () => {
    const onSortChange = vi.fn();
    const user = userEvent.setup();
    const { container } = render(<EmployeeTable onSortChange={onSortChange} />);
    const headers = () => [...container.querySelectorAll('th.trazos-sort-header')];
    expect(headers().map((h) => h.getAttribute('aria-sort'))).toEqual(['none', 'none']);
    expect(headers()[0]).toHaveAttribute('scope', 'col');

    await user.click(screen.getByRole('button', { name: 'Name' }));
    expect(onSortChange).toHaveBeenLastCalledWith({ field: 'name', descending: false });
    expect(headers()[0]).toHaveAttribute('aria-sort', 'ascending');
    expect(headers()[0]?.querySelector('svg')).toHaveClass('trazos-sort-icon', 'trazos-sort-icon-ascending');

    await user.click(screen.getByRole('button', { name: 'Name' }));
    expect(onSortChange).toHaveBeenLastCalledWith({ field: 'name', descending: true });
    expect(headers()[0]).toHaveAttribute('aria-sort', 'descending');

    await user.click(screen.getByRole('button', { name: 'Salary' }));
    expect(onSortChange).toHaveBeenLastCalledWith({ field: 'salary', descending: false });
    expect(onSortChange).toHaveBeenCalledTimes(3);
    expect(headers().map((h) => h.getAttribute('aria-sort'))).toEqual(['none', 'ascending']);
    expect(headers()[1]).toHaveClass('trazos-cell-end');
    expect(headers()[0]?.querySelector('svg')).toHaveClass('trazos-sort-icon-none');
  });

  it('does not sort the items itself', async () => {
    const user = userEvent.setup();
    render(<EmployeeTable initialSort={{ field: 'name', descending: false }} />);
    await user.click(screen.getByRole('button', { name: 'Name' }));
    const cells = screen.getAllByRole('row').slice(1, 3).map((r) => r.querySelector('td')?.textContent);
    expect(cells).toEqual(['Ada', 'Grace']);
  });

  it('keeps its own sort when uncontrolled', async () => {
    const user = userEvent.setup();
    const { container } = render(
      <DataTable
        items={people}
        defaultSort={{ field: 'name', descending: false }}
        tableHeader={<SortHeader field="name">Name</SortHeader>}
        rowTemplate={(p) => <td>{p.name}</td>}
      />,
    );
    const th = container.querySelector('th.trazos-sort-header');
    expect(th).toHaveAttribute('aria-sort', 'ascending');
    await user.click(screen.getByRole('button', { name: 'Name' }));
    expect(th).toHaveAttribute('aria-sort', 'descending');
  });

  it('renders a SortHeader outside a table as an unsorted header', async () => {
    const user = userEvent.setup();
    const { container } = render(
      <table>
        <thead>
          <tr>
            <SortHeader field="name" align="center" className="x">
              Name
            </SortHeader>
          </tr>
        </thead>
      </table>,
    );
    const th = container.querySelector('th');
    expect(th).toHaveClass('trazos-sort-header', 'trazos-cell-center', 'x');
    await user.click(screen.getByRole('button', { name: 'Name' }));
    expect(th).toHaveAttribute('aria-sort', 'none');
  });

  it('renders toolbar, footer, actions and pagination in their slots', () => {
    const { container } = render(<EmployeeTable />);
    expect(screen.getByRole('table', { name: 'Employees' })).toBeInTheDocument();
    const wrapper = container.firstElementChild;
    expect(wrapper?.firstElementChild).toHaveClass('trazos-table-toolbar');
    expect(container.querySelector('.trazos-table-toolbar input.filter')).not.toBeNull();
    expect(wrapper?.lastElementChild).toHaveClass('trazos-table-pagination');
    expect(container.querySelector('.trazos-table-pagination .pager')).not.toBeNull();
    expect(container.querySelector('tfoot.trazos-table-foot td')).toHaveTextContent('Total');
    expect(container.querySelectorAll('td.trazos-table-actions button.edit')).toHaveLength(2);
    expect(container.querySelector('td.trazos-table-actions > .trazos-table-actions-inner')).not.toBeNull();
    const actionsHead = container.querySelector('th.trazos-table-actions-head');
    expect(actionsHead).toHaveAttribute('scope', 'col');
    expect(actionsHead?.querySelector('.trazos-visually-hidden')).toHaveTextContent('Acciones');
    // The footer row gets an empty cell under the actions column.
    expect(container.querySelectorAll('tfoot tr > *')).toHaveLength(3);
  });

  it('defaults the actions column name to English', () => {
    const { container } = render(
      <DataTable items={people} tableHeader={header} rowTemplate={row} rowActions={() => <button type="button">Go</button>} />,
    );
    expect(container.querySelector('th.trazos-table-actions-head')).toHaveTextContent('Actions');
  });

  it('does not trigger the row click from row actions, by mouse or keyboard', async () => {
    const onRowClick = vi.fn();
    const onEdit = vi.fn();
    const user = userEvent.setup();
    render(<EmployeeTable onRowClick={onRowClick} onEdit={onEdit} />);
    await user.click(screen.getByRole('button', { name: 'Edit Grace' }));
    expect(onEdit).toHaveBeenLastCalledWith(employees[1]);
    screen.getByRole('button', { name: 'Edit Ada' }).focus();
    await user.keyboard('{Enter}');
    expect(onEdit).toHaveBeenLastCalledWith(employees[0]);
    expect(onRowClick).not.toHaveBeenCalled();
    await user.click(screen.getByText('Grace'));
    expect(onRowClick).toHaveBeenCalledExactlyOnceWith(employees[1]);
  });

  it('makes clickable rows reachable and opens them with Enter', async () => {
    const onRowClick = vi.fn();
    const user = userEvent.setup();
    const { container } = render(<EmployeeTable onRowClick={onRowClick} />);
    const first = container.querySelector<HTMLElement>('tbody tr.trazos-table-row');
    expect(first).toHaveAttribute('tabindex', '0');
    first?.focus();
    await user.keyboard('{Enter}');
    expect(onRowClick).toHaveBeenCalledExactlyOnceWith(employees[0]);
  });

  it('keeps the previous markup for a plain table', () => {
    const { container } = render(<DataTable items={people} tableHeader={header} rowTemplate={row} />);
    expect(container.querySelector('.trazos-table-toolbar')).toBeNull();
    expect(container.querySelector('.trazos-table-pagination')).toBeNull();
    expect(container.querySelector('tfoot')).toBeNull();
    expect(container.querySelector('.trazos-table-actions-head')).toBeNull();
    expect(container.querySelector('.trazos-table-actions')).toBeNull();
    expect(screen.getByRole('table')).not.toHaveAttribute('aria-label');
    expect(container.querySelector('thead tr')?.children).toHaveLength(2);
  });

  it('styles header, body and footer cells written by the consumer', () => {
    const { container } = render(<EmployeeTable />);
    const th = container.querySelector('thead th');
    const td = container.querySelector('tbody td');
    const foot = container.querySelector('tfoot td');
    if (!th || !td || !foot) throw new Error('cells missing');
    expect(getComputedStyle(th).paddingTop).toBe('14px');
    expect(getComputedStyle(th).textTransform).toBe('uppercase');
    expect(getComputedStyle(td).paddingTop).toBe('16px');
    expect(getComputedStyle(foot).fontWeight).toBe('700');
    const numeric = container.querySelector('tbody td.trazos-cell-numeric');
    if (!numeric) throw new Error('numeric cell missing');
    expect(getComputedStyle(numeric).textAlign).toBe('right');
  });

  it('has no accessibility violations with every slot', async () => {
    const { container } = render(<EmployeeTable onRowClick={() => undefined} />);
    await expectNoA11yViolations(container);
  });
});

describe('DataTable numeric columns and sticky last column', () => {
  it('right-aligns the header and the cells of a numeric column', () => {
    const { container } = render(
      <DataTable
        items={people}
        tableHeader={
          <>
            <SortHeader field="name">Name</SortHeader>
            <SortHeader field="id" numeric>
              Id
            </SortHeader>
          </>
        }
        rowTemplate={(p) => (
          <>
            <td>{p.name}</td>
            <TableCell numeric>{p.id}</TableCell>
          </>
        )}
      />,
    );

    const headers = container.querySelectorAll('th.trazos-sort-header');
    expect(headers[1]).toHaveClass('trazos-cell-numeric');
    expect(headers[0]).not.toHaveClass('trazos-cell-numeric');
    expect(container.querySelector('tbody td.trazos-cell-numeric')).not.toBeNull();
  });

  it('aligns a cell with the align prop', () => {
    const { container } = render(
      <DataTable items={people} tableHeader={header} rowTemplate={(p) => <TableCell align="center">{p.name}</TableCell>} />,
    );

    expect(container.querySelector('tbody td')).toHaveClass('trazos-cell-center');
  });

  it('keeps the last column sticky only when the table asks for it', () => {
    const plain = render(
      <DataTable items={people} tableHeader={header} rowTemplate={row} rowActions={() => <button type="button">Go</button>} />,
    );
    expect(plain.container.querySelector('.trazos-table-sticky-last')).toBeNull();

    const sticky = render(
      <DataTable
        items={people}
        tableHeader={header}
        rowTemplate={row}
        rowActions={() => <button type="button">Go</button>}
        stickyLastColumn
      />,
    );
    expect(sticky.container.querySelector('th.trazos-table-actions-head')).toHaveClass('trazos-table-sticky-last');
    expect(sticky.container.querySelector('td.trazos-table-actions')).toHaveClass('trazos-table-sticky-last');
  });
});

describe('DataTable multi-row footer', () => {
  it('renders multiple footer rows inside one tfoot via tableFooterRows', () => {
    const { container } = render(
      <DataTable
        items={people}
        tableHeader={
          <>
            <th>Concept</th>
            <th className="trazos-cell-numeric">Amount</th>
          </>
        }
        rowTemplate={(p) => (
          <>
            <td>{p.name}</td>
            <TableCell numeric>{p.id}</TableCell>
          </>
        )}
        tableFooterRows={
          <>
            <tr>
              <td>Earnings</td>
              <TableCell numeric>4,500,000</TableCell>
            </tr>
            <tr>
              <td>Deductions</td>
              <TableCell numeric>620,000</TableCell>
            </tr>
            <tr>
              <td>Net pay</td>
              <TableCell numeric>3,880,000</TableCell>
            </tr>
          </>
        }
      />,
    );

    const tfoots = container.querySelectorAll('tfoot.trazos-table-foot');
    expect(tfoots).toHaveLength(1);
    const rows = container.querySelectorAll('tfoot.trazos-table-foot > tr');
    expect(rows).toHaveLength(3);
    expect(rows[0]?.querySelectorAll('td')[0]).toHaveTextContent('Earnings');
    expect(rows[0]?.querySelectorAll('td')[1]).toHaveClass('trazos-cell-numeric');
    expect(rows[1]?.querySelectorAll('td')[0]).toHaveTextContent('Deductions');
    expect(rows[2]?.querySelectorAll('td')[0]).toHaveTextContent('Net pay');
  });

  it('keeps single-row tableFooter working unchanged and applies sticky-last-column to its actions cell', () => {
    const { container } = render(
      <DataTable
        items={people}
        tableHeader={header}
        rowTemplate={row}
        rowActions={() => <button type="button">Edit</button>}
        stickyLastColumn
        tableFooter={
          <>
            <td>Total</td>
            <TableCell numeric>3</TableCell>
          </>
        }
      />,
    );

    const rows = container.querySelectorAll('tfoot.trazos-table-foot > tr');
    expect(rows).toHaveLength(1);
    const cells = rows[0]?.querySelectorAll('td');
    expect(cells).toHaveLength(3);
    expect(cells?.[2]).toHaveClass('trazos-table-sticky-last');
  });
});

describe('DataTable stacked mode', () => {
  it('keeps default markup unchanged when stacked is never (default)', () => {
    const { container } = render(
      <DataTable
        items={people}
        tableHeader={
          <>
            <SortHeader field="id">Id</SortHeader>
            <th>Name</th>
          </>
        }
        rowTemplate={row}
      />,
    );

    const wrapper = container.firstElementChild;
    expect(wrapper).not.toHaveClass('trazos-table-stacked');
    expect(container.querySelector('table')).not.toHaveAttribute('role');
    expect(container.querySelector('tbody tr')).not.toHaveAttribute('role');
    for (const td of container.querySelectorAll('tbody td')) {
      expect(td).not.toHaveAttribute('data-label');
    }
  });

  it.each([
    ['always', 'trazos-table-stacked-always'],
    ['below-breakpoint', 'trazos-table-stacked-breakpoint'],
    ['auto', 'trazos-table-stacked-auto'],
  ] as const)('adds classes, ARIA roles, and derived data-label attributes for stacked="%s"', (mode, modeClass) => {
    const { container } = render(
      <DataTable
        stacked={mode}
        items={employees}
        tableHeader={
          <>
            <SortHeader field="name">Name</SortHeader>
            <SortHeader field="salary" numeric>
              Salary
            </SortHeader>
            <th>Role</th>
          </>
        }
        rowTemplate={(e) => (
          <>
            <td>{e.name}</td>
            <TableCell numeric>{e.salary}</TableCell>
            <TableCell label="Position">Dev</TableCell>
          </>
        )}
        rowActions={(e) => (
          <button type="button" className="edit">
            Edit {e.name}
          </button>
        )}
        tableFooter={
          <>
            <td>Total</td>
            <TableCell numeric>30</TableCell>
            <td />
          </>
        }
        tableFooterRows={
          <tr>
            <td>Bonus</td>
            <TableCell numeric>5</TableCell>
            <td />
          </tr>
        }
      />,
    );

    const wrapper = container.firstElementChild;
    expect(wrapper).toHaveClass('trazos-table-stacked', modeClass);
    expect(container.querySelector('table')).toHaveAttribute('role', 'table');
    expect(container.querySelector('thead')).toHaveAttribute('role', 'rowgroup');
    expect(container.querySelector('tbody')).toHaveAttribute('role', 'rowgroup');
    expect(container.querySelector('tfoot')).toHaveAttribute('role', 'rowgroup');
    expect(container.querySelector('th.trazos-sort-header')).toHaveAttribute('role', 'columnheader');

    const firstRow = container.querySelector('tbody tr.trazos-table-row');
    expect(firstRow).toHaveAttribute('role', 'row');
    const cells = firstRow?.querySelectorAll('td');
    expect(cells).toHaveLength(4);
    expect(cells?.[0]).toHaveAttribute('data-label', 'Name');
    expect(cells?.[0]).toHaveAttribute('role', 'cell');
    expect(cells?.[1]).toHaveAttribute('data-label', 'Salary');
    expect(cells?.[1]).toHaveClass('trazos-cell-numeric');
    expect(cells?.[2]).toHaveAttribute('data-label', 'Position');
    expect(cells?.[3]).toHaveClass('trazos-table-actions');
    expect(cells?.[3]).not.toHaveAttribute('data-label');

    const footerRows = container.querySelectorAll('tfoot.trazos-table-foot > tr');
    expect(footerRows).toHaveLength(2);
    for (const tr of footerRows) {
      expect(tr).toHaveAttribute('role', 'row');
    }
  });

  it('has no accessibility violations in stacked mode', async () => {
    const { container } = render(
      <DataTable
        stacked="always"
        ariaLabel="Employees"
        items={employees}
        tableHeader={
          <>
            <SortHeader field="name">Name</SortHeader>
            <SortHeader field="salary" numeric>
              Salary
            </SortHeader>
          </>
        }
        rowTemplate={(e) => (
          <>
            <td>{e.name}</td>
            <TableCell numeric>{e.salary}</TableCell>
          </>
        )}
        rowActions={(e) => <button type="button">Edit {e.name}</button>}
      />,
    );

    await expectNoA11yViolations(container);
  });

  it('respects colSpan on headers, td, and TableCell when deriving data-label', () => {
    const { container } = render(
      <DataTable
        stacked="always"
        items={['Ada', 'Grace']}
        tableHeader={
          <>
            <th colSpan={2}>Identity</th>
            <th>Amount</th>
          </>
        }
        rowTemplate={(name) =>
          name === 'Ada' ? (
            <>
              <td colSpan={2}>{name}</td>
              <TableCell numeric>100</TableCell>
            </>
          ) : (
            <>
              <TableCell colSpan={2}>{name}</TableCell>
              <td>200</td>
            </>
          )
        }
      />,
    );

    const rows = container.querySelectorAll('tbody tr.trazos-table-row');
    const adaCells = rows[0]?.querySelectorAll('td');
    expect(adaCells?.[0]).toHaveAttribute('data-label', 'Identity');
    expect(adaCells?.[1]).toHaveAttribute('data-label', 'Amount');

    const graceCells = rows[1]?.querySelectorAll('td');
    expect(graceCells?.[0]).toHaveAttribute('data-label', 'Identity');
    expect(graceCells?.[1]).toHaveAttribute('data-label', 'Amount');
  });

  it('marks sortable table heads with trazos-table-head-sortable and empty rows with trazos-table-row-empty', () => {
    const sortable = render(
      <DataTable
        items={people}
        tableHeader={
          <>
            <SortHeader field="name">Name</SortHeader>
            <th>Role</th>
          </>
        }
        rowTemplate={row}
      />,
    );
    expect(sortable.container.querySelector('thead')).toHaveClass('trazos-table-head', 'trazos-table-head-sortable');

    const plain = render(
      <DataTable
        items={[]}
        tableHeader={
          <>
            <th>Name</th>
            <th>Role</th>
          </>
        }
        rowTemplate={row}
      />,
    );
    expect(plain.container.querySelector('thead')).toHaveClass('trazos-table-head');
    expect(plain.container.querySelector('thead')).not.toHaveClass('trazos-table-head-sortable');
    expect(plain.container.querySelector('tbody tr')).toHaveClass('trazos-table-row-empty');
  });

  describe('groups', () => {
    const entries = [['15', 'A'], ['15', 'B'], ['16', 'C'], ['15', 'D']] as const;
    const texts = (container: HTMLElement) =>
      Array.from(container.querySelectorAll('tbody tr'), (row) => row.textContent);

    it('puts a header before each run of equal keys, in the given order', () => {
      const { container } = render(
        <DataTable items={entries} rowTemplate={(e) => <td>{e[1]}</td>} groupBy={(e) => e[0]} />,
      );
      expect(texts(container)).toEqual(['15', 'A', 'B', '16', 'C', '15', 'D']);
      expect(container.querySelector('.trazos-table-group th')).toHaveAttribute('scope', 'colgroup');
    });

    it('gives the template the key and the rows of the group', () => {
      const { container } = render(
        <DataTable
          items={entries}
          stacked="always"
          rowTemplate={(e) => <td>{e[1]}</td>}
          groupBy={(e) => e[0]}
          groupHeaderTemplate={(g) => `Day ${String(g.key)} (${String(g.items.length)})`}
        />,
      );
      expect(Array.from(container.querySelectorAll('.trazos-table-group'), (r) => r.textContent)).toEqual([
        'Day 15 (2)', 'Day 16 (1)', 'Day 15 (1)',
      ]);
      expect(container.querySelector('.trazos-table-group th')).toHaveAttribute('role', 'rowheader');
    });
  });
});

describe('DataTable cards', () => {
  const cardRow = (p: Person) => (
    <>
      <TableCell hideWhenStacked>{p.id}</TableCell>
      <TableCell stackedTitle>{p.name}</TableCell>
    </>
  );

  it('takes the stacked mode of the TrazosOptionsProvider', () => {
    const { container } = render(
      <TrazosOptionsProvider tableStacked="auto">
        <DataTable items={people} tableHeader={header} rowTemplate={row} />
      </TrazosOptionsProvider>,
    );
    expect(container.firstElementChild).toHaveClass('trazos-table-stacked-auto');
    expect(screen.getAllByRole('row')[1]?.querySelector('td')).toHaveAttribute('data-label', 'Id');
  });

  it('lets a table set its own stacked mode over the provider', () => {
    const { container } = render(
      <TrazosOptionsProvider tableStacked="auto">
        <DataTable stacked="never" items={people} tableHeader={header} rowTemplate={row} />
      </TrazosOptionsProvider>,
    );
    expect(container.firstElementChild).not.toHaveClass('trazos-table-stacked');
  });

  it('keeps tables as tables without a provider', () => {
    const { container } = render(<DataTable items={people} tableHeader={header} rowTemplate={row} />);
    expect(container.firstElementChild).not.toHaveClass('trazos-table-stacked');
  });

  it('draws the frame of an auto table on an inner element, which the container query can take away', () => {
    const { container } = render(<DataTable stacked="auto" items={people} tableHeader={header} rowTemplate={row} />);
    const frame = container.firstElementChild?.firstElementChild;
    expect(frame).toHaveClass('trazos-table-frame');
    expect(frame?.firstElementChild).toHaveClass('trazos-table-container');
  });

  it.each(['never', 'always', 'below-breakpoint'] as const)('has no inner frame when stacked="%s"', (mode) => {
    const { container } = render(<DataTable stacked={mode} items={people} tableHeader={header} rowTemplate={row} />);
    expect(container.querySelector('.trazos-table-frame')).toBeNull();
    expect(container.firstElementChild?.firstElementChild).toHaveClass('trazos-table-container');
  });

  it('marks the title cell and the cells the card leaves out', () => {
    render(<DataTable stacked="auto" items={people} tableHeader={header} rowTemplate={cardRow} />);
    const cells = within(screen.getAllByRole('row')[1] as HTMLElement).getAllByRole('cell');
    expect(cells[0]).toHaveClass('trazos-table-cell-hide-stacked');
    expect(cells[1]).toHaveClass('trazos-table-cell-title');
    expect(cells[1]).toHaveAttribute('data-label', 'Name');
  });

  it('has no accessibility violations as cards', async () => {
    const { container } = render(
      <DataTable stacked="always" items={people} tableHeader={header} rowTemplate={cardRow} ariaLabel="People" />,
    );
    await expectNoA11yViolations(container);
  });
});
