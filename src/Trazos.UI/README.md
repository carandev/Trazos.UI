# Trazos.UI

> A warm, artisanal, hand-crafted Blazor component library and design system with organic sketch curves, editorial serif typography, and accessible UI primitives.

## Features

- **Artisanal Aesthetics**: Organic border-radii (`sketch-card`, `sketch-sm`), warm parchment backgrounds (`#FAF7F2`), ink accents (`#2C221E`), and soft shadows.
- **Zero Heavy Dependencies**: Pure Blazor components (`.razor` + scoped `.razor.css`). Without Tailwind CSS, add the small icon-size snippet from the installation guide.
- **Dark Mode**: Every color is a role-based CSS variable (`--trazos-*`). Light is the default; add `data-theme="dark"` to `<html>` (or any ancestor) for the dark theme, or use `ThemeToggle` to follow the system until the user chooses.
- **Atomic Primitives**:
  - `Button`: Primary, Wine, Secondary, Outline, Cream, Lavender, Ghost variants with loading spinners.
  - `LinkButton`: A link that looks like a `Button`, for actions that navigate.
  - `IconButton`: A square, icon-only button with a required label and a hit area of at least 44px.
  - `Card`: Default, Lavender, Interactive, Olive, Gold, Wine and Sky variants with media, header and footer slots, and `Fill` for equal-height grids.
  - `Badge`: Success, Warning, Error, Info, Lavender, Cream, Neutral status tags.
  - `TextInput`, `SelectInput<TValue>`, `TextArea`, `Checkbox`, `RadioCardGroup<TValue>`: Accessible fields with labels, error states and helper texts. Bound with `@bind-Value` inside an `EditForm`, they show validation messages from the `EditContext` on their own.
  - `Modal`: High-contrast, sketch-bordered dialogs with backdrop click handling and customizable sizes. It is a modal window for assistive technology (`role="dialog"`, `aria-modal`), it closes with Escape and it takes the focus when it opens.
  - `Drawer`: Mobile responsive slide-out drawer with native touch-swipe gestures and body scroll lock. Open, it is a modal dialog that keeps the focus inside and closes with Escape, named by `Title` or `AriaLabel`; closed, it is hidden and out of the tab order.
  - `DropdownMenu`: A button that opens a themed menu of actions, links or choices (`role="menu"`). It opens under the trigger (or over it when there is no room below), closes with Escape, with Tab, with a click outside and when an entry is chosen, and it gives the focus back to the trigger. `RowActions` is its preset for the secondary actions of a table row: a `⋯` trigger named "More actions", or with a name for the row. The popup is placed by the browser, so the scroll container of a `DataTable` does not cut it.
  - `Toast`: Global notification toast system, announced to screen readers through two live regions (`alert` for errors, `status` for the rest).
  - `IToastService`, `NotificationHistory`: Toasts scoped to each user and the history of the session.
  - `LoadingSpinner`: Artisanal dual-ring spinning halo with overlay and message support.
  - `AppShell`: Ready-to-use application layout with desktop sidebar, topbar, and mobile drawer. The top bar has fixed slots: `Brand` on the left, `Context` in the middle (the active company switcher, for example) and `UserMenu` on the right (change password, sign out); the mobile drawer repeats the brand and the user menu, so signing out is reachable on a phone. Set `ShowBrandInSidebar` to repeat the brand at the top of the desktop sidebar.
  - `SidebarNav`, `SidebarNavSection`, `SidebarNavItem`: Navigation list for `AppShell`'s `Sidebar` with active-route highlighting, section headings, and a bottom-pinned `Footer`. `SidebarNavItem` takes `Icon` (there is no `LeadingIcon` or `TrailingIcon`): `<SidebarNavItem Href="/"><Icon>@Icons.Home</Icon><ChildContent>Dashboard</ChildContent></SidebarNavItem>`.
  - `MonthCalendar<TItem>`: Generic month grid with day selection, month navigation and colored item chips (`CalendarItemTone`). On small screens items collapse into colored dots.
  - `RadioCardGroup<TValue>`: Mutually exclusive options rendered as cards with title, description and icon. Uses native radios (keyboard and screen-reader friendly).
  - `Autocomplete<TItem>`: Debounced async search, or a preloaded `Items` list filtered in memory, with keyboard navigation, custom item templates, and either a "selected" chip or clear-on-select mode. `AutocompleteSelect<TItem, TValue>` binds the chosen item's id.
  - `FormSection`: Numbered section heading to split long forms into simple steps.
  - `EmptyState`: Friendly empty view with icon, explanation and next-step actions.
