# @carandev/trazos-ui

Trazos UI for React: a warm, hand-drawn component library ("Cuaderno" style) with organic sketch borders, parchment tones and accessible primitives.
It is the React twin of the [`Trazos.UI`](https://www.nuget.org/packages/Trazos.UI) Blazor library: same markup, same class names, same CSS and the same design tokens ([`packages/tokens`](../tokens/README.md)).

- React 19, TypeScript strict, ESM with `.d.ts` types
- Tree-shakeable: one module per component, `sideEffects` limited to CSS
- Plain CSS in one file (`styles.css`), no runtime CSS-in-JS
- Opt-in dark mode with `<html data-theme="dark">`
- Accessible: labelled fields, focus-trapped dialogs, WAI-ARIA tabs and combobox, live-region toasts

## Install

```bash
npm install @carandev/trazos-ui
```

`react` and `react-dom` 19 are peer dependencies.

## Set up

Import the stylesheet once, at the root of your app. It contains the tokens, the utility classes and every component's styles. To use only the CSS variables, without components, import `@carandev/trazos-ui/tokens.css` instead.

```tsx
// main.tsx
import '@carandev/trazos-ui/styles.css';
```

## Font

Starting in 3.8.0, `@carandev/trazos-ui` ships **Plus Jakarta Sans** (OFL) self-hosted via `@font-face` in `styles.css` and applies it to `body` by default. Apps that want another font can override `--trazos-font-ui`:

```css
:root { --trazos-font-ui: 'Inter', system-ui, sans-serif; }
```

If you also use the optional display or handwritten fonts (`Marcellus`, `Caveat`), load them in `index.html`:

```html
<link rel="preconnect" href="https://fonts.googleapis.com" />
<link rel="preconnect" href="https://fonts.gstatic.com" crossorigin />
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Caveat:wght@500;700&family=Marcellus&display=swap" />
```

Form controls do not inherit the page font by default. If your app has no CSS reset that does it, add this to your global stylesheet:

```css
button, input, select, textarea { font: inherit; }
```

Wrap the app in the providers you use. `AppShell` already includes both.

```tsx
import { ConfirmDialogProvider, ToastProvider } from '@carandev/trazos-ui';

<ToastProvider>
  <ConfirmDialogProvider>
    <App />
  </ConfirmDialogProvider>
</ToastProvider>
```

### Router links

In a single-page app, render the library's links through the router so they navigate without reloading the page. `Breadcrumbs`, `PageHeader` (breadcrumbs and back link), `LinkButton` and `LinkListItem` use the provided component, passing `href`, `className`, `aria-current`, `children`, `ref` and the other anchor attributes:

```tsx
import { TrazosLinkProvider } from '@carandev/trazos-ui';
import { Link } from 'react-router';

<TrazosLinkProvider component={({ href, ...rest }) => <Link to={href} {...rest} />}>
  <App />
</TrazosLinkProvider>
```

Without the provider they render a plain `<a>`. Links that leave the app (`target="_blank"`, `download`, a `mailto:` or absolute URL) always stay plain anchors.

### Localization

Every default text of the library (the pagination summary, the empty table, the close buttons) can be set in one place. Without a provider the components keep the texts they shipped with, so an app that configures nothing sees no change.

```tsx
import { TrazosLocalizationProvider, localizationEs } from '@carandev/trazos-ui';

<TrazosLocalizationProvider localization={localizationEs} locale="es-CO">
  <App />
</TrazosLocalizationProvider>
```

`localizationDefault`, `localizationEn` and `localizationEs` are the three complete presets, and the provider takes them key by key, so `localization={{ ...localizationEs, paginationSummaryFormat: '{0}–{1} de {2}' }}` changes a single text. A prop given straight to a component always wins over the provider, and the provider wins over the defaults. The `locale` is the culture of the app: it is the one that will drive the dates and the numbers of the culture-aware fields. The confirm and prompt dialogs keep their own texts.

The provider also takes a `currency`, the ISO 4217 code of the currency the app shows amounts in (`currency="COP"`). The money components use it, and the helpers `formatMoney` and `formatNumber` do the same formatting in code. Intl always needs a currency, so when the app configures none the money falls back to `USD`.

The locale also changes the dates: a `DateInput` with a locale shows a text box that reads and writes the date the way the culture writes it (`27/11/2026` in `es-CO`), with the pattern of the culture as placeholder, instead of the native picker of the browser. It adds the separators while the user types and also reads the date with other separators or none, so the numeric keyboard of a phone is enough. `DateInput` takes a `locale` of its own, which wins over the one of the provider, and `native` keeps the picker even with a locale. `NumberInput` reads and writes the number with the locale, so `7,5` is seven and a half in `es-CO`. Without a locale every field keeps the behavior it had: the native date picker and the browser's locale for the numbers.

## Use

```tsx
import { Button, TextInput, useConfirm, useToast } from '@carandev/trazos-ui';
import { useState } from 'react';

export function RenameFlow() {
  const [name, setName] = useState('');
  const confirm = useConfirm();
  const toast = useToast();

  async function save() {
    if (await confirm('Rename this flow for everyone?', { confirmText: 'Rename' })) {
      toast.showSuccess('Flow renamed.', 'Done');
    }
  }

  return (
    <>
      <TextInput label="Name" required value={name} onValueChange={setName} />
      <Button variant="primary" onClick={() => void save()}>
        Save
      </Button>
    </>
  );
}
```

## Components

| Component | Notes |
|-----------|-------|
| `Button` | `variant`: `primary` `wine` `secondary` `outline` `cream` `lavender` `ghost`; `size`: `small` `medium` `large`; `loading`, `leadingIcon`, `trailingIcon` |
| `LinkButton` | A link styled as `Button`: `href`, `variant`, `size`, `leadingIcon`, `trailingIcon` |
| `IconButton` | Icon-only button with a square hit area of at least 44px: `label` (required), `variant`, `size`: `medium` `large`; `loading` |
| `Badge` | `variant`: `success` `warning` `error` `info` `lavender` `cream` `neutral`; `uppercase` (default `true`), `leadingIcon` |
| `Card` | `variant`: `default` `white` `lavender` `interactive` `olive` `gold` `wine` `sky`; `media`, `header`, `footer`; `fill` makes the body fill the card height |
| `IconBox` | `variant`: `primary` `lavender` `cream` `wine` `neutral`; `size` |
| `LoadingSpinner` | `message`, `overlay` |
| `Skeleton` | `variant`: `text` `circular` `card` `rounded`; `width`, `height`, `count` |
| `WhatsAppButton` | `phoneNumber`, `defaultCountryCode` (`57`), `showPhone` |
| `EmptyState` | `title`, `description`, `icon`, `iconVariant`, `actions`, `compact` |
| `FormSection` | `title`, `description`, `step` |
| `TextInput`, `TextArea`, `SelectInput` | `label`, `helperText`, `error`, `required`; `value` + `onValueChange` or `defaultValue`. `TextInput` takes text `prefix` / `suffix`; `SelectInput` takes typed `options` |
| `NumberInput` | `value: number \| null`, `mode`: `number` `currency` `percent` (percent binds the fraction), `locale`, `currency`, `min`, `max`, `step` (arrow keys), `decimals` |
| `QuantityStepper` | Compact `−` / value / `+` integer stepper with 44px touch targets: `value` / `defaultValue` + `onValueChange`, `min`, `max`, `step`, `aria-label` |
| `DateInput` | ISO `'yyyy-MM-dd'` values, `monthOnly`, `min`, `max`, `isDateDisabled`; with a `locale` it reads and writes the date the way the culture writes it (separators added as you type, `27112026` also works) and opens its own calendar, whose title jumps to months and years; `native` keeps the picker |
| `DateRangeInput` | Two dates with one label and one error: `start`, `end`, `onChange` (`{ start, end }`), `onStartChange`, `onEndChange`, `locale`, `native`, `min`, `max`, `rangeErrorMessage`; with a `locale` one calendar picks both dates, with `presets` (`dateRangePresets.lastDays`, `thisMonth`, `previousMonth`), `firstDayOfWeek` and `isDateDisabled` |
| `SearchInput` | Debounced `onValueChange` (`debounce`, default 300 ms), clear button, Escape clears |
| `PhoneInput` | Country code picker + number, value `"+57 3001234567"`, `countries` |
| `FileInput` | Drop zone: `accept`, `maxFileSize`, `multiple`, `maxFiles`, file list with remove, rejection messages |
| `RadioGroup<T>`, `CheckboxGroup<T>` | Compact native choice lists from `options`; `CheckboxGroup` value is an array in option order |
| `Repeater<T>` | Editable rows: `items` + `onItemsChange`, `renderItem({ item, index, isLast })`, `createItem`, `minItems`, `maxItems` |
| `FormGrid`, `FormActions`, `FilterBar` | Responsive field grid (`columns`, `trazos-form-full`), submit bar (`align`, `sticky`), filter row (`role="search"`, `actions`) |
| `Checkbox` | `checked` + `onCheckedChange` or `defaultChecked` |
| `RadioCardGroup<T>` | `options: RadioCardOption<T>[]`, `value` + `onValueChange`, `columns` |
| `AutocompleteSelect<T, V>` | Searchable select bound to an id: `items`, `valueSelector`, `value` + `onValueChange`, `resolveItem` |
| `Autocomplete<T>` | `searchFn(query, signal)`, `itemText`, `renderItem`, `selectedItem` + `onSelectedItemChange`, `clearOnSelect`, `minChars`, `debounceMs` |
| `DataTable<T>` | `items`, `tableHeader`, `rowTemplate`, `loading`, `emptyMessage`, `onRowClick`; `SortHeader` + `sort`/`onSortChange`, `toolbar`, `tableFooter`, `rowActions`, `pagination`, `stickyLastColumn`; `TableCell` and the `numeric` flag of `SortHeader` right-align a column with tabular figures; `stacked` (`auto`, `below-breakpoint`, `always`) turns each row into a card when narrow, with `TableCell stackedTitle` and `hideWhenStacked` |
| `TrazosOptionsProvider` | App-wide defaults: `tableStacked="auto"` makes every `DataTable` turn into cards on phones and in narrow panels; `tabsOverflow="scroll"` keeps the buttons of every `Tabs` on one row that scrolls sideways |
| `DropdownMenu` | `items` (`text`, `id?`, `href?`, `danger?`, `disabled?`, `isSeparator?`), `text` or `trigger`, `label` for an icon-only trigger, `role`: `menu` `listbox`, `align`: `start` `end`, `showFilter` + `filterLabel`/`filterPlaceholder`, `onSelect`, `onOpenChange` |
| `RowActions` | `items`, `label` (named "More actions" by default), `align`, `onSelect`: the `⋯` menu for the secondary actions of a table row |
| `ContextSwitcher` | `items` (`id`, `label`, `description?`), `value` + `onChange` or `defaultValue`, `label`, `placeholder`, `storageKey` (keeps the choice in the session storage), `showFilter` + `filterThreshold`: the active company or tenant of the top bar |
| `UserMenu` + `UserMenuItem` | `name`, `email`, `avatarUrl`, `initials`, `label`, `align`, `items` or `UserMenuItem` children (`href`, `danger`, `disabled`, `isSeparator`, `onSelect`): user account menu for the `userMenu` slot of `AppShell` |
| `Pagination` | `page` + `onPageChange`, `pageSize` + `onPageSizeChange`, `totalCount`, `pageSizeOptions`, labels as props |
| `DescriptionList` + `DescriptionItem` | Label/value grid: `columns`, `bordered`, `hint`, `emptyText`, `fullWidth` |
| `Stat` | `label`, `value`, `delta`, `trend`, `inverted`, `icon` |
| `Money`, `NumberDisplay` | Amounts and quantities written the way the culture writes them (`$ 1.750.905` in `es-CO`): `value`, `currency`, `locale`, `decimals`, `maximumDecimals`. The helpers `formatMoney` and `formatNumber` do the same in code |
| `ProgressBar`, `Stepper` | Progress with `valueText` or `indeterminate`; steps with `current` |
| `FormWizard`, `FormWizardStep` | Multi-step form: `validate` per step, `onFinish`, `current` + `onCurrentChange` |
| `Stack`, `Grid`, `GridItem` | Layout with the spacing scale: `direction`, `gap`, `align`; `columns` / `columnsSm` / `columnsLg` or `minItemWidth` |
| `ActionList`, `ActionListItem` | Rows with free content: `href` or `onClick`, `selected`, `trailing` |
| `WorkflowStatus` | The state of a workflow: `states` (`key`, `label`), `current`, `actions` (`label`, `target`, `danger?`, `disabled?`, `allowedFrom?`, `onAction?`), `label`, `completedText`, `onAction` |
| `Tabs` / `TabItem` | `variant`: `underline` `pills` `contained`; controlled by `activeIndex` or `activeKey` (`TabItem tabKey`); `bindToQuery` + `queryParameter` keep the active tab in the URL; `overflow="scroll"` keeps one row that scrolls sideways on phones, with the active tab in view |
| `MonthCalendar<T>` | `items` + `startSelector`/`endSelector`/`titleSelector`/`toneSelector`, `month`, `selectedDate`, `onItemClick`; helpers `getGridStart`, `getGridEndExclusive` |
| `LineChart` | Series over time in SVG: `categories`, `series` (`key`, `name`, `points` of numbers, `null` gaps or `{ value, partial, note }`), `emphasizedKeys`, `valueFormat`, `axisPrefix`/`axisSuffix`/`axisFormat`, `includeZero`, `onPointClick`, `loading`, `showTable`. Legend, tooltip, arrow keys and a table view built in |
| `BarChart` | The same data as `LineChart`, plus `mode` (`grouped` `stacked` `stackedPercent`), `orientation` (`vertical` `horizontal`), `referenceValue` + `referenceLabel`. The axis always starts at zero |
| `Timeline` / `TimelineItem` | Dated events sorted by date: `start`, `end` or `ongoing`, `title`, `tone`, `icon`, detail as children; `order`, `groupByYear`, `headingLevel`, `dateFormat` |
| `Modal` | `open` + `onOpenChange`, `title`, `footer`, `size`, `closeOnBackdropClick`, `closeButtonAriaLabel` |
| `Drawer` | `open` + `onOpenChange`, `title`, `header`, `ariaLabel`; open, a modal dialog that traps the focus and closes with Escape; closed, hidden and out of the tab order |
| `ConfirmDialogProvider` + `useConfirm()` | `await confirm(message, overrides?)` or `confirm(options)` (with optional `requireText`) → `Promise<boolean>`. `useConfirmDelete()` requires typing the item name; `usePrompt()` asks for a typed reason → `{ confirmed, text }` |
| `Alert` | Inline persistent message: `tone`, `title`, `actions`, `dismissible` + `onDismiss` |
| `ToastProvider` + `useToast()` | `showSuccess` `showError` `showWarning` `showInfo` `(message, title?)`; announced to screen readers through two live regions, `alert` for errors and `status` for the rest |
| `NotificationHistory` + `useNotificationHistory()` | Recent toasts of the provider (`historyLimit`), with a clear button |
| `SketchUnderline`, `SketchCircle`, `SketchArrow`, `SketchSquiggle` | Decorative hand-drawn strokes: `color`, `strokeWidth`, `animated` |
| `Tape` | Decorative tape, needs a positioned parent: `color`, `rotate`, `position`: `top` `top-left` `top-right` |
| `PhotoFrame` | `src`, `alt`, `caption`, `tape`, `imgProps` |
| `SectionHeading` | `title`, `eyebrow`, `as`, `underline`, `actions` |
| `VisuallyHidden` | Screen-reader-only content, for example an `aria-live` region |
| `SkipLink` | Hidden until focused: `href` (default `#main`) |
| `Reveal` | Fades and rises on scroll: `delay` in ms. Content stays visible without JavaScript, with reduced motion, and when already on screen |
| `CopyButton` | Built on `IconButton`: `value`, `label`, `copiedLabel` (all required), `errorLabel`, `fallback`, `onCopied`, `icon`, `checkIcon` |
| `LinkList` + `LinkListItem` | Compact link rows: `href`, `meta`, `icon` |
| `ThemeToggle`, `useTheme()`, `createThemeScript()` | Light and dark switching; see [Dark mode](#dark-mode) |
| `SiteHeader`, `useScrollSpy(ids)` | Top bar for public sites: `links`, `navLabel`, `openMenuLabel`, `closeMenuLabel` (all required), `logo`, `actions`, `activeHref`, `currentType` |
| `TrazosLinkProvider` | `component` renders the library's navigational links, such as a router's `Link`; see [Router links](#router-links) |
| `PageHeader`, `Breadcrumbs`, `Divider` | Page title with breadcrumbs or back link and actions; `backHref` + `backLabel` draw the back link, `onBack` draws the same control as a button; trail with `aria-current`; separator with optional `label` |
| `Ribbon`, `NoPrint`, `PrintOnly` | Corner status band; print helpers. Printed pages always use the light tokens |
| `AppShell` | `brand`, `sidebar`, `topBar`, `context`, `userMenu`, `showBrandInSidebar`, `drawerHeader`, `drawerContent`, `isDevelopment`, `environmentName`, `showEnvironmentBadge` |
| `SidebarNav`, `SidebarNavSection`, `SidebarNavItem` | `SidebarNav` (`footer`), `SidebarNavSection` (`title`), `SidebarNavItem` (`href`, `active`, `icon` — no `leadingIcon`/`trailingIcon`): `<SidebarNavItem href="/" active icon={homeIcon}>Dashboard</SidebarNavItem>` |

Every component forwards `ref`, `className` and native attributes to its root element (form controls: to the native `<input>`, `<textarea>` or `<select>`). Variant unions mirror the Blazor `*Variant` enums (`ButtonVariant.Primary` → `'primary'`). Default texts (aria-labels, "Confirmar", "Sin resultados", month names) match the Blazor library, which is Spanish-first; override them with props, or for the whole app with a [provider](#localization). Newer website components (`CopyButton`, `ThemeToggle`, `SiteHeader`) have no default texts, so their labels are required props. `CopyButton` and `ThemeToggle` forward native attributes to the button, and `LinkListItem` to the link.

Try every component in the playground: `npm run dev -w @carandev/trazos-playground` from the repository root.

## Dark mode

```html
<html data-theme="dark">
```

Every token switches; nothing in the components changes. The tokens have no automatic `prefers-color-scheme` switch, so your app decides, or uses the helpers below.

To follow the system until the user chooses, inline the theme script in `<head>`, after the `theme-color` meta tag. It applies the theme before first paint, so there is no flash of the wrong colors, and it updates `theme-color`:

```tsx
import { createThemeScript } from '@carandev/trazos-ui';

<meta name="theme-color" content="#FAF7F2" />
<script
  dangerouslySetInnerHTML={{
    __html: createThemeScript({
      colors: { light: '#FAF7F2', dark: '#1A1512' },
    }),
  }}
/>
```

In Astro, use `<script is:inline set:html={createThemeScript()} />`.

Then pass `ThemeToggle` to `AppShell`'s `topBar` prop, or use `useTheme()` to build your own control:

```tsx
<AppShell topBar={<ThemeToggle label="Toggle theme" />} sidebar={...}>
  {children}
</AppShell>

const { theme, setTheme } = useTheme();
```

The choice is stored in `localStorage` under `trazos-theme`. Pass the same `storageKey` and `colors` to `createThemeScript`, `useTheme` and `ThemeToggle` to change them.

## Theming

Override any `--trazos-*` token after importing `styles.css`. Light values go in `:root`, dark values in `[data-theme="dark"]`. See [`packages/tokens`](../tokens/README.md) for the full list.

## Upgrading to 3.0

- `SelectInput` with `options` only renders its own themed list instead of a native `<select>`: `ref`, `name` and `form` go to a hidden select, and `onChange` does not fire (use `onValueChange`). With `<option>` children it stays native.
- `TextInput` takes text `prefix` / `suffix`, so the native RDFa `prefix` attribute is no longer accepted.
- `DescriptionList` shows each item as a tile by default. Use `variant="plain"` for the previous label/value grid; `bordered` only applies to `plain`.

## Browser support

Supports modern evergreen browsers as well as Safari 12+ and iOS Safari 12+ (matching `"browserslist": ["defaults", "safari >= 12", "ios_saf >= 12"]`).

## License

MIT
