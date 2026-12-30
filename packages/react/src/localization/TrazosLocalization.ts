/**
 * Every default text the React components show when the app does not pass its
 * own. Mirrors the Blazor `TrazosLocalization` class key by key (the keys are
 * the camelCase of its properties), so the same wording can be used in both
 * stacks.
 *
 * Register the texts once, at the root of the app:
 *
 * ```tsx
 * <TrazosLocalizationProvider localization={localizationEs} locale="es-CO">
 *   <App />
 * </TrazosLocalizationProvider>
 * ```
 *
 * Without a provider every component keeps the text it shipped with.
 */
export interface TrazosLocalization {
  // Pagination
  /** Accessible name of the navigation landmark. */
  paginationLabel: string;
  /** Accessible name of the previous-page button. */
  paginationPreviousLabel: string;
  /** Accessible name of the next-page button. */
  paginationNextLabel: string;
  /** Accessible name of a page button. `{0}` is the page number. */
  paginationPageLabelFormat: string;
  /** Label of the page-size selector. */
  paginationPageSizeLabel: string;
  /** Summary text. `{0}` is the first item, `{1}` the last and `{2}` the total. */
  paginationSummaryFormat: string;

  // Autocomplete (free search)
  /** Shown when the search returns nothing. */
  autocompleteNoResultsText: string;
  /** Shown while the search runs. */
  autocompleteSearchingText: string;
  /** Accessible name of the button that clears the selection. */
  autocompleteClearText: string;

  // AutocompleteSelect
  /** Shown when the search returns nothing. */
  autocompleteSelectNoResultsText: string;
  /** Shown while the search runs. */
  autocompleteSelectSearchingText: string;
  /** Accessible name of the button that clears the selection. */
  autocompleteSelectClearText: string;
  /** Label of the option that creates a new item when no option matches. `{0}` is the typed text. */
  autocompleteSelectCreateTextFormat: string;
  /** Text of the create option while the new item is being created. `{0}` is the typed text. */
  autocompleteSelectCreatingTextFormat: string;

  // Date fields
  /** Letters of the day in the date pattern, used in the placeholder of a culture-aware date field. */
  datePlaceholderDay: string;
  /** Letters of the month in the date pattern, used in the placeholder of a culture-aware date field. */
  datePlaceholderMonth: string;
  /** Letters of the year in the date pattern, used in the placeholder of a culture-aware date field. */
  datePlaceholderYear: string;
  /** Accessible name of the button that opens the calendar of a date field, and of the calendar. */
  datePickerOpenLabel: string;
  /** Accessible name of the button that opens the month picker of a date field, and of the picker. */
  datePickerOpenMonthLabel: string;
  /** Accessible name of the previous-month button of the calendar of a date field. */
  datePickerPreviousMonthLabel: string;
  /** Accessible name of the next-month button of the calendar of a date field. */
  datePickerNextMonthLabel: string;
  /** Accessible name of the previous-year button of the calendar of a date field. */
  datePickerPreviousYearLabel: string;
  /** Accessible name of the next-year button of the calendar of a date field. */
  datePickerNextYearLabel: string;
  /** Text of the button that picks the current day. */
  datePickerTodayText: string;
  /** Text of the button that picks the current month. */
  datePickerThisMonthText: string;
  /** Shown when the end date of a range falls before its start date. */
  dateRangeInvalidMessage: string;
  /** Accessible name of the first field of a date range. */
  dateRangeStartLabel: string;
  /** Accessible name of the second field of a date range. */
  dateRangeEndLabel: string;
  /** Accessible name of the title button of the calendar that shows the months of the year. */
  datePickerShowMonthsLabel: string;
  /** Accessible name of the title button of the calendar that shows a block of years. */
  datePickerShowYearsLabel: string;
  /** Accessible name of the button that shows the previous block of years. */
  datePickerPreviousYearsLabel: string;
  /** Accessible name of the button that shows the next block of years. */
  datePickerNextYearsLabel: string;
  /** Accessible name of the button that opens the calendar of a date range, and of the calendar. */
  datePickerOpenRangeLabel: string;
  /** Shown in the calendar of a date range while the start date is being picked. */
  datePickerRangeStartHint: string;
  /** Shown in the calendar of a date range while the end date is being picked. */
  datePickerRangeEndHint: string;
  /** Accessible name of the group of shortcuts of the calendar of a date range. */
  datePickerPresetsLabel: string;
  /** Shown when a typed date falls before the earliest date of the field. {0} = earliest date. */
  dateMinMessageFormat: string;
  /** Shown when a typed date falls after the latest date of the field. {0} = latest date. */
  dateMaxMessageFormat: string;
  /** Shown when a typed date is one of the days the field does not allow. */
  dateUnavailableMessage: string;

