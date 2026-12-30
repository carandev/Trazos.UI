using System;
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;

namespace Trazos.UI;

/// <summary>
/// The default texts every Trazos UI component shows when the app does not pass its own,
/// plus the culture used to show and parse dates and numbers.
/// </summary>
/// <remarks>
/// Register it once with <c>AddTrazosUI(o =&gt; o.Localization = TrazosLocalization.Spanish())</c>.
/// An explicit component parameter always wins over these values. Without configuration
/// (<see cref="Default"/>) every component keeps the texts it shipped with.
/// </remarks>
public sealed class TrazosLocalization
{
    /// <summary>
    /// Culture used by culture-aware components (dates and numbers). <see langword="null"/> keeps
    /// their current behavior (the browser's native date picker, <see cref="CultureInfo.CurrentCulture"/>
    /// for numbers).
    /// </summary>
    public CultureInfo? Culture { get; set; }

    /// <summary>
    /// ISO 4217 code of the currency used to show amounts, such as <c>COP</c>.
    /// When the app sets none, the currency of <see cref="Culture"/> is used.
    /// </summary>
    public string? Currency { get; set; }

    // Pagination
    public string PaginationLabel { get; set; } = "Pagination";
    public string PaginationPreviousLabel { get; set; } = "Previous page";
    public string PaginationNextLabel { get; set; } = "Next page";
    /// <summary>Accessible name of a page button. {0} = page number.</summary>
    public string PaginationPageLabelFormat { get; set; } = "Page {0}";
    public string PaginationPageSizeLabel { get; set; } = "Rows per page";
    /// <summary>{0} = first row, {1} = last row, {2} = total.</summary>
    public string PaginationSummaryFormat { get; set; } = "{0}–{1} of {2}";

    // Autocomplete (free search)
    public string AutocompleteNoResultsText { get; set; } = "Sin resultados";
    public string AutocompleteSearchingText { get; set; } = "Buscando…";
    public string AutocompleteClearText { get; set; } = "Quitar selección";

    // AutocompleteSelect
    public string AutocompleteSelectNoResultsText { get; set; } = "No results";
    public string AutocompleteSelectSearchingText { get; set; } = "Searching…";
    public string AutocompleteSelectClearText { get; set; } = "Clear selection";
    /// <summary>Label of the option that creates a new item when no option matches. {0} = typed text.</summary>
    public string AutocompleteSelectCreateTextFormat { get; set; } = "Create «{0}»";
    /// <summary>Text of the create option while the new item is being created. {0} = typed text.</summary>
    public string AutocompleteSelectCreatingTextFormat { get; set; } = "Creating «{0}»…";

