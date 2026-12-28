# Trazos UI tokens (`packages/tokens`)

Design tokens for **Trazos UI**, the warm, hand-drawn "Cuaderno" style: parchment surfaces, ink text, organic sketch borders.
Everything is plain CSS custom properties. No build step, no JavaScript.

This folder is the single source of truth: the React package (`@carandev/trazos-ui` on npm) and the Blazor package (`Trazos.UI` on NuGet) both ship these exact tokens. Change a token here and both libraries pick it up.

It is a private workspace and is not published on its own. `tokens.css` ships inside the React package.

## Use

To get only the tokens (no components), install the React package and import its copy of this file:

```bash
npm install @carandev/trazos-ui
```

```js
import '@carandev/trazos-ui/tokens.css';            // bundlers (Vite, webpack, Next.js)
```

```css
@import '@carandev/trazos-ui/tokens.css'; /* plain CSS through a bundler */
```

If you already import `@carandev/trazos-ui/styles.css`, do not import `tokens.css` too: `styles.css` already contains it.

Then read the tokens in your styles:

```css
.note {
  background: var(--trazos-surface);
  color: var(--trazos-text);
  border: 1.5px solid var(--trazos-border);
  border-radius: var(--trazos-radius-sketch-card);
  box-shadow: var(--trazos-shadow-soft);
  font-family: var(--trazos-font-sans);
}
```

The fonts are not bundled. Load Marcellus, Caveat and Plus Jakarta Sans (for example from Google Fonts) or override the `--trazos-font-*` tokens.

## Token families

| Family | Examples |
|--------|----------|
| Typography | `--trazos-font-display`, `--trazos-font-hand`, `--trazos-font-sans`, `--trazos-font-ui` |
| Sketch radii | `--trazos-radius-sketch`, `-card`, `-sm`, `-btn` |
| Spacing | `--trazos-space-xs`, `-sm`, `-md`, `-lg`, `-xl` |
| Surfaces | `--trazos-page`, `--trazos-panel`, `--trazos-surface`, `--trazos-field`, ... |
| Borders | `--trazos-border`, `--trazos-border-soft`, `--trazos-border-input`, ... |
| Text | `--trazos-text`, `--trazos-text-muted`, `--trazos-on-accent`, ... |
| Focus, status, overlays | `--trazos-focus`, `--trazos-focus-ring`, `--trazos-danger`, `--trazos-backdrop` |
| Shadows | `--trazos-shadow-sketch`, `-sketch-lg`, `-soft`, `-deep` |
| Scrollbars | `--trazos-scrollbar-thumb`, `-thumb-hover`, `-track`, `-width` |
| Accents | `--trazos-olive-*`, `--trazos-wine-*`, `--trazos-gold-*`, `--trazos-lavender-*`, `--trazos-sky-*`, `--trazos-whatsapp-*` |
| Chart series | `--trazos-chart-1` to `--trazos-chart-5`, always in that order, and `--trazos-chart-muted` for de-emphasized series. The set was validated together (color-blind separation of neighbours, >= 3:1 on the surface): change a value or the order and validate it again |
| Legacy | `--trazos-color-ink`, `--trazos-color-parchment-*`, `--trazos-color-olive-500`, ... |

The full list, with a comment on what each role is for, is in [`tokens.css`](./tokens.css).

## Fonts

`--trazos-font-ui` is the opt-in family of the interface. The `AppShell` sidebar and its content both read it, so the whole shell moves to one family with a single change:

```css
:root {
    --trazos-font-ui: var(--trazos-font-sans);    /* sans everywhere */
    /* or */
    --trazos-font-ui: var(--trazos-font-display); /* editorial serif everywhere */
}
```

It is not declared by default: unset, the shell inherits the host app's font, so a sidebar and content that look different come from the app's own CSS (for example a sans rule on the navigation and a serif `body`). Set the token, or drop the app rule, to unify them. `--trazos-font-display` (Marcellus) stays the family of the headings, and `--trazos-font-hand` (Caveat) the one of the annotations.

## Scrollbars

The scrollbars are global and follow the theme. The rules live under `[data-theme]`, so an app that sets the attribute gets the themed scrollbars and an app that does not keeps the scrollbar of its browser:

```html
<html data-theme="dark">
```

| Token | Light | Dark | Role |
|-------|-------|------|------|
| `--trazos-scrollbar-thumb` | `#8C7E77` | `#8C7E77` | The draggable bar. |
| `--trazos-scrollbar-thumb-hover` | `#5A4C46` | `#B3A497` | The bar under the pointer. |
| `--trazos-scrollbar-track` | `#F4ECE0` | `#1E1814` | The groove behind the bar. |
| `--trazos-scrollbar-width` | `12px` | `12px` | Thickness of the legacy custom scrollbar. |

The standard `scrollbar-color` property does the work, set on `:where([data-theme])` (zero specificity, so any scrollbar rule of your app wins) and inherited by every descendant; `scrollbar-width` is never set, so the platform keeps deciding it; browsers that do not support them yet draw the rounded, hand-drawn thumb with the `::-webkit-scrollbar` rules. The thumb keeps a 3:1 contrast against the track in both themes, and the scrollbars are never hidden, so the overlay scrollbars of mobile and the "always show scrollbars" preference of the operating system keep working.

To style a scroll area of your own, read the same tokens:

```css
.my-scroll-area {
    scrollbar-color: var(--trazos-scrollbar-thumb) var(--trazos-scrollbar-track);
}
```

## Dark mode

Dark mode is opt-in. Set the attribute on any ancestor, normally `<html>`:

```html
<html data-theme="dark">
```

There is no automatic switch from `prefers-color-scheme`; your app decides.

## Theming

Override any token after the import. Put light values in `:root` and dark values in `[data-theme="dark"]`.
