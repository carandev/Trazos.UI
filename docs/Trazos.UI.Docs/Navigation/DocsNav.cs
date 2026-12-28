namespace Trazos.UI.Docs.Navigation;

public sealed record NavItem(string Title, string Href, string? TitleEs = null);

public sealed record NavSection(string Title, string TitleEs, IReadOnlyList<NavItem> Items);

/// <summary>
/// Single source of truth for the documentation sidebar.
/// </summary>
public static class DocsNav
{
    public static IReadOnlyList<NavSection> Sections { get; } =
    [
        new("Getting started", "Primeros pasos",
        [
            new("Introduction", "", "Introducción"),
            new("Installation", "installation", "Instalación"),
            new("Design tokens", "tokens", "Tokens de diseño"),
            new("Theming", "theming", "Temas y modo oscuro"),
            new("Localization", "localization", "Localización"),
            new("Forms and validation", "forms", "Formularios y validación"),
        ]),
        new("Actions", "Acciones",
        [
            new("Button", "components/button"),
            new("LinkButton", "components/link-button"),
            new("IconButton", "components/icon-button"),
            new("WhatsAppButton", "components/whatsapp-button"),
        ]),
        new("Display", "Visualización",
        [
            new("Badge", "components/badge"),
            new("Card", "components/card"),
            new("IconBox", "components/icon-box"),
            new("EmptyState", "components/empty-state"),
            new("ActionCard", "components/action-card"),
            new("DescriptionList", "components/description-list"),
            new("Stat", "components/stat"),
            new("Money & Number", "components/money"),
            new("WorkflowStatus", "components/workflow-status"),
            new("ProgressBar & Stepper", "components/progress"),
            new("DataTable", "components/data-table"),
            new("ActionList", "components/action-list"),
            new("MonthCalendar", "components/month-calendar"),
            new("LineChart", "components/line-chart"),
            new("BarChart", "components/bar-chart"),
            new("Timeline", "components/timeline"),
        ]),
        new("Decoration", "Decoración",
        [
            new("Sketch", "components/sketch"),
            new("Tape", "components/tape"),
            new("PhotoFrame", "components/photo-frame"),
            new("SectionHeading", "components/section-heading"),
        ]),
        new("Website helpers", "Ayudas para sitios web",
        [
            new("SiteHeader", "components/site-header"),
            new("ThemeToggle", "components/theme-toggle"),
            new("LinkList", "components/link-list"),
            new("CopyButton", "components/copy-button"),
            new("Reveal", "components/reveal"),
            new("SkipLink", "components/skip-link"),
            new("VisuallyHidden", "components/visually-hidden"),
        ]),
        new("Forms", "Formularios",
        [
            new("TextInput", "components/text-input"),
            new("NumberInput", "components/number-input"),
            new("QuantityStepper", "components/quantity-stepper"),
            new("SearchInput", "components/search-input"),
            new("DateInput", "components/date-input"),
            new("DateRangeInput", "components/date-range-input"),
            new("TextArea", "components/text-area"),
            new("SelectInput", "components/select-input"),
            new("Checkbox", "components/checkbox"),
            new("RadioGroup & CheckboxGroup", "components/choice-groups"),
            new("PhoneInput", "components/phone-input"),
            new("FileInput", "components/file-input"),
            new("Autocomplete", "components/autocomplete"),
            new("RadioCardGroup", "components/radio-card-group"),
            new("FormSection", "components/form-section"),
            new("Repeater", "components/repeater"),
            new("Form layout", "components/form-layout", "Diseño de formularios"),
            new("TrazosForm", "components/trazos-form"),
            new("FormWizard", "components/form-wizard"),
        ]),
        new("Page structure", "Estructura de página",
        [
            new("PageStack", "components/page-stack"),
            new("Stack", "components/stack"),
            new("Grid", "components/grid"),
            new("PageHeader", "components/page-header"),
            new("AuthLayout", "components/auth-layout"),
            new("Divider", "components/divider"),
            new("Print & Ribbon", "components/print", "Impresión y Ribbon"),
        ]),
        new("Navigation", "Navegación",
        [
            new("Breadcrumbs", "components/breadcrumbs"),
            new("Pagination", "components/pagination"),
            new("Tabs", "components/tabs"),
            new("AppShell", "components/app-shell"),
            new("SidebarNav", "components/sidebar-nav"),
            new("Drawer", "components/drawer"),
            new("DropdownMenu", "components/dropdown-menu"),
            new("ContextSwitcher", "components/context-switcher"),
            new("UserMenu", "components/user-menu"),
        ]),
        new("Overlays & feedback", "Superposiciones y avisos",
        [
            new("Alert", "components/alert"),
            new("Modal", "components/modal"),
            new("Confirm dialog", "components/confirm-dialog", "Diálogo de confirmación"),
            new("Toast", "components/toast"),
            new("NotificationHistory", "components/notification-history"),
            new("LoadingSpinner", "components/loading-spinner"),
            new("Skeleton", "components/skeleton"),
        ]),
    ];
}