    // Date fields
    /// <summary>Letters of the day in the date pattern, used in the placeholder of a culture-aware date field.</summary>
    public string DatePlaceholderDay { get; set; } = "dd";
    /// <summary>Letters of the month in the date pattern, used in the placeholder of a culture-aware date field.</summary>
    public string DatePlaceholderMonth { get; set; } = "mm";
    /// <summary>Letters of the year in the date pattern, used in the placeholder of a culture-aware date field.</summary>
    public string DatePlaceholderYear { get; set; } = "yyyy";
    /// <summary>Accessible name of the button that opens the calendar of a date field, and of the calendar.</summary>
    public string DatePickerOpenLabel { get; set; } = "Choose date";
    /// <summary>Accessible name of the button that opens the month picker of a date field, and of the picker.</summary>
    public string DatePickerOpenMonthLabel { get; set; } = "Choose month";
    /// <summary>Accessible name of the previous-month button of the calendar of a date field.</summary>
    public string DatePickerPreviousMonthLabel { get; set; } = "Previous month";
    /// <summary>Accessible name of the next-month button of the calendar of a date field.</summary>
    public string DatePickerNextMonthLabel { get; set; } = "Next month";
    /// <summary>Accessible name of the previous-year button of the calendar of a date field.</summary>
    public string DatePickerPreviousYearLabel { get; set; } = "Previous year";
    /// <summary>Accessible name of the next-year button of the calendar of a date field.</summary>
    public string DatePickerNextYearLabel { get; set; } = "Next year";
    /// <summary>Text of the button that picks the current day.</summary>
    public string DatePickerTodayText { get; set; } = "Today";
    /// <summary>Text of the button that picks the current month.</summary>
    public string DatePickerThisMonthText { get; set; } = "This month";
    /// <summary>Shown when the end date of a range falls before its start date.</summary>
    public string DateRangeInvalidMessage { get; set; } = "The end date must be on or after the start date.";
    /// <summary>Accessible name of the first field of a date range.</summary>
    public string DateRangeStartLabel { get; set; } = "Start date";
    /// <summary>Accessible name of the second field of a date range.</summary>
    public string DateRangeEndLabel { get; set; } = "End date";
    /// <summary>Accessible name of the title button of the calendar that shows the months of the year.</summary>
    public string DatePickerShowMonthsLabel { get; set; } = "Choose month and year";
    /// <summary>Accessible name of the title button of the calendar that shows a block of years.</summary>
    public string DatePickerShowYearsLabel { get; set; } = "Choose year";
    /// <summary>Accessible name of the button that shows the previous block of years.</summary>
    public string DatePickerPreviousYearsLabel { get; set; } = "Previous years";
    /// <summary>Accessible name of the button that shows the next block of years.</summary>
    public string DatePickerNextYearsLabel { get; set; } = "Next years";
    /// <summary>Accessible name of the button that opens the calendar of a date range, and of the calendar.</summary>
    public string DatePickerOpenRangeLabel { get; set; } = "Choose dates";
    /// <summary>Shown in the calendar of a date range while the start date is being picked.</summary>
    public string DatePickerRangeStartHint { get; set; } = "Choose the start date.";
    /// <summary>Shown in the calendar of a date range while the end date is being picked.</summary>
    public string DatePickerRangeEndHint { get; set; } = "Choose the end date.";
    /// <summary>Accessible name of the group of shortcuts of the calendar of a date range.</summary>
    public string DatePickerPresetsLabel { get; set; } = "Quick ranges";
    /// <summary>Shown when a typed date falls before the earliest date of the field. {0} = earliest date.</summary>
    public string DateMinMessageFormat { get; set; } = "Enter a date on or after {0}.";
    /// <summary>Shown when a typed date falls after the latest date of the field. {0} = latest date.</summary>
    public string DateMaxMessageFormat { get; set; } = "Enter a date on or before {0}.";
    /// <summary>Shown when a typed date is one of the days the field does not allow.</summary>
    public string DateUnavailableMessage { get; set; } = "This date is not available.";

    // Charts and timeline
    /// <summary>Name of the button that shows the table with the data of a chart.</summary>
    public string ChartShowTableText { get; set; } = "Show table";
    /// <summary>Name of the button that hides the table with the data of a chart.</summary>
    public string ChartHideTableText { get; set; } = "Hide table";
    /// <summary>Shown by a chart when no series has a value.</summary>
    public string ChartEmptyText { get; set; } = "No data to show.";
    /// <summary>Summary of a chart for screen readers. {0} = series, {1} = categories, {2} = first category, {3} = last category.</summary>
    public string ChartSummaryFormat { get; set; } = "{0} series over {1} categories, from {2} to {3}.";
    /// <summary>Tells keyboard users how to move through a chart.</summary>
    public string ChartKeyboardHint { get; set; } = "Use the arrow keys to move through the data.";
    /// <summary>Marks a value of a chart that is not final yet, when it has no note of its own.</summary>
    public string ChartPartialText { get; set; } = "Partial value";
    /// <summary>Label of the total of a stacked bar in the tooltip.</summary>
    public string ChartTotalText { get; set; } = "Total";
    /// <summary>Accessible name of the legend of a chart.</summary>
    public string ChartLegendLabel { get; set; } = "Series";
    /// <summary>Header of the column of categories in the table of a chart.</summary>
    public string ChartCategoryLabel { get; set; } = "Category";
    /// <summary>Compact number of a chart axis in thousands. {0} = the number.</summary>
    public string ChartThousandsFormat { get; set; } = "{0}K";
    /// <summary>Compact number of a chart axis in millions. {0} = the number.</summary>
    public string ChartMillionsFormat { get; set; } = "{0}M";
    /// <summary>Compact number of a chart axis in thousands of millions. {0} = the number.</summary>
    public string ChartBillionsFormat { get; set; } = "{0}B";
    /// <summary>Dates of a timeline event with a start and an end. {0} = start, {1} = end.</summary>
    public string TimelineRangeFormat { get; set; } = "{0} – {1}";
    /// <summary>Dates of a timeline event that has not ended. {0} = start.</summary>
    public string TimelineOngoingFormat { get; set; } = "{0} – present";