  // Charts and timeline
  /** Name of the button that shows the table with the data of a chart. */
  chartShowTableText: string;
  /** Name of the button that hides the table with the data of a chart. */
  chartHideTableText: string;
  /** Shown by a chart when no series has a value. */
  chartEmptyText: string;
  /** Summary of a chart for screen readers. {0} = series, {1} = categories, {2} = first category, {3} = last category. */
  chartSummaryFormat: string;
  /** Tells keyboard users how to move through a chart. */
  chartKeyboardHint: string;
  /** Marks a value of a chart that is not final yet, when it has no note of its own. */
  chartPartialText: string;
  /** Label of the total of a stacked bar in the tooltip. */
  chartTotalText: string;
  /** Accessible name of the legend of a chart. */
  chartLegendLabel: string;
  /** Header of the column of categories in the table of a chart. */
  chartCategoryLabel: string;
  /** Compact number of a chart axis in thousands. {0} = the number. */
  chartThousandsFormat: string;
  /** Compact number of a chart axis in millions. {0} = the number. */
  chartMillionsFormat: string;
  /** Compact number of a chart axis in thousands of millions. {0} = the number. */
  chartBillionsFormat: string;
  /** Dates of a timeline event with a start and an end. {0} = start, {1} = end. */
  timelineRangeFormat: string;
  /** Dates of a timeline event that has not ended. {0} = start. */
  timelineOngoingFormat: string;

  // Form fields
  /** Shown when the typed text is not a valid value. */
  invalidValueMessage: string;
  /** Shown when the typed text is not a valid date. */
  invalidDateMessage: string;
  /** Shown when the typed text is not a valid number. */
  invalidNumberMessage: string;
  /** Accessible name of the search field when it has no visible label. */
  searchLabel: string;
  /** Accessible name of the button that clears the search. */
  searchClearLabel: string;
  /** Accessible name of the country-code selector. */
  phoneCountryLabel: string;

  // QuantityStepper
  /** Accessible name of the button that subtracts one step. */
  quantityDecreaseLabel: string;
  /** Accessible name of the button that adds one step. */
  quantityIncreaseLabel: string;

  // FileInput
  /** Bold call to action in the drop zone. */
  fileButtonText: string;
  /** Text after the call to action. */
  fileDropText: string;
  /** Accessible name of each remove button. `{0}` is the file name. */
  fileRemoveLabelFormat: string;
  /** `{0}` is the file name and `{1}` the size limit. */
  fileTooLargeMessage: string;
  /** `{0}` is the file name. */
  fileNotAcceptedMessage: string;
  /** `{0}` is the file name and `{1}` the file limit. */
  fileTooManyMessage: string;

  // Repeater
  /** Text of the button that adds a row. */
  repeaterAddText: string;
  /** Accessible name of each remove button. `{0}` is the row number. */
  repeaterRemoveLabelFormat: string;

  // DataTable
  /** Screen-reader name of the row-actions column. */
  tableActionsLabel: string;
  /** Shown when the table has no rows. */
  tableEmptyMessage: string;

  // MonthCalendar
  /** Text of the button that jumps to today. */
  calendarTodayText: string;
  /** Accessible name of the previous-month button. */
  calendarPreviousMonthText: string;
  /** Accessible name of the next-month button. */
  calendarNextMonthText: string;
  /** Shown when a day has more items than fit. `{0}` is the number of hidden items. */
  calendarMoreTextFormat: string;

  // Navigation and structure
  /** Accessible name of the breadcrumb landmark. */
  breadcrumbsLabel: string;
  /** Text of the back link. */
  backLabel: string;
  /** Screen-reader text added to completed steps. */
  stepperCompletedLabel: string;
  /** Accessible name of the sidebar landmark. */
  shellNavigationLabel: string;
  /** Accessible name of the button that opens the mobile drawer. */
  shellOpenMenuLabel: string;
  /** Title of the environment badge. `{0}` is the environment name. */
  shellEnvironmentBadgeFormat: string;

