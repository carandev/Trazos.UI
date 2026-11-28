import { render } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { SelectInput, TextArea, TextInput } from './index';

describe('keepCase labels', () => {
  it('keeps labels uppercase by default', () => {
    const { container } = render(<TextInput label="Nombre" />);
    expect(container.querySelector('label')).toHaveClass('trazos-input-label');
    expect(container.querySelector('label')).not.toHaveClass('trazos-input-label-keep-case');
  });

  it('keeps the label as written with keepCase', () => {
    const { container } = render(<TextInput label="Juan Pérez · $ 1.750.905" keepCase />);
    expect(container.querySelector('label.trazos-input-label')).toHaveClass('trazos-input-label-keep-case');
  });

  it('works on select and text area', () => {
    const select = render(<SelectInput label="Empresa" options={[]} keepCase />);
    const area = render(<TextArea label="Notas" keepCase />);
    expect(select.container.querySelector('label.trazos-input-label')).toHaveClass('trazos-input-label-keep-case');
    expect(area.container.querySelector('label.trazos-input-label')).toHaveClass('trazos-input-label-keep-case');
  });
});