- **Business apps** (forms, data and page structure):
  - `NumberInput<TValue>`, `QuantityStepper`, `DateInput<TValue>`, `SearchInput`, `PhoneInput`, `FileInput`: Typed fields with culture-aware numbers, currency and percent modes, compact integer steppers, month pickers, debounced search, country codes and a file drop zone. `TextInput` takes text `Prefix` and `Suffix`.
  - `DateRangeInput<TValue>`: Two dates, a start and an end, with one label and one error: a period of vacations, a billing range, a report between two days. With a culture one calendar picks both dates, with optional `Presets` such as `DateRangePreset.LastDays("Last 7 days", 7)`.
  - `RadioGroup<TValue>`, `CheckboxGroup<TItem>`: Compact native choice lists built from `SelectOption` items.
  - `FormGrid`, `FormActions`, `FilterBar`, `Repeater<TItem>`: Responsive field grids, a submit bar that can stick on phones, a filter row above lists, and editable rows for tiered tables.
  - `DataTable<TItem>` with `SortHeader`, toolbar, totals row, row actions and a `Pagination` slot; `Pagination` also works alone. A numeric column (`SortHeader` and `TableCell` with `Numeric`) right-aligns the header and the cells with tabular figures, and `StickyLastColumn` keeps the actions column in sight while the table scrolls sideways. `Stacked` turns each row into a card when the table is narrow (`Auto` by the width of the table, `BelowBreakpoint` by the width of the screen), with `TableCell StackedTitle` for the heading of the card and `HideWhenStacked` for the columns it leaves out; `AddTrazosUI(o => o.TableStacked = TableStackedMode.Auto)` sets it for every table of the app.
  - `Money`, `NumberDisplay`: amounts and quantities written the way the culture of the app writes them (`$ 1.750.905` in `es-CO`), with the symbol and the digits of the currency. `TrazosFormat.Money` and `TrazosFormat.Number` do the same in code.
  - Field labels: `KeepCase` keeps a label as written instead of uppercase, for labels that hold data (a name, an amount).
  - `SectionHeading`: `Size` (`Large`, `Medium`, `Small`); `Medium` and `Small` sit below the `PageHeader` title, for sections inside a page or a card.
  - `TrazosForm`: `ShowMissingFieldsCount` adds a headline that counts the fields that need attention (`Faltan 7 campos` with the Spanish preset) and `FocusFirstInvalidField` moves the focus to the first invalid field after an invalid submit. `TrazosValidationSummary` is the same summary for a plain `EditForm`.
  - `WorkflowStatus`: the state of a workflow (the path of states, the current one marked) and only the actions the user can take from there, with `AllowedFrom`, `Danger` and `Disabled`.
  - `LineChart`, `BarChart`: Charts drawn as SVG in Blazor, with no JavaScript library. `ChartSeries` carry one `ChartPoint` per category: `null` cuts a line, `Partial` with a `Note` marks a value that is not final, and `EmphasizedKeys` keeps the colors of the series that matter and turns the rest gray. `BarChart` adds `Mode` (`Grouped`, `Stacked`, `StackedPercent`), `Orientation` and a reference line. Both have a legend, a tooltip, arrow-key navigation, a table view, loading and empty states, and use the `--trazos-chart-1` to `-5` tokens.
  - `Timeline` + `TimelineItem`: Dated events such as the work history of a person: a date, a range or an open range (`Ongoing`), a title, a `Tone`, an `Icon` and a detail. An ordered list sorted by date, optionally grouped by year.
  - `ContextSwitcher`: A compact selector for the active company or tenant, for the `Context` slot of the `AppShell`. It is a listbox, so the chosen context is marked and the trigger is named by its label; with a `StorageKey` the choice is kept in the session storage and comes back after a reload of the page.
  - `UserMenu` + `UserMenuItem`: A user account menu for the `UserMenu` slot of `AppShell`, built on `DropdownMenu`. Shows the user's name or email with an optional avatar or initials, truncates on small screens, and renders account actions (with `Danger` for sign out) in both the top bar and the mobile drawer.
  - `DescriptionList`, `Stat`, `ProgressBar`, `Stepper`: Detail grids, dashboard numbers, progress and multi-step indicators.
  - `FormWizard`, `FormWizardStep`: Multi-step form that validates each step.
  - `Stack`, `Grid`, `GridItem`, `ActionList`: Layout with the spacing scale and rows with actions.
  - `Tabs`, `TabItem`: Tab strip with underline, pills and contained variants, icons and badges, controlled by index (`ActiveIndex`) or by key (`ActiveKey`). With `BindToQuery` the active tab lives in the query string of the URL (`?tab=resultado`), so Back and Forward restore it; the URL is replaced, not pushed. `Overflow="TabsOverflow.Scroll"` keeps the buttons on one row that scrolls sideways on phones, with the active tab in view; `AddTrazosUI(o => o.TabsOverflow = TabsOverflow.Scroll)` sets it for every `Tabs` of the app.
  - `Alert`, `IDialogService.ConfirmDeleteAsync`, `IPromptDialogService.PromptAsync`: Inline persistent messages, typed-name delete confirmation, and a confirmation that requires a typed reason.
  - `PageHeader`, `Breadcrumbs`, `Divider`, `Ribbon`, `NoPrint`, `PrintOnly`: Page structure, status marks and print helpers. The page header draws the back control above the title: a link with `BackHref` or a button with `OnBack`. Printed pages always use the light tokens.
