using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Components.Web;
using Trazos.UI.Components;
using Trazos.UI.Tests.Fixtures;

namespace Trazos.UI.Tests.Display;

public class DataTableTests : BunitContext
{
    [Fact]
    public void Cell_styles_reach_consumer_cells_through_deep_selectors()
    {
        // Issue #22: th and td come from the consumer's fragments, so they carry the
        // consumer's scope attribute and only ::deep selectors can reach them.
        var css = File.ReadAllText(RepoPaths.File("src/Trazos.UI/Components/Table/DataTable.razor.css"));

        Assert.Contains(".trazos-table-head ::deep th", css);
        Assert.Contains(".trazos-table-body ::deep td", css);
        Assert.Contains(".trazos-table-foot ::deep td", css);
        Assert.DoesNotContain(".trazos-table-head th {", css);
        Assert.DoesNotContain(".trazos-table-body td {", css);
    }

    [Fact]
    public void Sort_headers_expose_aria_sort_and_toggle_the_direction()
    {
        var cut = Render<EmployeeTable>();
        var headers = cut.FindAll("th.trazos-sort-header");
        Assert.Equal("none", headers[0].GetAttribute("aria-sort"));

        cut.Find("th.trazos-sort-header button").Click();
        Assert.Equal(new TableSort("name", false), cut.Instance.Sort);

        cut.Render();
        Assert.Equal("ascending", cut.FindAll("th.trazos-sort-header")[0].GetAttribute("aria-sort"));

        cut.Find("th.trazos-sort-header button").Click();
        Assert.Equal(new TableSort("name", true), cut.Instance.Sort);

        cut.FindAll("th.trazos-sort-header button")[1].Click();
        Assert.Equal(new TableSort("salary", false), cut.Instance.Sort);
        Assert.Equal(3, cut.Instance.SortChanges);
        Assert.Contains("trazos-cell-end", cut.FindAll("th.trazos-sort-header")[1].ClassList);
    }

    [Fact]
    public void Toolbar_footer_actions_and_pagination_render_in_their_slots()
    {
        var cut = Render<EmployeeTable>();

        Assert.Single(cut.FindAll(".trazos-table-toolbar input.filter"));
        Assert.Equal("Total", cut.Find("tfoot.trazos-table-foot td").TextContent);
        Assert.Single(cut.FindAll(".trazos-table-pagination .pager"));
        Assert.Equal(2, cut.FindAll("td.trazos-table-actions button.edit").Count);
        Assert.Equal("Acciones", cut.Find("th.trazos-table-actions-head").TextContent.Trim());
        // The footer row gets an empty cell under the actions column.
        Assert.Equal(4, cut.FindAll("tfoot tr > *").Count);
    }

    [Fact]
    public void Row_actions_do_not_trigger_the_row_click()
    {
        var cut = Render<EmployeeTable>();

        cut.FindAll("button.edit")[1].Click();

        Assert.Equal("Grace", cut.Instance.Edited);
        Assert.Null(cut.Instance.Clicked);
    }

    [Fact]
    public void Clickable_rows_are_reachable_and_open_with_the_keyboard()
    {
        var cut = Render<EmployeeTable>();
        var row = cut.FindAll("tr.trazos-table-row")[0];

        Assert.Equal("0", row.GetAttribute("tabindex"));
        row.KeyDown(new KeyboardEventArgs { Key = "Enter" });

        Assert.Equal("Ada", cut.Instance.Clicked);
    }

    [Fact]
    public void Interactive_rows_get_their_accessible_name_from_RowAriaLabel()
    {
        var cut = Render<DataTable<string>>(p => p
            .Add(x => x.Items, ["Ada", "Grace"])
            .Add(x => x.RowTemplate, item => b => b.AddMarkupContent(0, $"<td>{item}</td>"))
            .Add(x => x.OnRowClick, _ => { })
            .Add(x => x.RowAriaLabel, item => $"Ver detalle de {item}"));

        var rows = cut.FindAll("tr.trazos-table-row");
        Assert.Equal("Ver detalle de Ada", rows[0].GetAttribute("aria-label"));
        Assert.Equal("Ver detalle de Grace", rows[1].GetAttribute("aria-label"));
    }

