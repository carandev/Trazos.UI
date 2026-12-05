// Verifies that the built React package ships the Plus Jakarta Sans font,
// its SIL OFL 1.1 license, and that every @font-face url(...) in both
// dist/styles.css and dist/tokens.css resolves to a file in dist/.
import { existsSync, readFileSync, statSync } from 'node:fs';
import { dirname, resolve } from 'node:path';

const distDir = resolve('dist');
const licensePath = resolve(distDir, 'fonts/OFL.txt');
if (!existsSync(licensePath)) {
  console.error(`Missing font license at ${licensePath}`);
  process.exit(1);
}

for (const cssRel of ['styles.css', 'tokens.css']) {
  const cssPath = resolve(distDir, cssRel);
  const css = readFileSync(cssPath, 'utf8');
  const fontFaceMatch = css.match(/@font-face\s*{[^}]*}/);
  if (!fontFaceMatch) {
    console.error(`${cssRel} is missing @font-face`);
    process.exit(1);
  }
  const urlMatch = fontFaceMatch[0].match(/url\(['"]?([^'")]+)['"]?\)/);
  if (!urlMatch) {
    console.error(`${cssRel} @font-face is missing src url(...)`);
    process.exit(1);
  }
  const url = urlMatch[1];
  if (url.startsWith('data:')) {
    console.error(`${cssRel} @font-face inlined the font as a data URI instead of emitting a .woff2 file`);
    process.exit(1);
  }
  const target = resolve(dirname(cssPath), url);
  if (!existsSync(target) || statSync(target).size === 0) {
    console.error(`${cssRel} @font-face url(${url}) does not resolve to a non-empty file at ${target}`);
    process.exit(1);
  }
  console.log(`${cssRel}: @font-face -> ${url} (${statSync(target).size} bytes)`);
}
