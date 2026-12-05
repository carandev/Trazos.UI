import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync, statSync } from 'node:fs';

const css = readFileSync(new URL('../tokens.css', import.meta.url), 'utf8');

function block(selector) {
  const start = css.indexOf(`${selector} {`);
  assert.notEqual(start, -1, `missing ${selector} block`);
  const end = css.indexOf('\n}', start);
  return css.slice(start, end);
}

function declaredTokens(source) {
  return new Set([...source.matchAll(/(--trazos-[a-z0-9-]+)\s*:/g)].map((m) => m[1]));
}

const light = declaredTokens(block(':root'));
const dark = declaredTokens(block('[data-theme="dark"]'));

test('declares every token family in the light theme', () => {
  for (const token of [
    '--trazos-font-display',
    '--trazos-font-hand',
    '--trazos-font-sans',
    '--trazos-radius-sketch',
    '--trazos-radius-sketch-card',
    '--trazos-radius-sketch-sm',
    '--trazos-radius-sketch-btn',
    '--trazos-surface',
    '--trazos-border',
    '--trazos-text',
    '--trazos-focus',
    '--trazos-shadow-sketch',
    '--trazos-shadow-soft',
    '--trazos-olive',
    '--trazos-wine',
    '--trazos-gold',
    '--trazos-lavender',
    '--trazos-sky',
    '--trazos-whatsapp',
  ]) {
    assert.ok(light.has(token), `${token} is not declared in :root`);
  }
});

test('the dark theme only redefines tokens that exist in the light theme', () => {
  const unknown = [...dark].filter((token) => !light.has(token));
  assert.deepEqual(unknown, []);
});

test('the dark theme redefines every color role except theme-independent ones', () => {
  const themeIndependent = new Set([
    '--trazos-font-display',
    '--trazos-font-hand',
    '--trazos-font-sans',
    '--trazos-radius-sketch',
    '--trazos-radius-sketch-card',
    '--trazos-radius-sketch-sm',
    '--trazos-radius-sketch-btn',
    '--trazos-whatsapp',
    '--trazos-whatsapp-hover',
    '--trazos-whatsapp-border',
    '--trazos-whatsapp-text',
  ]);
  const missing = [...light].filter((token) => !themeIndependent.has(token) && !dark.has(token));
  assert.deepEqual(missing, []);
});

function tokenValue(source, token) {
  const match = source.match(new RegExp(`${token}\\s*:\\s*([^;]+);`));
  assert.ok(match, `${token} is not declared`);
  return match[1].trim();
}

