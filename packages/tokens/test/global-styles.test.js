import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const utilities = readFileSync(new URL('../utilities.css', import.meta.url), 'utf8');
const blazorShell = readFileSync(
  new URL('../../../src/Trazos.UI/Layout/AppShell.razor.css', import.meta.url),
  'utf8',
);
const reactShell = readFileSync(
  new URL('../../../packages/react/src/components/AppShell/AppShell.css', import.meta.url),
  'utf8',
);

/**
 * Minimal CSS reader: returns every style rule with its selector, its
 * declarations and the at-rules that wrap it (@supports, @media, ...).
 */
function collectRules(css, context = []) {
  // Comments are dropped first: a comment in front of an at-rule would hide
  // its "@" and the block would be read as a plain selector.
  const source = css.replace(/\/\*[\s\S]*?\*\//g, '');
  const rules = [];
  let i = 0;
  while (i < source.length) {
    const open = source.indexOf('{', i);
    if (open === -1) break;
    const selector = source.slice(i, open).trim();
    let depth = 1;
    let j = open + 1;
    while (j < source.length && depth > 0) {
      if (source[j] === '{') depth += 1;
      else if (source[j] === '}') depth -= 1;
      j += 1;
    }
    const body = source.slice(open + 1, j - 1);
    if (selector.startsWith('@')) {
      rules.push(...collectRules(body, [...context, selector]));
    } else {
      rules.push({ selector, body, context });
    }
    i = j;
  }
  return rules;
}

const rules = collectRules(utilities);

function rulesDeclaring(property) {
  return rules.filter((rule) => new RegExp(`(^|;|\\s)${property}\\s*:`, 'm').test(rule.body));
}

test('the scrollbars are styled globally, under the theme attribute', () => {
  const colorRules = rulesDeclaring('scrollbar-color');
  assert.ok(colorRules.length > 0, 'no rule declares scrollbar-color');
  for (const rule of colorRules) {
    assert.match(rule.selector, /\[data-theme\]/, `"${rule.selector}" is not scoped under [data-theme]`);
    assert.match(rule.body, /var\(--trazos-scrollbar-thumb\)/);
    assert.match(rule.body, /var\(--trazos-scrollbar-track\)/);
  }
});

test('the global scrollbar rule has zero specificity, so app rules always win', () => {
  for (const rule of rulesDeclaring('scrollbar-color')) {
    assert.equal(rule.selector.trim(), ':where([data-theme])', `"${rule.selector}" can override app scrollbar rules`);
  }
});

test('the scrollbar width is never forced, so app and platform widths are kept', () => {
  assert.deepEqual(rulesDeclaring('scrollbar-width'), []);
});

test('the styles never force a scrollbar gutter with overflow: scroll', () => {
  // `overflow: scroll` reserves the gutter in every browser and would take the
  // overlay scrollbars of the platform away.
  assert.doesNotMatch(utilities, /overflow(-[xy])?\s*:\s*scroll/);
});

test('the webkit scrollbar rules only apply where the standard properties are missing', () => {
  const webkitRules = rules.filter((rule) => rule.selector.includes('::-webkit-scrollbar'));
  assert.ok(webkitRules.length > 0, 'no ::-webkit-scrollbar rules');

  for (const rule of webkitRules) {
    assert.ok(
      rule.context.some((at) => /@supports\s+not\s+\(scrollbar-color\s*:\s*auto\)/.test(at)),
      `"${rule.selector}" is not guarded by @supports not (scrollbar-color: auto)`,
    );
  }

  const thumb = webkitRules.find((rule) => rule.selector.includes('::-webkit-scrollbar-thumb'));
  assert.ok(thumb, 'no ::-webkit-scrollbar-thumb rule');
  assert.match(thumb.body, /var\(--trazos-scrollbar-thumb\)/);
  assert.match(thumb.body, /border-radius/, 'the webkit thumb is not rounded');

  const hover = webkitRules.find((rule) =>
    rule.selector.includes('::-webkit-scrollbar-thumb:hover'),
  );
  assert.ok(hover, 'no ::-webkit-scrollbar-thumb:hover rule');
  assert.match(hover.body, /var\(--trazos-scrollbar-thumb-hover\)/);
});

test('the AppShell sidebar and its content share one opt-in font token that inherits by default', () => {
  for (const [name, css] of [
    ['Blazor', blazorShell],
    ['React', reactShell],
  ]) {
    const declarations = [...css.matchAll(/font-family:\s*([^;]+);/g)].map((match) => match[1].trim());
    assert.ok(declarations.length > 0, `${name} AppShell does not declare a font family`);
    for (const value of declarations) {
      assert.match(
        value,
        /^var\(--trazos-font-ui,\s*inherit\)$/,
        `${name} AppShell uses "${value}" instead of --trazos-font-ui`,
      );
    }
  }
});

test('applies the UI/sans font to body at zero specificity so app rules win', () => {
  const bodyRules = rulesDeclaring('font-family').filter(
    (rule) => rule.selector.includes('body') && !rule.context.some((at) => /@supports\s+not\s+\(inset:\s*0\)/.test(at)),
  );
  assert.ok(bodyRules.length > 0, 'no rule sets font-family on body');
  for (const rule of bodyRules) {
    assert.equal(rule.selector.trim(), ':where(body)', `"${rule.selector}" can override app body font rules`);
    assert.match(rule.body, /font-family:\s*var\(--trazos-font-ui,\s*var\(--trazos-font-sans\)\)/);
  }
});

test('provides a body font fallback for Safari < 14.1 guarded by @supports not (inset: 0)', () => {
  const fallbackRules = rulesDeclaring('font-family').filter(
    (rule) =>
      rule.selector.trim() === 'body' &&
      rule.context.some((at) => /@supports\s+not\s+\(inset:\s*0\)/.test(at)),
  );
  assert.equal(fallbackRules.length, 1, 'expected one @supports not (inset: 0) body font fallback');
  assert.match(fallbackRules[0].body, /font-family:\s*var\(--trazos-font-ui,\s*var\(--trazos-font-sans\)\)/);
});