    // Form fields
    public string InvalidValueMessage { get; set; } = "Enter a valid value.";
    public string InvalidDateMessage { get; set; } = "Enter a valid date.";
    public string InvalidNumberMessage { get; set; } = "Enter a valid number.";
    public string SearchLabel { get; set; } = "Search";
    public string SearchClearLabel { get; set; } = "Clear search";
    public string PhoneCountryLabel { get; set; } = "Country code";
    /// <summary>Heading of the form's validation summary.</summary>
    public string FormErrorSummaryLabel { get; set; } = "Please fix the following:";
    /// <summary>Validation summary headline when one field needs attention.</summary>
    public string FormMissingFieldsOne { get; set; } = "1 field needs attention";
    /// <summary>Validation summary headline. {0} = number of fields that need attention.</summary>
    public string FormMissingFieldsFormat { get; set; } = "{0} fields need attention";

    // QuantityStepper
    /// <summary>Accessible name of the button that subtracts one step.</summary>
    public string QuantityDecreaseLabel { get; set; } = "Decrease";
    /// <summary>Accessible name of the button that adds one step.</summary>
    public string QuantityIncreaseLabel { get; set; } = "Increase";

    // FileInput
    public string FileButtonText { get; set; } = "Choose a file";
    public string FileDropText { get; set; } = "or drag it here";
    /// <summary>{0} = file name.</summary>
    public string FileRemoveLabelFormat { get; set; } = "Remove {0}";
    /// <summary>{0} = file name, {1} = size limit.</summary>
    public string FileTooLargeMessage { get; set; } = "{0} is larger than {1}.";
    /// <summary>{0} = file name.</summary>
    public string FileNotAcceptedMessage { get; set; } = "{0} is not an accepted file type.";
    /// <summary>{0} = file name, {1} = file limit.</summary>
    public string FileTooManyMessage { get; set; } = "{0} was not added: the limit is {1} files.";

    // Repeater
    public string RepeaterAddText { get; set; } = "Add row";
    /// <summary>{0} = row number.</summary>
    public string RepeaterRemoveLabelFormat { get; set; } = "Remove row {0}";

    // DataTable
    public string TableActionsLabel { get; set; } = "Actions";
    public string TableEmptyMessage { get; set; } = "No hay registros disponibles.";

    // MonthCalendar
    public string CalendarTodayText { get; set; } = "Hoy";
    public string CalendarPreviousMonthText { get; set; } = "Mes anterior";
    public string CalendarNextMonthText { get; set; } = "Mes siguiente";
    /// <summary>{0} = number of hidden events.</summary>
    public string CalendarMoreTextFormat { get; set; } = "+{0} más";

    // Navigation and structure
    public string BreadcrumbsLabel { get; set; } = "Breadcrumb";
    public string BackLabel { get; set; } = "Back";
    public string StepperCompletedLabel { get; set; } = "Completed";
    public string ShellNavigationLabel { get; set; } = "Navegación principal";
    public string ShellOpenMenuLabel { get; set; } = "Abrir menú de navegación";
    /// <summary>{0} = environment name.</summary>
    public string ShellEnvironmentBadgeFormat { get; set; } = "Running in {0} mode";

