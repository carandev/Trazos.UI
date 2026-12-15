/// <reference types="vitest/config" />
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import { readdirSync, readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { dirname, join, relative } from 'node:path';
import type { Plugin } from 'vite';
import postcssSafariFlexGap from './scripts/postcss-safari-flex-gap.mjs';

const external = [/^react($|\/)/, /^react-dom($|\/)/];

// Ships the tokens alone as dist/tokens.css (`@carandev/trazos-ui/tokens.css`)
// and the bundled fonts under dist/fonts/ for apps that only want the CSS
// variables. The tokens workspace itself is not published, so the files are
// copied in, unchanged, at build time.
function tokensAsset(): Plugin {
  const tokensCss = createRequire(import.meta.url).resolve('@carandev/trazos-tokens/tokens.css');
  const fontsDir = join(dirname(tokensCss), 'fonts');
  return {
    name: 'trazos-tokens-asset',
    apply: 'build',
    enforce: 'post',
    generateBundle(_, bundle) {
      this.emitFile({ type: 'asset', fileName: 'tokens.css', source: readFileSync(tokensCss, 'utf8') });
      for (const file of readdirSync(fontsDir)) {
        this.emitFile({ type: 'asset', fileName: `fonts/${file}`, source: readFileSync(join(fontsDir, file)) });
      }
      // Vite's library mode forces CSS url() assets to inline as base64 data URIs.
      // Point styles.css at the emitted dist/fonts/ file instead of duplicating 36 KB of base64.
      const styles = bundle['styles.css'];
      if (styles && styles.type === 'asset') {
        const text = typeof styles.source === 'string'
          ? styles.source
          : Buffer.from(styles.source).toString('utf8');
        styles.source = text.replace(
          /url\(["']?data:font\/woff2;base64,[^"')]+["']?\)/g,
          "url('./fonts/plus-jakarta-sans-latin.woff2')",
        );
      }
    },
  };
}

export default defineConfig({
  plugins: [react(), tokensAsset()],
  css: {
    // Keep the CSS as written: no syntax lowering (Lightning CSS would rewrite
    // `color-scheme` into custom-property hacks) and no minification, so the
    // shipped tokens are byte-for-byte the ones in packages/tokens.
    transformer: 'postcss',
    postcss: {
      plugins: [postcssSafariFlexGap()],
    },
  },
  build: {
    target: ['es2018', 'safari12'],
    cssMinify: false,
    lib: {
      entry: 'src/index.ts',
      formats: ['es'],
      cssFileName: 'styles',
    },
    sourcemap: true,
    rollupOptions: {
      external,
      output: {
        // One module per source file so bundlers can drop unused components.
        preserveModules: true,
        preserveModulesRoot: 'src',
        // Name each file after its source path; the default [name] gets a numeric
        // suffix (Button2.js) because the extracted Button.css claims the name first.
        entryFileNames: (chunk) =>
          chunk.facadeModuleId
            ? `${relative('src', chunk.facadeModuleId).replace(/\.tsx?$/, '')}.js`
            : '[name].js',
      },
    },
  },
  test: {
    environment: 'jsdom',
    globals: true,
    setupFiles: ['./test/setup.ts'],
    css: true,
    include: ['src/**/*.test.{ts,tsx}'],
  },
});
