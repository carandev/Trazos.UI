import { describe, expect, it } from 'vitest';
import linkListCss from './LinkList.css?raw';

/** Declarations of the first rule whose selector is exactly the given one. */
function rule(css: string, selector: string): string {
  const escaped = selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  const match = css.match(new RegExp(`^[ \\t]*${escaped}[ \\t]*\\{([^}]*)\\}`, 'm'));
  if (match == null) throw new Error(`rule not found: ${selector}`);
  return match[1] ?? "";
}

/** Body of the first `@media <condition>` block, with its nested rules. */
function media(css: string, condition: string): string {
  const start = css.indexOf(`@media ${condition} {`);
  if (start < 0) throw new Error(`media query not found: ${condition}`);
  let depth = 0;
  for (let i = css.indexOf('{', start); i < css.length; i++) {
    if (css[i] === '{') depth++;
    else if (css[i] === '}') {
      depth--;
      if (depth === 0) return css.slice(start, i + 1);
    }
  }
  throw new Error(`unterminated media query: ${condition}`);
}

describe('LinkList stylesheet', () => {
  it('keeps the meta on the title line above the small breakpoint', () => {
    expect(rule(linkListCss, '.trazos-link-list-meta')).toContain('flex-shrink: 0');
  });

  it('stacks the meta under the title below the small breakpoint', () => {
    const mobile = media(linkListCss, '(max-width: 640px)');
    expect(rule(mobile, '.trazos-link-list-link')).toContain('flex-wrap: wrap');
    expect(rule(mobile, '.trazos-link-list-name')).toContain('white-space: normal');
    const meta = rule(mobile, '.trazos-link-list-meta');
    expect(meta).toContain('flex: 1 1 100%');
    expect(meta).toContain('white-space: normal');
    expect(meta).not.toContain('flex-shrink: 0');
  });

  it('keeps the arrow on the title line when the meta moves down', () => {
    expect(rule(media(linkListCss, '(max-width: 640px)'), '.trazos-link-list-icon')).toContain('order: 1');
  });

  it('uses the small breakpoint of the library', () => {
    expect(linkListCss).toContain('@media (max-width: 640px)');
  });
});
