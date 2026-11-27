import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { AutocompleteSelect } from '../components/Autocomplete';
import { NumberInput } from '../components/NumberInput';
import { Pagination } from '../components/Pagination';
import { localizationDefault, localizationEn, localizationEs } from './TrazosLocalization';
import type { TrazosLocalization } from './TrazosLocalization';
import { TrazosLocalizationProvider } from './TrazosLocalizationProvider';
// The Blazor class is the source of truth for the key set of both stacks.
import blazorSource from '../../../../src/Trazos.UI/Localization/TrazosLocalization.cs?raw';

/** Property names of the Blazor class (`public string Foo { get; set; }`). */
function blazorPropertyNames(source: string): string[] {
  return [...source.matchAll(/^\s*public\s+[^\n]*?\b(\w+)\s*\{\s*get;\s*set;\s*\}/gm)].map((match) => match[1] ?? '');
}

/** `PaginationLabel` becomes `paginationLabel`, like the React key. */
function camelCase(name: string): string {
  return name.charAt(0).toLowerCase() + name.slice(1);
}

const localizationKeys = Object.keys(localizationDefault) as (keyof TrazosLocalization)[];

describe('TrazosLocalization', () => {
  it('keeps the shipped texts when no provider is used', () => {
    render(<Pagination totalCount={6} />);
    expect(screen.getByText('1–6 of 6')).toBeInTheDocument();
  });

  it('shows the texts of the provider', async () => {
    render(
      <TrazosLocalizationProvider localization={localizationEs}>
        <Pagination totalCount={6} />
        <AutocompleteSelect
          label="Employee"
          items={[]}
          itemText={(item: string) => item}
          valueSelector={(item: string) => item}
        />
        <NumberInput label="Amount" />
      </TrazosLocalizationProvider>,
    );

    expect(screen.getByText('1–6 de 6')).toBeInTheDocument();

    await userEvent.click(screen.getByRole('combobox', { name: 'Employee' }));
    expect(await screen.findByText('Sin resultados')).toBeInTheDocument();

    await userEvent.type(screen.getByLabelText('Amount'), 'abc');
    await userEvent.tab();
    expect(screen.getByRole('alert')).toHaveTextContent('Ingresa un número válido.');
  });

  it('lets an explicit prop win over the provider', () => {
    render(
      <TrazosLocalizationProvider localization={localizationEs}>
        <Pagination totalCount={6} summaryFormat="{0}–{1} / {2}" />
      </TrazosLocalizationProvider>,
    );
    expect(screen.getByText('1–6 / 6')).toBeInTheDocument();
  });

  it('replaces only the texts the app gives', () => {
    render(
      <TrazosLocalizationProvider localization={{ paginationSummaryFormat: '{0} to {1} of {2}' }}>
        <Pagination totalCount={6} />
      </TrazosLocalizationProvider>,
    );
    expect(screen.getByText('1 to 6 of 6')).toBeInTheDocument();
    expect(screen.getByRole('navigation')).toHaveAttribute('aria-label', 'Pagination');
  });

  it('has the same keys in the default and in both presets', () => {
    expect(Object.keys(localizationEn).sort()).toEqual([...localizationKeys].sort());
    expect(Object.keys(localizationEs).sort()).toEqual([...localizationKeys].sort());
  });

  it('has no empty text in the presets', () => {
    for (const key of localizationKeys) {
      expect(localizationEn[key].trim(), key).not.toBe('');
      expect(localizationEs[key].trim(), key).not.toBe('');
    }
  });

  it('has the same keys as the Blazor class', () => {
    // `Culture` is not a text: React carries the culture in the provider's `locale`.
    // `Currency` is not a text either: React carries it in the provider's `currency`.
    const blazorKeys = blazorPropertyNames(blazorSource)
      .filter((name) => name !== 'Culture' && name !== 'Currency')
      .map(camelCase);
    // `formErrorSummaryLabel` is React-only until the Blazor class gains it.
    const expected = new Set([...blazorKeys, 'formErrorSummaryLabel']);

    expect([...localizationKeys].sort()).toEqual([...expected].sort());
  });
});
