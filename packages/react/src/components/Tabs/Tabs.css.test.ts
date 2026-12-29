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

  it('keeps one row that scrolls sideways with overflow scroll', () => {
    const nav = rule(tabsCss, '.trazos-tabs-scroll > .trazos-tabs-nav');
    expect(nav).toContain('flex-wrap: nowrap');
    expect(nav).toContain('overflow-x: auto');
    expect(nav).toContain('overflow-y: hidden');
    const button = rule(tabsCss, '.trazos-tabs-scroll > .trazos-tabs-nav > .trazos-tab-btn');
    expect(button).toContain('flex: 0 0 auto');
    // The bold active tab must reach its width at once, before the row is scrolled to it.
    expect(button).toContain('transition-property: color, background-color, border-color, box-shadow');
  });

  it('draws the line under scrolling tabs inside the row, so the active line is not clipped', () => {
    const underline = rule(tabsCss, '.trazos-tabs-scroll.trazos-tabs-underline > .trazos-tabs-nav');
    expect(underline).toContain('border-bottom: none');
    expect(underline).toContain('box-shadow: inset 0 -2px 0 var(--trazos-border)');
    const contained = rule(tabsCss, '.trazos-tabs-scroll.trazos-tabs-contained > .trazos-tabs-nav');
    expect(contained).toContain('box-shadow: inset 0 -1px 0 var(--trazos-border)');
    expect(tabsCss).toMatch(/\.trazos-tabs-scroll\.trazos-tabs-contained > \.trazos-tabs-nav > \.trazos-tab-btn \{\s*margin-bottom: 0;/);
  });

  it('keeps the wrapping row by default', () => {
    expect(rule(tabsCss, '.trazos-tabs-nav')).toContain('flex-wrap: wrap');
  });
});