    [Fact]
    public void Non_interactive_rows_ignore_RowAriaLabel()
    {
        var cut = Render<DataTable<string>>(p => p
            .Add(x => x.Items, ["Ada"])
            .Add(x => x.RowTemplate, item => b => b.AddMarkupContent(0, $"<td>{item}</td>"))
            .Add(x => x.RowAriaLabel, item => $"Ver detalle de {item}"));

        Assert.Null(cut.Find("tr.trazos-table-row").GetAttribute("aria-label"));
    }

    [Fact]
    public void A_plain_table_keeps_its_previous_markup()
    {
        var cut = Render<DataTable<string>>(p => p
            .Add(x => x.Items, ["a"])
            .Add(x => x.TableHeader, b => b.AddMarkupContent(0, "<th>Name</th>"))
            .Add(x => x.RowTemplate, item => b => b.AddMarkupContent(0, $"<td>{item}</td>")));

        Assert.Empty(cut.FindAll(".trazos-table-toolbar"));
        Assert.Empty(cut.FindAll("tfoot"));
        Assert.Empty(cut.FindAll(".trazos-table-actions-head"));
        Assert.Null(cut.Find("tr.trazos-table-row").GetAttribute("tabindex"));
        Assert.Equal("a", cut.Find("tbody td").TextContent);
    }

    [Fact]
    public void A_numeric_column_right_aligns_its_header_and_its_cells()
    {
        var cut = Render<NumericTable>();

        var header = cut.Find("th.trazos-sort-header.trazos-cell-numeric");
        Assert.Equal("Salary", header.TextContent.Trim());
        Assert.Contains("trazos-cell-numeric", cut.Find("td.trazos-cell-numeric").ClassList);

        // A column that does not ask for it keeps its own alignment.
        Assert.DoesNotContain("trazos-cell-numeric", cut.FindAll("th.trazos-sort-header")[0].ClassList);
        Assert.DoesNotContain("trazos-cell-numeric", cut.FindAll("tbody td")[0].ClassList);
    }

    [Fact]
    public void The_last_column_is_sticky_only_when_the_table_asks_for_it()
    {
        var plain = Render<EmployeeTable>();
        Assert.Empty(plain.FindAll(".trazos-table-sticky-last"));

        var sticky = Render<DataTable<string>>(p => p
            .Add(x => x.Items, ["a"])
            .Add(x => x.TableHeader, b => b.AddMarkupContent(0, "<th>Name</th>"))
            .Add(x => x.RowTemplate, item => b => b.AddMarkupContent(0, $"<td>{item}</td>"))
            .Add(x => x.RowActions, item => b => b.AddMarkupContent(0, "<button>Edit</button>"))
            .Add(x => x.StickyLastColumn, true));

        Assert.NotNull(sticky.Find("th.trazos-table-actions-head.trazos-table-sticky-last"));
        Assert.NotNull(sticky.Find("td.trazos-table-actions.trazos-table-sticky-last"));
    }

    [Fact]
    public void TableFooterRows_renders_multiple_rows_inside_a_single_tfoot()
    {
        var cut = Render<SettlementTable>();

        Assert.Single(cut.FindAll("tfoot.trazos-table-foot"));
        var rows = cut.FindAll("tfoot.trazos-table-foot > tr");
        Assert.Equal(3, rows.Count);
        Assert.Equal("Total devengado", rows[0].QuerySelectorAll("td")[0].TextContent);
        Assert.Contains("trazos-cell-numeric", rows[0].QuerySelectorAll("td")[1].ClassList);
        Assert.Equal("Total deducciones", rows[1].QuerySelectorAll("td")[0].TextContent);
        Assert.Equal("Neto a pagar", rows[2].QuerySelectorAll("td")[0].TextContent);
    }

    [Fact]
    public void Single_row_TableFooter_keeps_trailing_sticky_cell_when_StickyLastColumn_is_set()
    {
        var cut = Render<DataTable<string>>(p => p
            .Add(x => x.Items, ["a"])
            .Add(x => x.TableHeader, b => b.AddMarkupContent(0, "<th>Name</th>"))
            .Add(x => x.RowTemplate, item => b => b.AddMarkupContent(0, $"<td>{item}</td>"))
            .Add(x => x.RowActions, item => b => b.AddMarkupContent(0, "<button>Edit</button>"))
            .Add(x => x.TableFooter, b => b.AddMarkupContent(0, "<td>Total</td>"))
            .Add(x => x.StickyLastColumn, true));

        var footerCells = cut.FindAll("tfoot.trazos-table-foot tr > td");
        Assert.Equal(2, footerCells.Count);
        Assert.Contains("trazos-table-sticky-last", footerCells[1].ClassList);
    }

