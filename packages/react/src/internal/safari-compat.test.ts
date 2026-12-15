import { describe, expect, it } from 'vitest';
import postcss from 'postcss';
import postcssSafariFlexGap from '../../scripts/postcss-safari-flex-gap.mjs';
import { checkCssCompat, checkJsCompat } from '../../scripts/check-safari-compat.mjs';

async function transform(css: string): Promise<string> {
  const result = await postcss([postcssSafariFlexGap()]).process(css, { from: undefined });
  return result.css;
}

describe('postcssSafariFlexGap', () => {
  it('emits @supports not (inset: 0) margin-left for display: flex with gap', async () => {
    const out = await transform('.trazos-row { display: flex; gap: 1rem; }');
    expect(out).toContain('@supports not (inset: 0)');
    expect(out).toContain('.trazos-row > * + *');
    expect(out).toContain('margin-left: 1rem');
  });

  it('emits margin-top for flex-direction: column and respects reverse directions', async () => {
    const col = await transform('.col { display: inline-flex; flex-direction: column; gap: 0.5rem; }');
    expect(col).toContain('.col > * + *');
    expect(col).toContain('margin-top: 0.5rem');

    const rowRev = await transform('.rr { display: flex; flex-direction: row-reverse; gap: 0.5rem; }');
    expect(rowRev).toContain('margin-right: 0.5rem');

    const colRev = await transform('.cr { display: flex; flex-direction: column-reverse; gap: 0.5rem; }');
    expect(colRev).toContain('margin-bottom: 0.5rem');
  });

  it('handles 2-value gap shorthand and row-gap / column-gap', async () => {
    const rowTwo = await transform('.r2 { display: flex; gap: 0.25rem 0.75rem; }');
    expect(rowTwo).toContain('margin-left: 0.75rem');

    const colTwo = await transform('.c2 { display: flex; flex-direction: column; gap: 0.25rem 0.75rem; }');
    expect(colTwo).toContain('margin-top: 0.25rem');

    const colGap = await transform('.cg { display: flex; column-gap: 0.5rem; }');
    expect(colGap).toContain('margin-left: 0.5rem');
  });

  it('expands comma-separated selectors and skips pseudo-elements', async () => {
    const out = await transform('.a, .b, .c::after { display: flex; gap: 0.5rem; }');
    expect(out).toContain('.a > * + *');
    expect(out).toContain('.b > * + *');
    expect(out).not.toContain('::after > * + *');
  });

  it('emits margin-left: 0; margin-top: 0; for gap: 0 modifier overrides without display: grid', async () => {
    const out = await transform(`
      .trazos-btn { display: inline-flex; gap: 0.5rem; }
      .trazos-icon-btn { gap: 0; }
    `);
    expect(out).toContain('.trazos-icon-btn > * + *');
    expect(out).toContain('margin-left: 0');
    expect(out).toContain('margin-top: 0');
  });

  it('does not touch display: grid or rules already inside @supports not (inset: 0)', async () => {
    const grid = await transform('.g { display: grid; gap: 1rem; }');
    expect(grid).not.toContain('@supports not (inset: 0)');

    const already = await transform(`
      @supports not (inset: 0) {
        .a { display: flex; gap: 1rem; }
      }
    `);
    expect(already.match(/@supports not \(inset: 0\)/g)?.length).toBe(1);
  });

  it('handles @media flex-direction switches by resetting previous axis and applying active gap', async () => {
    const out = await transform(`
      .nav { display: flex; gap: 0.75rem; }
      @media (max-width: 760px) {
        .nav { flex-direction: column; }
      }
    `);
    expect(out).toContain('@media (max-width: 760px)');
    expect(out).toContain('margin-left: 0');
    expect(out).toContain('margin-top: 0.75rem');
  });
});

describe('check-safari-compat negative cases', () => {
  it('flags unguarded color-mix() on custom properties and standard properties without fallback', () => {
    expect(checkCssCompat(':root { --x: color-mix(in srgb, #000 50%, #fff); }', 'tokens.css')).not.toEqual([]);
    expect(checkCssCompat('.a { color: color-mix(in srgb, #000 50%, #fff); }', 'styles.css')).not.toEqual([]);
    expect(
      checkCssCompat('.a { color: #000; color: color-mix(in srgb, #000 50%, #fff); }', 'styles.css'),
    ).toEqual([]);
    expect(
      checkCssCompat('@supports (color: color-mix(in srgb, #000, #fff)) { :root { --x: color-mix(in srgb, #000 50%, #fff); } }', 'tokens.css'),
    ).toEqual([]);
  });

  it('flags unguarded :has(), @container, dvh, logical shorthands, :where(), and flex gap', () => {
    expect(checkCssCompat('.a:has(.b) { color: red; }', 'styles.css')).not.toEqual([]);
    expect(checkCssCompat('@container (max-width: 500px) { .a { color: red; } }', 'styles.css')).not.toEqual([]);
    expect(checkCssCompat('.a { min-height: 100dvh; }', 'styles.css')).not.toEqual([]);
    expect(checkCssCompat('.a { min-height: 100vh; min-height: 100dvh; }', 'styles.css')).toEqual([]);
    expect(checkCssCompat('.a { inset: 0; }', 'styles.css')).not.toEqual([]);
    expect(checkCssCompat('.a { padding-inline: 1rem; }', 'styles.css')).not.toEqual([]);
    expect(checkCssCompat('.a { margin-inline: auto; }', 'styles.css')).not.toEqual([]);
    expect(checkCssCompat(':where(.a) { color: red; }', 'styles.css')).not.toEqual([]);
    expect(checkCssCompat('.a { display: flex; gap: 1rem; }', 'styles.css')).not.toEqual([]);
  });

  it('flags unlowered ?. and ?? in JS outside strings and comments', () => {
    expect(checkJsCompat('const x = a?.b;', 'index.js')).not.toEqual([]);
    expect(checkJsCompat('const x = a ?? b;', 'index.js')).not.toEqual([]);
    expect(checkJsCompat('const s = "a?.b ?? c"; // a?.b ?? c', 'index.js')).toEqual([]);
  });
});