- **Decoration**:
  - `SketchUnderline`, `SketchCircle`, `SketchArrow`, `SketchSquiggle`: Hand-drawn inline SVG strokes with an optional draw-in animation.
  - `Tape`: A strip of translucent tape that pins a positioned parent.
  - `PhotoFrame`: A framed image with an ink shadow, a backing sheet, optional tape and a handwritten caption.
  - `SectionHeading`: Eyebrow, title with a heading level you choose, optional sketch underline and an actions slot.
- **Website helpers**:
  - `SiteHeader`: Top bar with logo, links, actions, a blurred sticky style after scrolling and a mobile menu. `ScrollSpy` marks the active section on one-page sites.
  - `ThemeToggle`, `IThemeService`: Light and dark switching; see [Dark Mode](#dark-mode).
  - `LinkList`, `LinkListItem`: A compact semantic list of links with metadata and truncation.
  - `CopyButton`: Copies a value, with a handwritten note, an `aria-live` announcement and a configurable fallback.
  - `Reveal`: Entrance on scroll that keeps content visible with reduced motion and before JavaScript runs.
  - `SkipLink`, `VisuallyHidden`: Keyboard and screen-reader helpers.

## Calendar Example

```razor
<MonthCalendar TItem="EventDto"
               Items="_events"
               StartSelector="e => e.Start"
               EndSelector="e => e.End"
               TitleSelector="e => e.Title"
               ToneSelector="e => e.IsPublic ? CalendarItemTone.Olive : CalendarItemTone.Lavender"
               Month="_month"
               MonthChanged="LoadMonthAsync"
               @bind-SelectedDate="_selectedDay"
               OnItemClick="OpenEvent" />
```

Use `MonthCalendar<TItem>.GetGridStart(month)` and `GetGridEndExclusive(month)` to request only the visible date range from your API.

## Installation

Add a reference to `Trazos.UI`:

```bash
dotnet add package Trazos.UI
```

Or add a project reference in your `.csproj`:

```xml
<ProjectReference Include="..\Trazos.UI\Trazos.UI.csproj" />
```

In your `_Imports.razor`:

```razor
@using Trazos.UI
@using Trazos.UI.Components
@using Trazos.UI.Layout
```

In your `index.html` or `App.razor`:

```html
<link href="_content/Trazos.UI/trazos.css" rel="stylesheet" />
<link href="{YOUR_APP_ASSEMBLY_NAME}.styles.css" rel="stylesheet" />
```

`trazos.css` is only the design tokens and shared utilities. Every component's own layout and visuals (the `AppShell` sidebar, the `DataTable` borders, and so on) live in isolated `.razor.css` files, which Blazor bundles into your *host app's* own CSS-isolation file, not into `Trazos.UI`'s. Without that second link, components mount unstyled. Replace `{YOUR_APP_ASSEMBLY_NAME}` with your app's assembly name (e.g. a project called `MyApp` generates `MyApp.styles.css`); the Blazor project template already adds this link for a new app, but it is easy to miss when a library is added to an existing one.

## Localization

Every default text of the library (the pagination summary, the empty table, the close buttons) can be set in one place. Without configuration the components keep the texts they shipped with, so an app that configures nothing sees no change.

```csharp
using Trazos.UI;
using Trazos.UI.Extensions;

builder.Services.AddTrazosUI(options =>
{
    options.Localization = TrazosLocalization.Spanish();
    options.Localization.Culture = new CultureInfo("es-CO");
});
```

`TrazosLocalization.Default()`, `TrazosLocalization.English()` and `TrazosLocalization.Spanish()` are the three complete presets, and an explicit component parameter always wins over them. The `Culture` is the culture of the app: it is the one that will drive the dates and the numbers of the culture-aware fields. The `Currency` is the ISO 4217 code of the currency the app shows amounts in (`"COP"`); when it is not set, the currency of the culture is used. The confirm and prompt dialogs keep their own texts, the compile-time defaults of their options.

The culture also changes the dates: a `DateInput` with a culture shows a text box that reads and writes the date the way the culture writes it (`27/11/2026` in `es-CO`), with the pattern of the culture as placeholder, instead of the native picker of the browser. It adds the separators while the user types and also reads the date with other separators or none, so the numeric keyboard of a phone is enough. Its calendar uses the date of the browser for today, and its title jumps to the months and the years. `DateInput` takes a `Culture` of its own, which wins over the one of the localization, and `Native` keeps the picker even with a culture. `NumberInput` reads and writes the number with the culture, so `7,5` is seven and a half in `es-CO`. Without a culture every field keeps the behavior it had: the native date picker and the current culture for the numbers.

## Dark Mode

Dark mode is opt-in, so existing apps keep their look:

```html
<html data-theme="dark">
```

To follow the system until the user chooses, load the theme script in `<head>`, as a blocking script after the `theme-color` meta tag. It applies the theme before first paint, so there is no flash of the wrong colors:

```html
<meta name="theme-color" content="#FAF7F2" />
<script src="_content/Trazos.UI/trazos-theme.js"
        data-light-color="#FAF7F2"
        data-dark-color="#1A1512"></script>
```

Then place `<ThemeToggle Label="Toggle theme" />` in `AppShell`'s `TopBar` slot, or inject `IThemeService` (`InitializeAsync()`, `SetThemeAsync(...)`) to build your own control. Both need `AddTrazosUI()`. The optional `data-storage-key`, `data-light-color`, and `data-dark-color` attributes on the script tag match `TrazosUIOptions.ThemeStorageKey`, `ThemeLightColor`, and `ThemeDarkColor`.

```razor
<AppShell>
    <TopBar>
        <ThemeToggle Label="Toggle theme" />
    </TopBar>
    <Sidebar>...</Sidebar>
    <Body>@Body</Body>
</AppShell>
```

Without that script, nothing reads `prefers-color-scheme`. Customize the palette by overriding tokens after `trazos.css`:

```css
:root { --trazos-olive: #3F7D5E; }
[data-theme="dark"] { --trazos-olive: #7CC09D; }
```

See `wwwroot/trazos.css` for the full token list.

## Font

Starting in 3.8.0, `Trazos.UI` ships **Plus Jakarta Sans** (OFL) self-hosted via `@font-face` in `trazos.css` and applies it to `body` by default. Apps that want a different font can override `--trazos-font-ui`:

```css
:root { --trazos-font-ui: 'Inter', system-ui, sans-serif; }
```

## Quick Example

```razor
<Card Class="mb-4">
    <Header>
        <h2 class="trazos-heading text-lg font-bold">My Card</h2>
    </Header>
    <ChildContent>
        <TextInput Label="Name"
                   Placeholder="Enter your full name..."
                   @bind-Value="_name" />

        <Button Variant="ButtonVariant.Primary"
                OnClick="SaveAsync"
                Class="mt-4">
            Save
        </Button>
    </ChildContent>
</Card>
```

## Upgrading to 3.0

- `SelectInput` is generic (`SelectInput<TValue>`). A select without `Value`, `ValueChanged` or `Options` can no longer infer its type: add `TValue="string"`.
- `SelectInput` with `Options` only renders its own themed list instead of a native `<select>`. With `<option>` children it stays native. Host CSS that targeted the native element inside an Options-only select needs updating.
- `DescriptionList` shows each item as a tile by default. Use `Variant="DescriptionListVariant.Plain"` for the previous label/value grid; `Bordered` only applies to `Plain`.
- Fields bound with `@bind-Value` inside an `EditForm` now show the validation message on their own. An explicit `Error` still wins.

## Browser support

Supports modern evergreen browsers as well as Safari 12+ and iOS Safari 12+.

## License

MIT