  // Menus
  /** Accessible name of the trigger of a row-actions menu. */
  rowActionsLabel: string;
  /** Accessible name of the user menu trigger. */
  userMenuLabel: string;

  // Context switcher
  /** Accessible name of the context selector. */
  contextSwitcherLabel: string;
  /** Text shown while no context is selected. */
  contextSwitcherPlaceholder: string;
  /** Accessible name of the filter box of a long list of contexts. */
  contextSwitcherFilterLabel: string;
  /** Placeholder of the filter box of a long list of contexts. */
  contextSwitcherFilterPlaceholder: string;

  // Feedback and overlays
  /** Accessible name of the alert's dismiss button. */
  alertDismissLabel: string;
  /** Accessible name of the toast's dismiss button. */
  toastCloseLabel: string;
  /** Screen-reader name of a success notification in the history. */
  toastSuccessLabel: string;
  /** Screen-reader name of an error notification in the history. */
  toastErrorLabel: string;
  /** Screen-reader name of a warning notification in the history. */
  toastWarningLabel: string;
  /** Screen-reader name of an information notification in the history. */
  toastInfoLabel: string;
  /** Heading of the notification history. */
  notificationHistoryTitle: string;
  /** Shown when the notification history is empty. */
  notificationHistoryEmptyText: string;
  /** Text of the button that empties the notification history. */
  notificationHistoryClearText: string;
  /** Text of the previous-step button of a form wizard. */
  wizardBackText: string;
  /** Text of the next-step button of a form wizard. */
  wizardNextText: string;
  /** Text of the last button of a form wizard. */
  wizardFinishText: string;
  /** Accessible name of the drawer's close button. */
  drawerCloseLabel: string;
  /** Accessible name of the mobile navigation drawer of the app shell. */
  drawerNavigationLabel: string;
  /** Accessible name of the modal's close button. */
  modalCloseLabel: string;
  /** Title of the WhatsApp link. */
  whatsAppTitle: string;

  // ConfirmDialog (typed confirmation / delete)
  /** Label of the confirmation text field. `{0}` is the required text. */
  confirmTypeTextLabelFormat: string;
  /** Default title for `useConfirmDelete`. `{0}` is the item name. */
  confirmDeleteTitleFormat: string;
  /** Default message for `useConfirmDelete`. `{0}` is the item name. */
  confirmDeleteMessageFormat: string;
  /** Default confirm button text for `useConfirmDelete`. */
  confirmDeleteButtonText: string;
  /** Default cancel button text for `useConfirmDelete`. */
  confirmCancelButtonText: string;

  // ConfirmDialog and PromptDialog defaults
  /** Default title for `useConfirm`. */
  confirmDialogTitle: string;
  /** Default confirm button text for `useConfirm`. */
  confirmDialogConfirmText: string;
  /** Default cancel button text for `useConfirm`. */
  confirmDialogCancelText: string;
  /** Default title for `usePrompt`. */
  promptDialogTitle: string;
  /** Default field label for `usePrompt`. */
  promptDialogInputLabel: string;
  /** Default confirm button text for `usePrompt`. */
  promptDialogConfirmText: string;
  /** Default cancel button text for `usePrompt`. */
  promptDialogCancelText: string;
  /** Default required validation message for `usePrompt`. */
  promptDialogRequiredMessage: string;
  /** Default minimum-length validation message for `usePrompt`. `{0}` is `minLength`. */
  promptDialogMinLengthMessage: string;

  // Forms
  /** Heading of the validation summary of `TrazosForm`. */
  formErrorSummaryLabel: string;
  /** Validation summary headline when one field needs attention. */
  formMissingFieldsOne: string;
  /** Validation summary headline. {0} = number of fields that need attention. */
  formMissingFieldsFormat: string;
}

/**
 * The texts the library shipped with (mostly English, a few Spanish). Used when
 * the app does not configure a localization, so existing apps see no change.
 */