test('dark background tints are opaque, like the light ones', () => {
  // These tokens fill the background of whole components (toasts, cards,
  // badges, icon boxes). A translucent value lets whatever sits behind the
  // component show through, which only happens in dark mode.
  const backgroundTints = [...light].filter((token) =>
    /^--trazos-(olive|wine|gold|lavender|sky)-(soft|tint|tint-alt|tint-hover)$/.test(token)
    || token === '--trazos-cream-soft'
    || /^--trazos-lavender-card-(start|end)$/.test(token));
  assert.ok(backgroundTints.length === 16, 'expected the tint families to be found');

  const darkBlock = block('[data-theme="dark"]');
  const translucent = backgroundTints.filter((token) => {
    const value = tokenValue(darkBlock, token);
    return /rgba\(|hsla\(|transparent|\/\s*0?\.\d/.test(value);
  });
  assert.deepEqual(translucent, []);
});

const scrollbarTokens = [
  '--trazos-scrollbar-thumb',
  '--trazos-scrollbar-thumb-hover',
  '--trazos-scrollbar-track',
  '--trazos-scrollbar-width',
];

test('declares the scrollbar tokens in both themes', () => {
  for (const token of scrollbarTokens) {
    assert.ok(light.has(token), `${token} is not declared in :root`);
    assert.ok(dark.has(token), `${token} is not redefined in [data-theme="dark"]`);
  }
});

/** Relative luminance of a #RRGGBB color, as WCAG 2.x defines it. */
function relativeLuminance(color) {
  const hex = color.trim().replace('#', '');
  assert.equal(hex.length, 6, `expected a #RRGGBB color, got "${color}"`);
  const [r, g, b] = [0, 2, 4].map((offset) => {
    const channel = parseInt(hex.slice(offset, offset + 2), 16) / 255;
    return channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}

/** Contrast ratio between two #RRGGBB colors, from 1 to 21. */
function contrastRatio(a, b) {
  const [lighter, darker] = [relativeLuminance(a), relativeLuminance(b)].sort((x, y) => y - x);
  return (lighter + 0.05) / (darker + 0.05);
}

test('the scrollbar thumb keeps 3:1 against the track in both themes', () => {
  // WCAG 1.4.11 (non-text contrast): without it the thumb is invisible.
  for (const [name, source] of [
    ['light', block(':root')],
    ['dark', block('[data-theme="dark"]')],
  ]) {
    const thumb = tokenValue(source, '--trazos-scrollbar-thumb');
    const track = tokenValue(source, '--trazos-scrollbar-track');
    const ratio = contrastRatio(thumb, track);
    assert.ok(
      ratio >= 3,
      `${name}: thumb ${thumb} on track ${track} is ${ratio.toFixed(2)}:1, below the 3:1 minimum`,
    );
  }
});

test('the scrollbar thumb keeps 3:1 against the track when hovered', () => {
  for (const [name, source] of [
    ['light', block(':root')],
    ['dark', block('[data-theme="dark"]')],
  ]) {
    const hover = tokenValue(source, '--trazos-scrollbar-thumb-hover');
    const track = tokenValue(source, '--trazos-scrollbar-track');
    const ratio = contrastRatio(hover, track);
    assert.ok(
      ratio >= 3,
      `${name}: hovered thumb ${hover} on track ${track} is ${ratio.toFixed(2)}:1, below the 3:1 minimum`,
    );
  }
});

test('printing always uses the light tokens', () => {
  // Dark text on white paper: a dark theme must not reach the printer.
  assert.match(css, /@media not print\s*{\s*\[data-theme="dark"\]\s*{/);
});

test('utilities ship print helpers', () => {
  const utilities = readFileSync(new URL('../utilities.css', import.meta.url), 'utf8');
  assert.match(utilities, /\.trazos-print-only\s*{\s*display:\s*none/);
  const print = utilities.slice(utilities.indexOf('@media print'));
  assert.ok(print.length > 0, 'missing @media print block');
  for (const rule of ['.trazos-no-print', '.trazos-print-only', '.trazos-print-break-before', '.trazos-print-avoid-break']) {
    assert.ok(print.includes(rule), `${rule} is missing from the print block`);
  }
});

test('--trazos-font-ui is an opt-in override, never declared by default', () => {
  assert.ok(!light.has('--trazos-font-ui'), '--trazos-font-ui must not be declared in :root');
  assert.ok(!dark.has('--trazos-font-ui'), '--trazos-font-ui must not be declared in the dark theme');
});

test('bundles self-hosted Plus Jakarta Sans latin woff2 and @font-face rule', () => {
  const fontFaceMatch = css.match(/@font-face\s*{[^}]*}/);
  assert.ok(fontFaceMatch, 'tokens.css must declare @font-face');
  const rule = fontFaceMatch[0];
  assert.match(rule, /font-family:\s*'Plus Jakarta Sans'/);
  assert.match(rule, /font-style:\s*normal/);
  assert.match(rule, /font-weight:\s*400 800/);
  assert.match(rule, /font-display:\s*swap/);
  assert.match(rule, /src:\s*url\(['"]?\.\/fonts\/plus-jakarta-sans-latin\.woff2['"]?\)\s*format\(['"]woff2['"]\)/);
  assert.match(rule, /unicode-range:\s*U\+0000-00FF/);

  const fontFile = new URL('../fonts/plus-jakarta-sans-latin.woff2', import.meta.url);
  const licenseFile = new URL('../fonts/OFL.txt', import.meta.url);
  assert.ok(existsSync(fontFile), 'missing packages/tokens/fonts/plus-jakarta-sans-latin.woff2');
  assert.ok(statSync(fontFile).size > 0, 'font file must not be empty');
  assert.ok(existsSync(licenseFile), 'missing packages/tokens/fonts/OFL.txt');
  assert.match(readFileSync(licenseFile, 'utf8'), /SIL OPEN FONT LICENSE/);
});
