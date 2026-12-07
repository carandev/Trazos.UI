import postcss from 'postcss';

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

function isPseudoElementSelector(sel) {
  return /::[a-zA-Z-]+(?:\([^)]*\))?$/.test(sel.trim());
}

function toChildCombinatorSelector(selectorStr) {
  const valid = splitSelectors(selectorStr)
    .filter((sel) => !isPseudoElementSelector(sel))
    .map((sel) => `${sel} > * + *`);
  return valid.length > 0 ? valid.join(', ') : null;
}

function isInsideSupportsNotInset(node) {
  let curr = node.parent;
  while (curr) {
    if (curr.type === 'atrule' && curr.name.toLowerCase() === 'supports') {
      const normalized = curr.params.replace(/\s+/g, ' ').trim();
      if (/not\s*\(\s*inset\s*:\s*0\s*\)/i.test(normalized)) {
        return true;
      }
    }
    curr = curr.parent;
  }
  return false;
}

function splitGapValues(value) {
  const parts = [];
  let current = '';
  let parenDepth = 0;
  for (let i = 0; i < value.length; i += 1) {
    const ch = value[i];
    if (ch === '(') parenDepth += 1;
    else if (ch === ')') parenDepth = Math.max(0, parenDepth - 1);
    if (/\s/.test(ch) && parenDepth === 0) {
      if (current) {
        parts.push(current);
        current = '';
      }
    } else {
      current += ch;
    }
  }
  if (current) parts.push(current);
  return parts;
}

function isZeroValue(val) {
  return /^0+(?:\.0+)?(?:[a-z%]+)?$/i.test(val.trim());
}

function extractDecls(rule) {
  const decls = {};
  rule.each((node) => {
    if (node.type !== 'decl') return;
    const prop = node.prop.toLowerCase();
    if (prop === 'display') decls.display = node.value.trim().toLowerCase();
    else if (prop === 'flex-direction') decls.flexDirection = node.value.trim().toLowerCase();
    else if (prop === 'gap') decls.gap = node.value.trim();
    else if (prop === 'row-gap') decls.rowGap = node.value.trim();
    else if (prop === 'column-gap') decls.columnGap = node.value.trim();
  });
  return decls;
}

function computeGaps(decls) {
  const result = {};
  if (decls.gap !== undefined) {
    const parts = splitGapValues(decls.gap);
    if (parts.length === 1) {
      result.row = parts[0];
      result.col = parts[0];
    } else if (parts.length >= 2) {
      result.row = parts[0];
      result.col = parts[1];
    }
  }
  if (decls.rowGap !== undefined) result.row = decls.rowGap;
  if (decls.columnGap !== undefined) result.col = decls.columnGap;
  return result;
}

function marginPropForDirection(dir) {
  switch (dir) {
    case 'row-reverse':
      return 'margin-right';
    case 'column':
      return 'margin-top';
    case 'column-reverse':
      return 'margin-bottom';
    case 'row':
    default:
      return 'margin-left';
  }
}

function gapValueForDirection(dir, gaps) {
  if (dir === 'column' || dir === 'column-reverse') {
    return gaps.row;
  }
  return gaps.col;
}

function createSupportsFallback(targetSelector, props) {
  const atSupports = postcss.atRule({ name: 'supports', params: 'not (inset: 0)' });
  const fallbackRule = postcss.rule({ selector: targetSelector });
  for (const [prop, value] of props) {
    fallbackRule.append(postcss.decl({ prop, value }));
  }
  atSupports.append(fallbackRule);
  return atSupports;
}

export default function postcssSafariFlexGap() {
  return {
    postcssPlugin: 'postcss-safari-flex-gap',
    Once(root) {
      const baseFlexMap = new Map();
      const gridSelectors = new Set();

      root.walkRules((rule) => {
        if (isInsideSupportsNotInset(rule)) return;
        const decls = extractDecls(rule);
        const selectors = splitSelectors(rule.selector);

        if (decls.display === 'grid' || decls.display === 'inline-grid') {
          for (const sel of selectors) gridSelectors.add(sel);
          return;
        }

        if (decls.display === 'flex' || decls.display === 'inline-flex') {
          const direction = decls.flexDirection ?? 'row';
          const gaps = computeGaps(decls);
          for (const sel of selectors) {
            baseFlexMap.set(sel, { direction, gaps });
          }
        }
      });

      const insertions = [];

      root.walkRules((rule) => {
        if (isInsideSupportsNotInset(rule)) return;
        const decls = extractDecls(rule);
        if (decls.display === 'grid' || decls.display === 'inline-grid') return;

        const targetSelector = toChildCombinatorSelector(rule.selector);
        if (!targetSelector) return;

        const selectors = splitSelectors(rule.selector).filter((s) => !isPseudoElementSelector(s));
        const hasGap = decls.gap !== undefined || decls.rowGap !== undefined || decls.columnGap !== undefined;
        const isFlex = decls.display === 'flex' || decls.display === 'inline-flex';

        if (isFlex && hasGap) {
          const dir = decls.flexDirection ?? 'row';
          const gaps = computeGaps(decls);
          const val = gapValueForDirection(dir, gaps);
          if (val === undefined) return;
          const props = isZeroValue(val)
            ? [['margin-left', '0'], ['margin-top', '0']]
            : [[marginPropForDirection(dir), val]];
          insertions.push({ after: rule, node: createSupportsFallback(targetSelector, props) });
          return;
        }

        if (hasGap) {
          if (selectors.every((s) => gridSelectors.has(s))) return;
          const baseInfo = selectors.map((s) => baseFlexMap.get(s)).find(Boolean);
          const dir = decls.flexDirection ?? baseInfo?.direction ?? 'row';
          const gaps = computeGaps(decls);
          const val = gapValueForDirection(dir, gaps);
          if (val === undefined) return;

          if (isZeroValue(val)) {
            insertions.push({
              after: rule,
              node: createSupportsFallback(targetSelector, [['margin-left', '0'], ['margin-top', '0']]),
            });
          } else if (decls.flexDirection && baseInfo && decls.flexDirection !== baseInfo.direction) {
            insertions.push({
              after: rule,
              node: createSupportsFallback(targetSelector, [
                [marginPropForDirection(baseInfo.direction), '0'],
                [marginPropForDirection(dir), val],
              ]),
            });
          } else {
            insertions.push({
              after: rule,
              node: createSupportsFallback(targetSelector, [[marginPropForDirection(dir), val]]),
            });
          }
          return;
        }

        if (decls.flexDirection) {
          const baseInfo = selectors.map((s) => baseFlexMap.get(s)).find(Boolean);
          if (!baseInfo) return;
          if (decls.flexDirection === baseInfo.direction) return;
          const val = gapValueForDirection(decls.flexDirection, baseInfo.gaps);
          if (val === undefined || isZeroValue(val)) return;

          insertions.push({
            after: rule,
            node: createSupportsFallback(targetSelector, [
              [marginPropForDirection(baseInfo.direction), '0'],
              [marginPropForDirection(decls.flexDirection), val],
            ]),
          });
        }
      });

      for (const { after, node } of insertions) {
        after.parent.insertAfter(after, node);
      }
    },
  };
}

postcssSafariFlexGap.postcss = true;
