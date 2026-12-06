import { describe, expect, it } from 'vitest';
import dataTableCss from './DataTable.css?raw';

/** Declarations of the first rule whose selector is exactly the given one. */
function rule(css: string, selector: string): string {
  const escaped = selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  const match = css.match(new RegExp(`^[ \\t]*${escaped}[ \\t]*\\{([^}]*)\\}`, 'm'));
  if (match == null) throw new Error(`rule not found: ${selector}`);
  return match[1] ?? "";
}

describe('DataTable stylesheet', () => {
  it('lets the frame shrink inside a flex or grid parent', () => {
    const wrapper = rule(dataTableCss, '.trazos-table-wrapper');
    expect(wrapper).toContain('min-width: 0');
    expect(wrapper).toContain('max-width: 100%');
    expect(wrapper).toContain('box-sizing: border-box');
  });

  it('keeps the sketch frame clipped to its border', () => {
    expect(rule(dataTableCss, '.trazos-table-wrapper')).toContain('overflow: hidden');
  });

  it('lets the scroll container shrink so a wide table scrolls instead of being clipped', () => {
    const container = rule(dataTableCss, '.trazos-table-container');
    expect(container).toContain('min-width: 0');
    expect(container).toContain('max-width: 100%');
    expect(container).toContain('overflow-x: auto');
  });

  it('keeps the actions column on one line', () => {
    expect(rule(dataTableCss, '.trazos-table-body .trazos-table-actions')).toContain('white-space: nowrap');
  });

  it('configures container queries and data-label rendering for stacked mode', () => {
    const auto = rule(dataTableCss, '.trazos-table-wrapper.trazos-table-stacked-auto');
    expect(auto).toContain('container-type: inline-size');
    expect(dataTableCss).toContain('@container');
    expect(dataTableCss).toContain('@media');
    expect(dataTableCss).toContain('attr(data-label)');
  });

  it('provides Safari 12-15 fallbacks for :has() and @container', () => {
    expect(dataTableCss).not.toContain(':has(');
    expect(dataTableCss).toContain('.trazos-table-head.trazos-table-head-sortable');
    expect(dataTableCss).toContain('.trazos-table-body .trazos-table-row-empty');
    expect(dataTableCss).toMatch(/@supports not \(container-type: inline-size\)\s*\{\s*@media \(max-width: 35rem\)/);
  });
});