    // Menus
    /// <summary>Accessible name of the trigger of a row-actions menu.</summary>
    public string RowActionsLabel { get; set; } = "More actions";
    /// <summary>Accessible name of the user menu trigger.</summary>
    public string UserMenuLabel { get; set; } = "User menu";

    // Context switcher
    /// <summary>Accessible name of the context selector.</summary>
    public string ContextSwitcherLabel { get; set; } = "Active context";
    /// <summary>Text shown while no context is selected.</summary>
    public string ContextSwitcherPlaceholder { get; set; } = "Select…";
    /// <summary>Accessible name of the filter box of a long list of contexts.</summary>
    public string ContextSwitcherFilterLabel { get; set; } = "Filter contexts";
    /// <summary>Placeholder of the filter box of a long list of contexts.</summary>
    public string ContextSwitcherFilterPlaceholder { get; set; } = "Type to filter…";

    // Feedback and overlays
    public string AlertDismissLabel { get; set; } = "Dismiss";
    public string ToastCloseLabel { get; set; } = "Cerrar notificación";
    /// <summary>Screen-reader name of a success notification in the history.</summary>
    public string ToastSuccessLabel { get; set; } = "Success";
    /// <summary>Screen-reader name of an error notification in the history.</summary>
    public string ToastErrorLabel { get; set; } = "Error";
    /// <summary>Screen-reader name of a warning notification in the history.</summary>
    public string ToastWarningLabel { get; set; } = "Warning";
    /// <summary>Screen-reader name of an information notification in the history.</summary>
    public string ToastInfoLabel { get; set; } = "Information";
    /// <summary>Heading of the notification history.</summary>
    public string NotificationHistoryTitle { get; set; } = "Notifications";
    /// <summary>Shown when the notification history is empty.</summary>
    public string NotificationHistoryEmptyText { get; set; } = "No notifications yet.";
    /// <summary>Text of the button that empties the notification history.</summary>
    public string NotificationHistoryClearText { get; set; } = "Clear all";
    /// <summary>Text of the previous-step button of a form wizard.</summary>
    public string WizardBackText { get; set; } = "Back";
    /// <summary>Text of the next-step button of a form wizard.</summary>
    public string WizardNextText { get; set; } = "Next";
    /// <summary>Text of the last button of a form wizard.</summary>
    public string WizardFinishText { get; set; } = "Finish";
    public string DrawerCloseLabel { get; set; } = "Cerrar menú";
    /// <summary>Accessible name of the mobile navigation drawer of the app shell.</summary>
    public string DrawerNavigationLabel { get; set; } = "Menú de navegación";
    public string ModalCloseLabel { get; set; } = "Cerrar";
    public string WhatsAppTitle { get; set; } = "Enviar mensaje por WhatsApp";

    // ConfirmDialog (typed confirmation / delete)
    /// <summary>Label of the confirmation text field. {0} = required text.</summary>
    public string ConfirmTypeTextLabelFormat { get; set; } = "Type {0} to confirm";
    /// <summary>Default title for ConfirmDeleteAsync. {0} = item name.</summary>
    public string ConfirmDeleteTitleFormat { get; set; } = "Delete {0}?";
    /// <summary>Default message for ConfirmDeleteAsync. {0} = item name.</summary>
    public string ConfirmDeleteMessageFormat { get; set; } = "This will permanently delete {0}. This action cannot be undone.";
    /// <summary>Default confirm button text for ConfirmDeleteAsync.</summary>
    public string ConfirmDeleteButtonText { get; set; } = "Delete";
    /// <summary>Default cancel button text for ConfirmDeleteAsync.</summary>
    public string ConfirmCancelButtonText { get; set; } = "Cancel";

    // ConfirmDialog and PromptDialog defaults
    public string ConfirmDialogTitle { get; set; } = "Confirmar acción";
    public string ConfirmDialogConfirmText { get; set; } = "Confirmar";
    public string ConfirmDialogCancelText { get; set; } = "Cancelar";
    public string PromptDialogTitle { get; set; } = "Confirm action";
    public string PromptDialogInputLabel { get; set; } = "Reason";
    public string PromptDialogConfirmText { get; set; } = "Confirm";
    public string PromptDialogCancelText { get; set; } = "Cancel";
    public string PromptDialogRequiredMessage { get; set; } = "This field is required.";
    /// <summary>Shown when the prompt text is shorter than MinLength. {0} = MinLength.</summary>
    public string PromptDialogMinLengthMessage { get; set; } = "Write at least {0} characters.";

