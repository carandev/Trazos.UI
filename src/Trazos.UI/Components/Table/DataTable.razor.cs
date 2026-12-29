using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace Trazos.UI.Components;

public partial class DataTable<TItem> : IDataTableSortContext
{

    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private bool _trazosLocalized;

    /// <summary>
    /// Loads the default texts from the registered <see cref="TrazosLocalization"/> and the default
    /// <see cref="Stacked"/> mode from <see cref="TrazosUIOptions.TableStacked"/> before the first
    /// parameters are applied, so an explicit parameter always wins.
    /// </summary>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_trazosLocalized)
        {
            _trazosLocalized = true;
            var localization = TrazosLocalization.Resolve(TrazosServices);
            ActionsLabel = localization.TableActionsLabel;
            EmptyMessage = localization.TableEmptyMessage;
            Stacked = TrazosServices.GetService<TrazosUIOptions>()?.TableStacked ?? TableStackedMode.Never;
        }

        return base.SetParametersAsync(parameters);
    }
    [Parameter]
    public IEnumerable<TItem>? Items { get; set; }

    /// <summary>Header cells: <c>&lt;th&gt;</c> or <see cref="SortHeader"/>.</summary>
    [Parameter]
    public RenderFragment? TableHeader { get; set; }

    [Parameter]
    public RenderFragment<TItem> RowTemplate { get; set; } = null!;

    /// <summary>Buttons for each row, in a last column. Clicks there do not raise <see cref="OnRowClick"/>.</summary>
    [Parameter]
    public RenderFragment<TItem>? RowActions { get; set; }

    /// <summary>Screen-reader name of the row actions column.</summary>
    [Parameter]
    public string ActionsLabel { get; set; } = "Actions";

    /// <summary>
    /// Keeps the last column (the row actions) visible while the table scrolls
    /// sideways. Off by default.
    /// </summary>
    [Parameter]
    public bool StickyLastColumn { get; set; }

    /// <summary>
    /// Turns each row into a card of label/value pairs for narrow containers and phones.
    /// Defaults to <see cref="TrazosUIOptions.TableStacked"/>, which defaults to <see cref="TableStackedMode.Never"/>.
    /// </summary>
    [Parameter]
    public TableStackedMode Stacked { get; set; } = TableStackedMode.Never;

    /// <summary>Footer cells, such as a totals row.</summary>
    [Parameter]
    public RenderFragment? TableFooter { get; set; }

    /// <summary>Footer rows (<c>&lt;tr&gt;</c> elements), such as multiple totals rows, rendered inside <c>&lt;tfoot&gt;</c>.</summary>
    [Parameter]
    public RenderFragment? TableFooterRows { get; set; }

    /// <summary>Content above the table, such as a search box or filters.</summary>
    [Parameter]
    public RenderFragment? Toolbar { get; set; }

    /// <summary>Content below the table, normally a <see cref="Components.Pagination"/>.</summary>
    [Parameter]
    public RenderFragment? Pagination { get; set; }

    /// <summary>Current sort. The table does not sort <see cref="Items"/>; the app does, so server-side sorting works too.</summary>
    [Parameter]
    public TableSort? Sort { get; set; }

    /// <summary>Raised when a <see cref="SortHeader"/> is clicked: a new column sorts ascending, the same column flips.</summary>
    [Parameter]
    public EventCallback<TableSort?> SortChanged { get; set; }

    /// <summary>Accessible name of the table.</summary>
    [Parameter]
    public string? AriaLabel { get; set; }

    [Parameter]
    public RenderFragment? EmptyContent { get; set; }

    [Parameter]
    public string EmptyMessage { get; set; } = "No hay registros disponibles.";

    [Parameter]
    public bool Loading { get; set; }

    [Parameter]
    public int LoadingRows { get; set; } = 3;

    [Parameter]
    public string? Class { get; set; }

    /// <summary>Makes rows clickable. Rows also become focusable and open with Enter.</summary>
    [Parameter]
    public EventCallback<TItem> OnRowClick { get; set; }

    /// <summary>Accessible name for each interactive row, e.g. <c>item => $"Ver detalle de {item.Name}"</c>.</summary>
    [Parameter]
    public Func<TItem, string>? RowAriaLabel { get; set; }

    /// <summary>
    /// Key of each row's group, such as its date. A header row goes before every run of consecutive
    /// rows with the same key. The table does not reorder <see cref="Items"/>: sort them by this key first.
    /// </summary>
    [Parameter]
    public Func<TItem, object?>? GroupBy { get; set; }

    /// <summary>Content of each group header. Without it the header shows the key. Needs <see cref="GroupBy"/>.</summary>
    [Parameter]
    public RenderFragment<DataTableGroup<TItem>>? GroupHeaderTemplate { get; set; }

    private bool IsInteractive => OnRowClick.HasDelegate;

    private List<DataTableGroup<TItem>> GroupRows(IEnumerable<TItem> items)
    {
        if (GroupBy is null)
        {
            return [new(null, items as IReadOnlyList<TItem> ?? items.ToList())];
        }

        var groups = new List<DataTableGroup<TItem>>();
        List<TItem>? current = null;
        foreach (var item in items)
        {
            var key = GroupBy(item);
            if (current is null || !Equals(groups[^1].Key, key))
            {
                current = [];
                groups.Add(new(key, current));
            }

            current.Add(item);
        }

        return groups;
    }

    private bool IsStacked => Stacked != TableStackedMode.Never;

    private string StackedClass => Stacked switch
    {
        TableStackedMode.Always => "trazos-table-stacked trazos-table-stacked-always",
        TableStackedMode.BelowBreakpoint => "trazos-table-stacked trazos-table-stacked-breakpoint",
        TableStackedMode.Auto => "trazos-table-stacked trazos-table-stacked-auto",
        _ => string.Empty,
    };

    private string WrapperClass => IsStacked
        ? $"trazos-table-wrapper {StackedClass} {Class}"
        : $"trazos-table-wrapper {Class}";

    private string HeadClass => TableStackedHelper.HasSortHeader(TableHeader)
        ? "trazos-table-head trazos-table-head-sortable"
        : "trazos-table-head";

    private RenderFragment? RenderHeader()
        => TableHeader is null ? null
        : IsStacked ? TableStackedHelper.WithStackedHeaderRoles(TableHeader)
        : TableHeader;

    private RenderFragment RenderRow(TItem item, IReadOnlyList<string?> labels)
        => IsStacked
            ? TableStackedHelper.WithStackedRowAttributes(RowTemplate(item), labels, injectDataLabel: true)
            : RowTemplate(item);

    private RenderFragment RenderFooterCells(RenderFragment footer)
        => IsStacked
            ? TableStackedHelper.WithStackedRowAttributes(footer, Array.Empty<string?>(), injectDataLabel: false)
            : footer;

    private RenderFragment? RenderFooterRows(RenderFragment? footerRows)
        => footerRows is null ? null
        : IsStacked ? TableStackedHelper.WithStackedRowAttributes(footerRows, Array.Empty<string?>(), injectDataLabel: false)
        : footerRows;

    async Task IDataTableSortContext.ToggleSortAsync(string field)
    {
        var next = Sort is { } current && current.Field == field
            ? current with { Descending = !current.Descending }
            : new TableSort(field);
        Sort = next;
        await SortChanged.InvokeAsync(next);
    }

    private async Task HandleRowClick(TItem item)
    {
        if (IsInteractive)
        {
            await OnRowClick.InvokeAsync(item);
        }
    }

    private async Task HandleRowKeyDown(KeyboardEventArgs e, TItem item)
    {
        if (IsInteractive && e.Key == "Enter")
        {
            await OnRowClick.InvokeAsync(item);
        }
    }
}
