import { describe, expect, it } from 'vitest';
import appShellCss from './AppShell.css?raw';
import drawerCss from '../Drawer/Drawer.css?raw';
import skipLinkCss from '../SkipLink/SkipLink.css?raw';

function stripComments(css: string): string {
  return css.replace(/\/\*[\s\S]*?\*\//g, '');
}

function extractPrintMedia(css: string): string {
  const clean = stripComments(css);
  const blocks: string[] = [];
  const regex = /@media\s+print\s*\{/g;
  let match: RegExpExecArray | null;
  while ((match = regex.exec(clean)) !== null) {
    const start = match.index + match[0].length;
    let depth = 1;
    let i = start;
    while (i < clean.length && depth > 0) {
      if (clean[i] === '{') depth++;
      else if (clean[i] === '}') depth--;
      i++;
    }
    if (depth === 0) {
      blocks.push(clean.slice(start, i - 1));
    }
  }
  return blocks.join('\n');
}

function ruleBodiesFor(css: string, selector: string): string {
  const bodies: string[] = [];
  for (const match of css.matchAll(/([^{}@]+)\{([^{}]*)\}/g)) {
    const selectors = (match[1] ?? '').split(',').map((s) => s.trim());
    if (selectors.includes(selector)) {
      bodies.push(match[2] ?? '');
    }
  }
  return bodies.join('\n');
}

describe('AppShell print stylesheet', () => {
  it('places @media print after the mobile breakpoint so print overrides narrow viewports', () => {
    const mobileIdx = appShellCss.indexOf('@media (max-width: 768px)');
    const printIdx = appShellCss.indexOf('@media print');
    expect(mobileIdx).toBeGreaterThan(-1);
    expect(printIdx).toBeGreaterThan(mobileIdx);
  });

  it('hides the sidebar, top bar and hamburger toggle button when printing', () => {
    const printCss = extractPrintMedia(appShellCss);
    expect(printCss).not.toBe('');

    for (const selector of ['.trazos-shell-sidebar', '.trazos-shell-topbar', '.trazos-hamburger-btn']) {
      expect(ruleBodiesFor(printCss, selector)).toMatch(/display:\s*none\s*!important/);
    }
  });

  it('expands the main content area to full width without offsets or overflow clipping', () => {
    const printCss = extractPrintMedia(appShellCss);

    const shell = ruleBodiesFor(printCss, '.trazos-app-shell');
    expect(shell).toMatch(/display:\s*block/);
    expect(shell).toMatch(/position:\s*static/);
    expect(shell).toMatch(/height:\s*auto/);
    expect(shell).toMatch(/overflow:\s*visible/);

    const wrapper = ruleBodiesFor(printCss, '.trazos-shell-main-wrapper');
    expect(wrapper).toMatch(/display:\s*block/);
    expect(wrapper).toMatch(/width:\s*100%/);
    expect(wrapper).toMatch(/margin:\s*0/);
    expect(wrapper).toMatch(/padding:\s*0/);
    expect(wrapper).toMatch(/height:\s*auto/);
    expect(wrapper).toMatch(/overflow:\s*visible/);

    const content = ruleBodiesFor(printCss, '.trazos-shell-content');
    expect(content).toMatch(/display:\s*block/);
    expect(content).toMatch(/width:\s*100%/);
    expect(content).toMatch(/margin:\s*0/);
    expect(content).toMatch(/padding:\s*0/);
    expect(content).toMatch(/height:\s*auto/);
    expect(content).toMatch(/overflow:\s*visible/);

    const container = ruleBodiesFor(printCss, '.trazos-shell-container');
    expect(container).toMatch(/max-width:\s*none/);
    expect(container).toMatch(/width:\s*100%/);
    expect(container).toMatch(/margin:\s*0/);
  });

  it('hides the mobile drawer, backdrop, touch area and skip link in their component print styles', () => {
    const drawerPrintCss = extractPrintMedia(drawerCss);
    expect(drawerPrintCss).not.toBe('');

    for (const selector of [
      '.trazos-drawer',
      '.trazos-drawer-overlay',
      '.trazos-touch-area',
    ]) {
      expect(ruleBodiesFor(drawerPrintCss, selector)).toMatch(/display:\s*none\s*!important/);
    }

    const skipLinkPrintCss = extractPrintMedia(skipLinkCss);
    expect(skipLinkPrintCss).not.toBe('');
    expect(ruleBodiesFor(skipLinkPrintCss, '.trazos-skip-link')).toMatch(/display:\s*none\s*!important/);
  });
});