export const localizationDefault: TrazosLocalization = {
  paginationLabel: 'Pagination',
  paginationPreviousLabel: 'Previous page',
  paginationNextLabel: 'Next page',
  paginationPageLabelFormat: 'Page {0}',
  paginationPageSizeLabel: 'Rows per page',
  paginationSummaryFormat: '{0}–{1} of {2}',

  autocompleteNoResultsText: 'Sin resultados',
  autocompleteSearchingText: 'Buscando…',
  autocompleteClearText: 'Quitar selección',

  autocompleteSelectNoResultsText: 'No results',
  autocompleteSelectSearchingText: 'Searching…',
  autocompleteSelectClearText: 'Clear selection',
  autocompleteSelectCreateTextFormat: 'Create «{0}»',
  autocompleteSelectCreatingTextFormat: 'Creating «{0}»…',

  datePlaceholderDay: 'dd',
  datePlaceholderMonth: 'mm',
  datePlaceholderYear: 'yyyy',
  datePickerOpenLabel: 'Choose date',
  datePickerOpenMonthLabel: 'Choose month',
  datePickerPreviousMonthLabel: 'Previous month',
  datePickerNextMonthLabel: 'Next month',
  datePickerPreviousYearLabel: 'Previous year',
  datePickerNextYearLabel: 'Next year',
  datePickerTodayText: 'Today',
  datePickerThisMonthText: 'This month',
  dateRangeInvalidMessage: 'The end date must be on or after the start date.',
  dateRangeStartLabel: 'Start date',
  dateRangeEndLabel: 'End date',
  datePickerShowMonthsLabel: 'Choose month and year',
  datePickerShowYearsLabel: 'Choose year',
  datePickerPreviousYearsLabel: 'Previous years',
  datePickerNextYearsLabel: 'Next years',
  datePickerOpenRangeLabel: 'Choose dates',
  datePickerRangeStartHint: 'Choose the start date.',
  datePickerRangeEndHint: 'Choose the end date.',
  datePickerPresetsLabel: 'Quick ranges',
  dateMinMessageFormat: 'Enter a date on or after {0}.',
  dateMaxMessageFormat: 'Enter a date on or before {0}.',
  dateUnavailableMessage: 'This date is not available.',
  chartShowTableText: 'Show table',
  chartHideTableText: 'Hide table',
  chartEmptyText: 'No data to show.',
  chartSummaryFormat: '{0} series over {1} categories, from {2} to {3}.',
  chartKeyboardHint: 'Use the arrow keys to move through the data.',
  chartPartialText: 'Partial value',
  chartTotalText: 'Total',
  chartLegendLabel: 'Series',
  chartCategoryLabel: 'Category',
  chartThousandsFormat: '{0}K',
  chartMillionsFormat: '{0}M',
  chartBillionsFormat: '{0}B',
  timelineRangeFormat: '{0} – {1}',
  timelineOngoingFormat: '{0} – present',

  invalidValueMessage: 'Enter a valid value.',
  invalidDateMessage: 'Enter a valid date.',
  invalidNumberMessage: 'Enter a valid number.',
  searchLabel: 'Search',
  searchClearLabel: 'Clear search',
  phoneCountryLabel: 'Country code',
  quantityDecreaseLabel: 'Decrease',
  quantityIncreaseLabel: 'Increase',

  fileButtonText: 'Choose a file',
  fileDropText: 'or drag it here',
  fileRemoveLabelFormat: 'Remove {0}',
  fileTooLargeMessage: '{0} is larger than {1}.',
  fileNotAcceptedMessage: '{0} is not an accepted file type.',
  fileTooManyMessage: '{0} was not added: the limit is {1} files.',

  repeaterAddText: 'Add row',
  repeaterRemoveLabelFormat: 'Remove row {0}',

  tableActionsLabel: 'Actions',
  tableEmptyMessage: 'No hay registros disponibles.',

  calendarTodayText: 'Hoy',
  calendarPreviousMonthText: 'Mes anterior',
  calendarNextMonthText: 'Mes siguiente',
  calendarMoreTextFormat: '+{0} más',

  breadcrumbsLabel: 'Breadcrumb',
  backLabel: 'Back',
  stepperCompletedLabel: 'Completed',
  shellNavigationLabel: 'Navegación principal',
  shellOpenMenuLabel: 'Abrir menú de navegación',
  shellEnvironmentBadgeFormat: 'Running in {0} mode',

  rowActionsLabel: 'More actions',
  userMenuLabel: 'User menu',

  contextSwitcherLabel: 'Active context',
  contextSwitcherPlaceholder: 'Select…',
  contextSwitcherFilterLabel: 'Filter contexts',
  contextSwitcherFilterPlaceholder: 'Type to filter…',

  alertDismissLabel: 'Dismiss',
  toastCloseLabel: 'Cerrar notificación',
  toastSuccessLabel: 'Success',
  toastErrorLabel: 'Error',
  toastWarningLabel: 'Warning',
  toastInfoLabel: 'Information',
  notificationHistoryTitle: 'Notifications',
  notificationHistoryEmptyText: 'No notifications yet.',
  notificationHistoryClearText: 'Clear all',
  wizardBackText: 'Back',
  wizardNextText: 'Next',
  wizardFinishText: 'Finish',
  drawerCloseLabel: 'Cerrar menú',
  drawerNavigationLabel: 'Menú de navegación',
  modalCloseLabel: 'Cerrar',
  whatsAppTitle: 'Enviar mensaje por WhatsApp',

  formErrorSummaryLabel: 'Please fix the following:',
  formMissingFieldsOne: '1 field needs attention',
  formMissingFieldsFormat: '{0} fields need attention',

  confirmTypeTextLabelFormat: 'Type {0} to confirm',
  confirmDeleteTitleFormat: 'Delete {0}?',
  confirmDeleteMessageFormat: 'This will permanently delete {0}. This action cannot be undone.',
  confirmDeleteButtonText: 'Delete',
  confirmCancelButtonText: 'Cancel',

  confirmDialogTitle: 'Confirmar acción',
  confirmDialogConfirmText: 'Confirmar',
  confirmDialogCancelText: 'Cancelar',
  promptDialogTitle: 'Confirm action',
  promptDialogInputLabel: 'Reason',
  promptDialogConfirmText: 'Confirm',
  promptDialogCancelText: 'Cancel',
  promptDialogRequiredMessage: 'This field is required.',
  promptDialogMinLengthMessage: 'Write at least {0} characters.',
};