    /// <summary>
    /// The texts Trazos UI shipped with (mostly English, a few Spanish). Used when the app does not
    /// configure a localization, so existing apps see no change.
    /// </summary>
    public static TrazosLocalization Default() => new();

    /// <summary>Every text in English.</summary>
    public static TrazosLocalization English() => new()
    {
        AutocompleteNoResultsText = "No results",
        AutocompleteSearchingText = "Searching…",
        AutocompleteClearText = "Clear selection",
        TableEmptyMessage = "No records available.",
        CalendarTodayText = "Today",
        CalendarPreviousMonthText = "Previous month",
        CalendarNextMonthText = "Next month",
        CalendarMoreTextFormat = "+{0} more",
        ShellNavigationLabel = "Main navigation",
        ShellOpenMenuLabel = "Open navigation menu",
        ToastCloseLabel = "Close notification",
        DrawerCloseLabel = "Close menu",
        DrawerNavigationLabel = "Navigation menu",
        ModalCloseLabel = "Close",
        WhatsAppTitle = "Send a WhatsApp message",
        ConfirmDialogTitle = "Confirm action",
        ConfirmDialogConfirmText = "Confirm",
        ConfirmDialogCancelText = "Cancel",
    };

    /// <summary>Every text in neutral Spanish.</summary>
    public static TrazosLocalization Spanish() => new()
    {
        PaginationLabel = "Paginación",
        PaginationPreviousLabel = "Página anterior",
        PaginationNextLabel = "Página siguiente",
        PaginationPageLabelFormat = "Página {0}",
        PaginationPageSizeLabel = "Filas por página",
        PaginationSummaryFormat = "{0}–{1} de {2}",
        AutocompleteSelectNoResultsText = "Sin resultados",
        AutocompleteSelectSearchingText = "Buscando…",
        AutocompleteSelectClearText = "Quitar selección",
        AutocompleteSelectCreateTextFormat = "Crear «{0}»",
        AutocompleteSelectCreatingTextFormat = "Creando «{0}»…",
        DatePlaceholderYear = "aaaa",
        DatePickerOpenLabel = "Elegir fecha",
        DatePickerOpenMonthLabel = "Elegir mes",
        DatePickerPreviousMonthLabel = "Mes anterior",
        DatePickerNextMonthLabel = "Mes siguiente",
        DatePickerPreviousYearLabel = "Año anterior",
        DatePickerNextYearLabel = "Año siguiente",
        DatePickerTodayText = "Hoy",
        DatePickerThisMonthText = "Este mes",
        DateRangeInvalidMessage = "La fecha final debe ser igual o posterior a la inicial.",
        DateRangeStartLabel = "Fecha de inicio",
        DateRangeEndLabel = "Fecha final",
        DatePickerShowMonthsLabel = "Elegir mes y año",
        DatePickerShowYearsLabel = "Elegir año",
        DatePickerPreviousYearsLabel = "Años anteriores",
        DatePickerNextYearsLabel = "Años siguientes",
        DatePickerOpenRangeLabel = "Elegir fechas",
        DatePickerRangeStartHint = "Elige la fecha de inicio.",
        DatePickerRangeEndHint = "Elige la fecha final.",
        DatePickerPresetsLabel = "Rangos rápidos",
        DateMinMessageFormat = "Ingresa una fecha igual o posterior a {0}.",
        DateMaxMessageFormat = "Ingresa una fecha igual o anterior a {0}.",
        DateUnavailableMessage = "Esta fecha no está disponible.",
        ChartShowTableText = "Ver tabla",
        ChartHideTableText = "Ocultar tabla",
        ChartEmptyText = "No hay datos para mostrar.",
        ChartSummaryFormat = "{0} series en {1} categorías, de {2} a {3}.",
        ChartKeyboardHint = "Usa las flechas para recorrer los datos.",
        ChartPartialText = "Valor parcial",
        ChartTotalText = "Total",
        ChartLegendLabel = "Series",
        ChartCategoryLabel = "Categoría",
        ChartThousandsFormat = "{0} mil",
        ChartMillionsFormat = "{0} M",
        ChartBillionsFormat = "{0} mil M",
        TimelineRangeFormat = "{0} – {1}",
        TimelineOngoingFormat = "Desde {0} hasta hoy",
        InvalidValueMessage = "Ingresa un valor válido.",
        InvalidDateMessage = "Ingresa una fecha válida.",
        InvalidNumberMessage = "Ingresa un número válido.",
        SearchLabel = "Buscar",
        SearchClearLabel = "Limpiar búsqueda",
        PhoneCountryLabel = "Código de país",
        FormErrorSummaryLabel = "Corrige lo siguiente:",
        FormMissingFieldsOne = "Falta 1 campo",
        FormMissingFieldsFormat = "Faltan {0} campos",
        QuantityDecreaseLabel = "Disminuir",
        QuantityIncreaseLabel = "Aumentar",
        FileButtonText = "Elegir un archivo",
        FileDropText = "o arrástralo aquí",
        FileRemoveLabelFormat = "Quitar {0}",
        FileTooLargeMessage = "{0} supera {1}.",
        FileNotAcceptedMessage = "{0} no es un tipo de archivo permitido.",
        FileTooManyMessage = "{0} no se agregó: el límite es de {1} archivos.",
        RepeaterAddText = "Agregar fila",
        RepeaterRemoveLabelFormat = "Quitar fila {0}",
        TableActionsLabel = "Acciones",
        BreadcrumbsLabel = "Ruta de navegación",
        BackLabel = "Volver",
        StepperCompletedLabel = "Completado",
        ShellEnvironmentBadgeFormat = "Ejecutando en modo {0}",
        AlertDismissLabel = "Descartar",
        ToastSuccessLabel = "Éxito",
        ToastErrorLabel = "Error",
        ToastWarningLabel = "Advertencia",
        ToastInfoLabel = "Información",
        NotificationHistoryTitle = "Notificaciones",
        NotificationHistoryEmptyText = "Aún no hay notificaciones.",
        NotificationHistoryClearText = "Borrar todo",
        WizardBackText = "Atrás",
        WizardNextText = "Siguiente",
        WizardFinishText = "Finalizar",
        RowActionsLabel = "Más acciones",
        UserMenuLabel = "Menú de usuario",
        ContextSwitcherLabel = "Contexto activo",
        ContextSwitcherPlaceholder = "Selecciona…",
        ContextSwitcherFilterLabel = "Filtrar contextos",
        ContextSwitcherFilterPlaceholder = "Escribe para filtrar…",
        ConfirmTypeTextLabelFormat = "Escribe {0} para confirmar",
        ConfirmDeleteTitleFormat = "¿Eliminar {0}?",
        ConfirmDeleteMessageFormat = "Esto eliminará permanentemente {0}. Esta acción no se puede deshacer.",
        ConfirmDeleteButtonText = "Eliminar",
        ConfirmCancelButtonText = "Cancelar",
        PromptDialogTitle = "Confirmar acción",
        PromptDialogInputLabel = "Motivo",
        PromptDialogConfirmText = "Confirmar",
        PromptDialogCancelText = "Cancelar",
        PromptDialogRequiredMessage = "Este campo es obligatorio.",
        PromptDialogMinLengthMessage = "Escribe al menos {0} caracteres.",
    };

    /// <summary>
    /// The localization registered by <c>AddTrazosUI</c>, or <see cref="Default"/> when the app did not
    /// register one (components keep working without <c>AddTrazosUI</c>).
    /// </summary>
    internal static TrazosLocalization Resolve(IServiceProvider? services) =>
        services?.GetService<TrazosLocalization>() ?? Shared;

    private static readonly TrazosLocalization Shared = Default();
}