    [Fact]
    public void Stacked_Never_keeps_default_markup_without_data_labels_or_explicit_roles()
    {
        var cut = Render<StackedTable>(p => p.Add(x => x.Stacked, TableStackedMode.Never));

        var wrapper = cut.Find(".trazos-table-wrapper");
        Assert.DoesNotContain("trazos-table-stacked", wrapper.ClassList);
        Assert.Null(cut.Find("table.trazos-table").GetAttribute("role"));
        Assert.Null(cut.Find("tbody tr").GetAttribute("role"));
        Assert.All(cut.FindAll("tbody td"), td => Assert.Null(td.GetAttribute("data-label")));
    }

    [Fact]
    public void Stacked_Never_keeps_exact_baseline_wrapper_class_with_and_without_Class()
    {
        var plain = Render<DataTable<string>>(p => p
            .Add(x => x.Items, ["a"])
            .Add(x => x.RowTemplate, item => b => b.AddMarkupContent(0, $"<td>{item}</td>")));

        Assert.Equal("trazos-table-wrapper ", plain.Find(".trazos-table-wrapper").GetAttribute("class"));

        var withClass = Render<DataTable<string>>(p => p
            .Add(x => x.Items, ["a"])
            .Add(x => x.Class, "x")
            .Add(x => x.RowTemplate, item => b => b.AddMarkupContent(0, $"<td>{item}</td>")));

        Assert.Equal("trazos-table-wrapper x", withClass.Find(".trazos-table-wrapper").GetAttribute("class"));
    }

    [Fact]
    public void Stacked_mode_respects_colspan_on_headers_cells_and_TableCell()
    {
        var cut = Render<DataTable<string>>(p => p
            .Add(x => x.Stacked, TableStackedMode.Always)
            .Add(x => x.Items, ["Ada", "Grace"])
            .Add(x => x.TableHeader, b => b.AddMarkupContent(0, "<th colspan=\"2\">Identity</th><th>Amount</th>"))
            .Add(x => x.RowTemplate, item => b =>
            {
                if (item == "Ada")
                {
                    b.AddMarkupContent(0, "<td colspan=\"2\">Ada</td>");
                    b.OpenComponent<TableCell>(1);
                    b.AddAttribute(2, "Numeric", true);
                    b.AddAttribute(3, "ChildContent", (Microsoft.AspNetCore.Components.RenderFragment)(cb => cb.AddContent(0, "100")));
                    b.CloseComponent();
                }
                else
                {
                    b.OpenComponent<TableCell>(0);
                    b.AddAttribute(1, "colspan", "2");
                    b.AddAttribute(2, "ChildContent", (Microsoft.AspNetCore.Components.RenderFragment)(cb => cb.AddContent(0, "Grace")));
                    b.CloseComponent();
                    b.OpenElement(3, "td");
                    b.AddContent(4, "200");
                    b.CloseElement();
                }
            }));

        var rows = cut.FindAll("tbody tr.trazos-table-row");
        var adaCells = rows[0].QuerySelectorAll("td");
        Assert.Equal("Identity", adaCells[0].GetAttribute("data-label"));
        Assert.Equal("Amount", adaCells[1].GetAttribute("data-label"));

        var graceCells = rows[1].QuerySelectorAll("td");
        Assert.Equal("Identity", graceCells[0].GetAttribute("data-label"));
        Assert.Equal("Amount", graceCells[1].GetAttribute("data-label"));
    }

