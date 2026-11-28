import { describe, expect, it } from 'vitest';
import tabsCss from './Tabs.css?raw';

/** Declarations of the first rule whose selector is exactly the given one. */
function rule(css: string, selector: string): string {
  const escaped = selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  const match = css.match(new RegExp(`^[ \\t]*${escaped}[ \\t]*\\{([^}]*)\\}`, 'm'));
  if (match == null) throw new Error(`rule not found: ${selector}`);
  return match[1] ?? "";
}

describe('Tabs stylesheet', () => {
  it('lets the tabs shrink inside a flex or grid parent', () => {
    const tabs = rule(tabsCss, '.trazos-tabs');
    expect(tabs).toContain('min-width: 0');
    expect(tabs).toContain('max-width: 100%');
  });

  it('lets the tab list shrink', () => {
    expect(rule(tabsCss, '.trazos-tabs-nav')).toContain('min-width: 0');
  });

  it('lets the panel shrink and breaks long words instead of running past the card', () => {
    const panel = rule(tabsCss, '.trazos-tabs-panel');
    expect(panel).toContain('min-width: 0');
    expect(panel).toContain('max-width: 100%');
    expect(panel).toContain('overflow-wrap: break-word');
    expect(panel).not.toContain('overflow-wrap: anywhere');
  });

  it('keeps the panel a full-width block', () => {
    expect(rule(tabsCss, '.trazos-tabs-panel')).toContain('width: 100%');
  });
});
