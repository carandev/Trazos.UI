import { readdirSync, readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import postcss from 'postcss';

const LOGICAL_SHORTHANDS = new Set([
  'inset',
  'padding-inline',
  'margin-inline',
  'inset-inline',
  'inset-block',
]);

function splitSelectors(selectorStr) {
  const parts = [];
  let current = '';
  let parenDepth = 0;
  let bracketDepth = 0;
  for (let i = 0; i < selectorStr.length; i += 1) {
    const ch = selectorStr[i];
    if (ch === '(') parenDepth += 1;
    else if (ch === ')') parenDepth = Math.max(0, parenDepth - 1);
    else if (ch === '[') bracketDepth += 1;
    else if (ch === ']') bracketDepth = Math.max(0, bracketDepth - 1);
    if (ch === ',' && parenDepth === 0 && bracketDepth === 0) {
      const trimmed = current.trim();
      if (trimmed) parts.push(trimmed);
      current = '';
    } else {
      current += ch;
    }
  }
  const trimmed = current.trim();
  if (trimmed) parts.push(trimmed);
  return parts;
}

function getSupportsAncestors(node) {
  const list = [];
  let curr = node.parent;
  while (curr) {
    if (curr.type === 'atrule' && curr.name.toLowerCase() === 'supports') {
      list.push(curr.params.replace(/\s+/g, ' ').trim());
    }
    curr = curr.parent;
  }
  return list;
}

function isInsideSupports(node, predicate) {
  return getSupportsAncestors(node).some(predicate);
}

function isZeroValue(val) {
  return /^0+(?:\.0+)?(?:[a-z%]+)?(?:\s+0+(?:\.0+)?(?:[a-z%]+)?)*$/i.test(val.trim());
}

export function checkCssCompat(css, filename = 'styles.css') {
  const errors = [];
  const root = postcss.parse(css, { from: filename });

  let hasContainerFallback = false;
  let hasWhereFallback = false;
  const flexFallbackSelectors = new Set();

  root.walkAtRules((atRule) => {
    const name = atRule.name.toLowerCase();
    const params = atRule.params.replace(/\s+/g, ' ').trim();
    if (name === 'supports') {
      if (/not\s*\(\s*container-type\s*:\s*inline-size\s*\)/i.test(params)) {
        hasContainerFallback = true;
      }
      if (/not\s*\(/i.test(params)) {
        hasWhereFallback = true;
      }
      if (/not\s*\(\s*inset\s*:\s*0\s*\)/i.test(params)) {
        atRule.walkRules((r) => {
          for (const sel of splitSelectors(r.selector)) {
            flexFallbackSelectors.add(sel.replace(/\s+/g, ' '));
          }
        });
      }
    }
  });

  let hasContainerRule = false;
  let hasWhereRule = false;

  root.walkRules((rule) => {
    // 2. :has() outside @supports selector(:has(*))
    if (rule.selector.includes(':has(')) {
      if (!isInsideSupports(rule, (p) => /selector\s*\(\s*:has\(/i.test(p))) {
        errors.push(`${filename}:${rule.source?.start?.line ?? '?'}: unguarded :has() selector "${rule.selector}"`);
      }
    }

    // 6. :where() tracking
    if (rule.selector.includes(':where(')) {
      hasWhereRule = true;
    }

    const decls = [];
    rule.each((n) => {
      if (n.type === 'decl') decls.push(n);
    });

    for (let i = 0; i < decls.length; i += 1) {
      const decl = decls[i];
      const prop = decl.prop.toLowerCase();
      const val = decl.value;

      // 1. color-mix()
      if (val.includes('color-mix(')) {
        if (prop.startsWith('--')) {
          if (!isInsideSupports(rule, (p) => p.includes('color-mix('))) {
            errors.push(`${filename}:${decl.source?.start?.line ?? '?'}: unguarded color-mix() on custom property ${prop}`);
          }
        } else {
          const inSupports = isInsideSupports(rule, (p) => p.includes('color-mix('));
          const hasPrecedingFallback = decls
            .slice(0, i)
            .some((prev) => prev.prop.toLowerCase() === prop && !prev.value.includes('color-mix('));
          if (!inSupports && !hasPrecedingFallback) {
            errors.push(`${filename}:${decl.source?.start?.line ?? '?'}: color-mix() on ${prop} without preceding fallback or @supports`);
          }
        }
      }

      // 4. dvh / svh / lvh without vh fallback
      if (/\b\d+(?:\.\d+)?(?:dvh|svh|lvh)\b/i.test(val)) {
        const hasVhFallback = decls
          .slice(0, i)
          .some((prev) => prev.prop.toLowerCase() === prop && /\b\d+(?:\.\d+)?vh\b/i.test(prev.value));
        if (!hasVhFallback) {
          errors.push(`${filename}:${decl.source?.start?.line ?? '?'}: ${prop}: ${val} lacks preceding vh fallback`);
        }
      }

      // 5. inset, padding-inline, margin-inline, inset-inline, inset-block outside @supports
      if (LOGICAL_SHORTHANDS.has(prop)) {
        if (!isInsideSupports(rule, () => true)) {
          errors.push(`${filename}:${decl.source?.start?.line ?? '?'}: unguarded ${prop} shorthand`);
        }
      }
    }

    // 7. display: flex | inline-flex with non-zero gap lacking @supports not (inset: 0) fallback
    if (!isInsideSupports(rule, (p) => /not\s*\(\s*inset\s*:\s*0\s*\)/i.test(p))) {
      const displayDecl = decls.find((d) => d.prop.toLowerCase() === 'display');
      const displayVal = displayDecl?.value.trim().toLowerCase();
      if (displayVal === 'flex' || displayVal === 'inline-flex') {
        const gapDecl = decls.find((d) => {
          const p = d.prop.toLowerCase();
          return (p === 'gap' || p === 'row-gap' || p === 'column-gap') && !isZeroValue(d.value);
        });
        if (gapDecl) {
          const missing = splitSelectors(rule.selector)
            .filter((s) => !/::[a-zA-Z-]+(?:\([^)]*\))?$/.test(s))
            .filter((s) => !flexFallbackSelectors.has(`${s} > * + *`.replace(/\s+/g, ' ')));
          if (missing.length > 0) {
            errors.push(
              `${filename}:${rule.source?.start?.line ?? '?'}: flex container (${missing.join(', ')}) has ${gapDecl.prop}: ${gapDecl.value} without @supports not (inset: 0) fallback`,
            );
          }
        }
      }
    }
  });

  root.walkAtRules('container', () => {
    hasContainerRule = true;
  });

  if (hasContainerRule && !hasContainerFallback) {
    errors.push(`${filename}: @container rule found without @supports not (container-type: inline-size) fallback`);
  }

  if (hasWhereRule && !hasWhereFallback) {
    errors.push(`${filename}: :where() rule found without @supports not (...) fallback`);
  }

  return errors;
}

export function checkJsCompat(js, filename = 'index.js') {
  const errors = [];
  let i = 0;
  let line = 1;
  const n = js.length;

  while (i < n) {
    const ch = js[i];
    const next = js[i + 1];

    if (ch === '\n') {
      line += 1;
      i += 1;
      continue;
    }

    // Line comment
    if (ch === '/' && next === '/') {
      i += 2;
      while (i < n && js[i] !== '\n') i += 1;
      continue;
    }

    // Block comment
    if (ch === '/' && next === '*') {
      i += 2;
      while (i < n && !(js[i] === '*' && js[i + 1] === '/')) {
        if (js[i] === '\n') line += 1;
        i += 1;
      }
      i += 2;
      continue;
    }

    // Single or double quoted string
    if (ch === '\'' || ch === '"') {
      const quote = ch;
      i += 1;
      while (i < n && js[i] !== quote) {
        if (js[i] === '\\') i += 2;
        else {
          if (js[i] === '\n') line += 1;
          i += 1;
        }
      }
      i += 1;
      continue;
    }

    // Template literal (skip literal text; note ${...} could contain code, scan it simply)
    if (ch === '`') {
      i += 1;
      while (i < n && js[i] !== '`') {
        if (js[i] === '\\') {
          i += 2;
        } else if (js[i] === '$' && js[i + 1] === '{') {
          // Scan inside ${ ... } up to matching }
          i += 2;
          let depth = 1;
          while (i < n && depth > 0) {
            if (js[i] === '{') depth += 1;
            else if (js[i] === '}') depth -= 1;
            else if (js[i] === '?' && js[i + 1] === '.' && !/[0-9]/.test(js[i + 2] ?? '')) {
              errors.push(`${filename}:${line}: unlowered optional chaining (?.)`);
            } else if (js[i] === '?' && js[i + 1] === '?') {
              errors.push(`${filename}:${line}: unlowered nullish coalescing (??)`);
            }
            if (js[i] === '\n') line += 1;
            i += 1;
          }
        } else {
          if (js[i] === '\n') line += 1;
          i += 1;
        }
      }
      i += 1;
      continue;
    }

    if (ch === '?' && next === '.' && !/[0-9]/.test(js[i + 2] ?? '')) {
      errors.push(`${filename}:${line}: unlowered optional chaining (?.)`);
      i += 2;
      continue;
    }

    if (ch === '?' && next === '?') {
      errors.push(`${filename}:${line}: unlowered nullish coalescing (??)`);
      i += 2;
      continue;
    }

    i += 1;
  }

  return errors;
}

function collectJsFiles(dir) {
  const results = [];
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const full = join(dir, entry.name);
    if (entry.isDirectory()) {
      results.push(...collectJsFiles(full));
    } else if (entry.isFile() && entry.name.endsWith('.js')) {
      results.push(full);
    }
  }
  return results;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const distDir = resolve('dist');
  const allErrors = [];

  for (const cssName of ['styles.css', 'tokens.css']) {
    const cssPath = join(distDir, cssName);
    allErrors.push(...checkCssCompat(readFileSync(cssPath, 'utf8'), `dist/${cssName}`));
  }

  const jsFiles = collectJsFiles(distDir);
  for (const jsPath of jsFiles) {
    allErrors.push(...checkJsCompat(readFileSync(jsPath, 'utf8'), jsPath));
  }

  if (allErrors.length > 0) {
    console.error(`Safari 12-14 compatibility check failed with ${allErrors.length} error(s):\n${allErrors.join('\n')}`);
    process.exit(1);
  }

  console.log(`Safari 12-14 compatibility check passed (styles.css, tokens.css, ${jsFiles.length} JS files)`);
}