    [Theory]
    [InlineData(TableStackedMode.Always, "trazos-table-stacked-always")]
    [InlineData(TableStackedMode.BelowBreakpoint, "trazos-table-stacked-breakpoint")]
    [InlineData(TableStackedMode.Auto, "trazos-table-stacked-auto")]
    public void Stacked_modes_add_classes_explicit_roles_and_data_labels(TableStackedMode mode, string expectedClass)
    {
        var cut = Render<StackedTable>(p => p.Add(x => x.Stacked, mode));

        var wrapper = cut.Find(".trazos-table-wrapper");
        Assert.Contains("trazos-table-stacked", wrapper.ClassList);
        Assert.Contains(expectedClass, wrapper.ClassList);

        Assert.Equal("table", cut.Find("table.trazos-table").GetAttribute("role"));
        Assert.Equal("rowgroup", cut.Find("thead.trazos-table-head").GetAttribute("role"));
        Assert.Equal("rowgroup", cut.Find("tbody.trazos-table-body").GetAttribute("role"));
        Assert.Equal("rowgroup", cut.Find("tfoot.trazos-table-foot").GetAttribute("role"));
        Assert.Equal("columnheader", cut.Find("th.trazos-sort-header").GetAttribute("role"));

        var firstRow = cut.FindAll("tbody tr.trazos-table-row")[0];
        Assert.Equal("row", firstRow.GetAttribute("role"));

        var cells = firstRow.QuerySelectorAll("td");
        Assert.Equal(4, cells.Length);
        Assert.Equal("Name", cells[0].GetAttribute("data-label"));
        Assert.Equal("cell", cells[0].GetAttribute("role"));
        Assert.Equal("Amount", cells[1].GetAttribute("data-label"));
        Assert.Contains("trazos-cell-numeric", cells[1].ClassList);
        // Explicit TableCell Label overrides the derived header text.
        Assert.Equal("State", cells[2].GetAttribute("data-label"));
        // RowActions stays last and does not receive a data-label.
        Assert.Contains("trazos-table-actions", cells[3].ClassList);
        Assert.Null(cells[3].GetAttribute("data-label"));

        // Footer rows keep explicit row role when stacked.
        var footerRows = cut.FindAll("tfoot.trazos-table-foot > tr");
        Assert.Equal(2, footerRows.Count);
        Assert.All(footerRows, tr => Assert.Equal("row", tr.GetAttribute("role")));
    }

    [Fact]
    public void Stacked_CSS_includes_container_query_and_breakpoint_rules()
    {
        var css = File.ReadAllText(RepoPaths.File("src/Trazos.UI/Components/Table/DataTable.razor.css"));

        Assert.Contains("container-type: inline-size", css);
        Assert.Contains("@container", css);
        Assert.Contains("@media", css);
        Assert.Contains("attr(data-label)", css);
    }

    [Fact]
    public void Marks_sortable_thead_and_empty_row_and_provides_Safari_12_CSS_fallbacks()
    {
        var sortable = Render<EmployeeTable>();
        Assert.Contains("trazos-table-head-sortable", sortable.Find("thead").ClassList);

        var plain = Render<DataTable<string>>(p => p
            .Add(x => x.Items, Array.Empty<string>())
            .Add(x => x.TableHeader, b => b.AddMarkupContent(0, "<th>Name</th>"))
            .Add(x => x.RowTemplate, item => b => b.AddContent(0, item)));
        Assert.DoesNotContain("trazos-table-head-sortable", plain.Find("thead").ClassList);
        Assert.Contains("trazos-table-row-empty", plain.Find("tbody tr").ClassList);

        var css = File.ReadAllText(RepoPaths.File("src/Trazos.UI/Components/Table/DataTable.razor.css"));
        Assert.DoesNotContain(":has(", css);
        Assert.Contains(".trazos-table-head.trazos-table-head-sortable", css);
        Assert.Contains(".trazos-table-stacked-always .trazos-table-row-empty", css);
        Assert.Matches(@"@supports not \(container-type: inline-size\)\s*\{\s*@media \(max-width: 35rem\)", css);
    }

    private static readonly RenderFragment<string> CardRow = item => b =>
    {
        b.OpenComponent<TableCell>(0);
        b.AddAttribute(1, nameof(TableCell.HideWhenStacked), true);
        b.AddAttribute(2, nameof(TableCell.ChildContent), (RenderFragment)(c => c.AddContent(0, item.Length)));
        b.CloseComponent();
        b.OpenComponent<TableCell>(3);
        b.AddAttribute(4, nameof(TableCell.StackedTitle), true);
        b.AddAttribute(5, nameof(TableCell.ChildContent), (RenderFragment)(c => c.AddContent(0, item)));
        b.CloseComponent();
    };

    private IRenderedComponent<DataTable<string>> RenderCards(TableStackedMode? stacked = null)
    {
        Action<ComponentParameterCollectionBuilder<DataTable<string>>> build = p =>
        {
            p.Add(x => x.Items, new[] { "Ada", "Grace" })
             .Add(x => x.TableHeader, h => h.AddMarkupContent(0, "<th>Code</th><th>Name</th>"))
             .Add(x => x.RowTemplate, CardRow);
            if (stacked is { } mode)
            {
                p.Add(x => x.Stacked, mode);
            }
        };
        return Render(build);
    }