/** Every text in English. */
export const localizationEn: TrazosLocalization = {
  ...localizationDefault,
  autocompleteNoResultsText: 'No results',
  autocompleteSearchingText: 'Searching…',
  autocompleteClearText: 'Clear selection',
  tableEmptyMessage: 'No records available.',
  calendarTodayText: 'Today',
  calendarPreviousMonthText: 'Previous month',
  calendarNextMonthText: 'Next month',
  calendarMoreTextFormat: '+{0} more',
  shellNavigationLabel: 'Main navigation',
  shellOpenMenuLabel: 'Open navigation menu',
  toastCloseLabel: 'Close notification',
  drawerCloseLabel: 'Close menu',
  drawerNavigationLabel: 'Navigation menu',
  modalCloseLabel: 'Close',
  whatsAppTitle: 'Send a WhatsApp message',
  confirmDialogTitle: 'Confirm action',
  confirmDialogConfirmText: 'Confirm',
  confirmDialogCancelText: 'Cancel',
};

/** Every text in neutral Spanish. */
export const localizationEs: TrazosLocalization = {
  ...localizationDefault,
  paginationLabel: 'Paginación',
  paginationPreviousLabel: 'Página anterior',
  paginationNextLabel: 'Página siguiente',
  paginationPageLabelFormat: 'Página {0}',
  paginationPageSizeLabel: 'Filas por página',
  paginationSummaryFormat: '{0}–{1} de {2}',
  autocompleteSelectNoResultsText: 'Sin resultados',
  autocompleteSelectSearchingText: 'Buscando…',
  autocompleteSelectClearText: 'Quitar selección',
  autocompleteSelectCreateTextFormat: 'Crear «{0}»',
  autocompleteSelectCreatingTextFormat: 'Creando «{0}»…',
  datePlaceholderYear: 'aaaa',
  datePickerOpenLabel: 'Elegir fecha',
  datePickerOpenMonthLabel: 'Elegir mes',
  datePickerPreviousMonthLabel: 'Mes anterior',
  datePickerNextMonthLabel: 'Mes siguiente',
  datePickerPreviousYearLabel: 'Año anterior',
  datePickerNextYearLabel: 'Año siguiente',
  datePickerTodayText: 'Hoy',
  datePickerThisMonthText: 'Este mes',
  dateRangeInvalidMessage: 'La fecha final debe ser igual o posterior a la inicial.',
  dateRangeStartLabel: 'Fecha de inicio',
  dateRangeEndLabel: 'Fecha final',
  datePickerShowMonthsLabel: 'Elegir mes y año',
  datePickerShowYearsLabel: 'Elegir año',
  datePickerPreviousYearsLabel: 'Años anteriores',
  datePickerNextYearsLabel: 'Años siguientes',
  datePickerOpenRangeLabel: 'Elegir fechas',
  datePickerRangeStartHint: 'Elige la fecha de inicio.',
  datePickerRangeEndHint: 'Elige la fecha final.',
  datePickerPresetsLabel: 'Rangos rápidos',
  dateMinMessageFormat: 'Ingresa una fecha igual o posterior a {0}.',
  dateMaxMessageFormat: 'Ingresa una fecha igual o anterior a {0}.',
  dateUnavailableMessage: 'Esta fecha no está disponible.',
  chartShowTableText: 'Ver tabla',
  chartHideTableText: 'Ocultar tabla',
  chartEmptyText: 'No hay datos para mostrar.',
  chartSummaryFormat: '{0} series en {1} categorías, de {2} a {3}.',
  chartKeyboardHint: 'Usa las flechas para recorrer los datos.',
  chartPartialText: 'Valor parcial',
  chartTotalText: 'Total',
  chartLegendLabel: 'Series',
  chartCategoryLabel: 'Categoría',
  chartThousandsFormat: '{0} mil',
  chartMillionsFormat: '{0} M',
  chartBillionsFormat: '{0} mil M',
  timelineRangeFormat: '{0} – {1}',
  timelineOngoingFormat: 'Desde {0} hasta hoy',
  invalidValueMessage: 'Ingresa un valor válido.',
  invalidDateMessage: 'Ingresa una fecha válida.',
  invalidNumberMessage: 'Ingresa un número válido.',
  searchLabel: 'Buscar',
  searchClearLabel: 'Limpiar búsqueda',
  phoneCountryLabel: 'Código de país',
  quantityDecreaseLabel: 'Disminuir',
  quantityIncreaseLabel: 'Aumentar',
  fileButtonText: 'Elegir un archivo',
  fileDropText: 'o arrástralo aquí',
  fileRemoveLabelFormat: 'Quitar {0}',
  fileTooLargeMessage: '{0} supera {1}.',
  fileNotAcceptedMessage: '{0} no es un tipo de archivo permitido.',
  fileTooManyMessage: '{0} no se agregó: el límite es de {1} archivos.',
  repeaterAddText: 'Agregar fila',
  repeaterRemoveLabelFormat: 'Quitar fila {0}',
  tableActionsLabel: 'Acciones',
  breadcrumbsLabel: 'Ruta de navegación',
  backLabel: 'Volver',
  stepperCompletedLabel: 'Completado',
  shellEnvironmentBadgeFormat: 'Ejecutando en modo {0}',
  alertDismissLabel: 'Descartar',
  toastSuccessLabel: 'Éxito',
  toastErrorLabel: 'Error',
  toastWarningLabel: 'Advertencia',
  toastInfoLabel: 'Información',
  notificationHistoryTitle: 'Notificaciones',
  notificationHistoryEmptyText: 'Aún no hay notificaciones.',
  notificationHistoryClearText: 'Borrar todo',
  wizardBackText: 'Atrás',
  wizardNextText: 'Siguiente',
  wizardFinishText: 'Finalizar',
  rowActionsLabel: 'Más acciones',
  userMenuLabel: 'Menú de usuario',
  contextSwitcherLabel: 'Contexto activo',
  contextSwitcherPlaceholder: 'Selecciona…',
  contextSwitcherFilterLabel: 'Filtrar contextos',
  contextSwitcherFilterPlaceholder: 'Escribe para filtrar…',
  formErrorSummaryLabel: 'Corrige lo siguiente:',
  formMissingFieldsOne: 'Falta 1 campo',
  formMissingFieldsFormat: 'Faltan {0} campos',
  confirmTypeTextLabelFormat: 'Escribe {0} para confirmar',
  confirmDeleteTitleFormat: '¿Eliminar {0}?',
  confirmDeleteMessageFormat: 'Esto eliminará permanentemente {0}. Esta acción no se puede deshacer.',
  confirmDeleteButtonText: 'Eliminar',
  confirmCancelButtonText: 'Cancelar',
  promptDialogTitle: 'Confirmar acción',
  promptDialogInputLabel: 'Motivo',
  promptDialogConfirmText: 'Confirmar',
  promptDialogCancelText: 'Cancelar',
  promptDialogRequiredMessage: 'Este campo es obligatorio.',
  promptDialogMinLengthMessage: 'Escribe al menos {0} caracteres.',
};