    [Fact]
    public void Takes_the_stacked_mode_of_TrazosUIOptions()
    {
        Services.AddSingleton(new TrazosUIOptions { TableStacked = TableStackedMode.Auto });

        var cut = RenderCards();

        Assert.Contains("trazos-table-stacked-auto", cut.Find(".trazos-table-wrapper").ClassList);
        Assert.Equal("Code", cut.Find("tbody td").GetAttribute("data-label"));
    }

    [Fact]
    public void A_table_sets_its_own_stacked_mode_over_TrazosUIOptions()
    {
        Services.AddSingleton(new TrazosUIOptions { TableStacked = TableStackedMode.Auto });

        var cut = RenderCards(TableStackedMode.Never);

        Assert.DoesNotContain("trazos-table-stacked", cut.Find(".trazos-table-wrapper").ClassList);
    }

    [Fact]
    public void Tables_stay_tables_without_TrazosUIOptions()
    {
        var cut = RenderCards();

        Assert.DoesNotContain("trazos-table-stacked", cut.Find(".trazos-table-wrapper").ClassList);
    }

    [Theory]
    [InlineData(TableStackedMode.Auto, true)]
    [InlineData(TableStackedMode.Never, false)]
    [InlineData(TableStackedMode.Always, false)]
    [InlineData(TableStackedMode.BelowBreakpoint, false)]
    public void Only_Auto_draws_its_frame_on_an_inner_element(TableStackedMode mode, bool framed)
    {
        // A container query cannot style its container, so Auto needs an inner frame to take away.
        var cut = RenderCards(mode);

        var first = cut.Find(".trazos-table-wrapper").FirstElementChild!;
        Assert.Equal(framed, first.ClassList.Contains("trazos-table-frame"));
        var container = framed ? first.FirstElementChild! : first;
        Assert.Contains("trazos-table-container", container.ClassList);
    }

    [Fact]
    public void TableCell_marks_the_title_of_the_card_and_the_cells_it_leaves_out()
    {
        var cells = RenderCards(TableStackedMode.Auto).FindAll("tbody tr.trazos-table-row")[0].QuerySelectorAll("td");

        Assert.Contains("trazos-table-cell-hide-stacked", cells[0].ClassList);
        Assert.Contains("trazos-table-cell-title", cells[1].ClassList);
        Assert.Equal("Name", cells[1].GetAttribute("data-label"));
    }

    [Theory]
    [InlineData(".trazos-table-wrapper.trazos-table-stacked-always")]
    [InlineData(".trazos-table-wrapper.trazos-table-stacked-breakpoint")]
    [InlineData(".trazos-table-wrapper.trazos-table-stacked-auto")]
    public void Stacked_CSS_turns_each_row_into_a_card(string prefix)
    {
        var css = File.ReadAllText(RepoPaths.File("src/Trazos.UI/Components/Table/DataTable.razor.css"));

        Assert.Contains($"{prefix} .trazos-table-row,", css);
        // The title and hidden cells come from TableCell, a child component, so they need ::deep.
        Assert.Matches($@"{Regex.Escape(prefix)} \.trazos-table-body ::deep td\.trazos-table-cell-title \{{\s*order: -1;", css);
        Assert.Matches($@"{Regex.Escape(prefix)} \.trazos-table-body ::deep td\.trazos-table-cell-hide-stacked \{{\s*display: none;", css);
        Assert.Matches($@"{Regex.Escape(prefix)} \.trazos-table-body \.trazos-table-actions \{{\s*order: 1;", css);
    }

    [Fact]
    public void Stacked_CSS_takes_away_the_inner_frame_of_Auto_and_has_a_fallback_without_container_queries()
    {
        var css = File.ReadAllText(RepoPaths.File("src/Trazos.UI/Components/Table/DataTable.razor.css"));

        var query = css[css.IndexOf("@container (max-width: 35rem)", StringComparison.Ordinal)..];
        Assert.Matches(@"\.trazos-table-stacked-auto > \.trazos-table-frame \{\s*background: transparent;\s*border: none;", query);
        var fallback = css[css.IndexOf("@supports not (container-type: inline-size)", StringComparison.Ordinal)..];
        Assert.Contains(".trazos-table-stacked-auto > .trazos-table-frame", fallback);
    }
}
