using Trazos.UI.Components;

namespace Trazos.UI.Tests.Display;

public class DataTableGroupTests : BunitContext
{
    private sealed record Entry(string Day, string Name);

    private static readonly Entry[] Entries = [new("15", "A"), new("15", "B"), new("16", "C"), new("15", "D")];

    private IRenderedComponent<DataTable<Entry>> RenderTable(Action<ComponentParameterCollectionBuilder<DataTable<Entry>>> extra) =>
        Render<DataTable<Entry>>(p =>
        {
            p.Add(x => x.Items, Entries).Add(x => x.RowTemplate, e => $"<td>{e.Name}</td>");
            extra(p);
        });

    private static string[] Rows(IRenderedComponent<DataTable<Entry>> cut) =>
        cut.FindAll("tbody tr").Select(r => r.TextContent.Trim()).ToArray();

    [Fact]
    public void A_header_goes_before_each_run_of_equal_keys_in_the_given_order()
    {
        var cut = RenderTable(p => p.Add(x => x.GroupBy, e => e.Day));

        Assert.Equal(["15", "A", "B", "16", "C", "15", "D"], Rows(cut));
        Assert.Equal("colgroup", cut.Find(".trazos-table-group th").GetAttribute("scope"));
    }

    [Fact]
    public void The_template_gets_the_key_and_the_rows_of_the_group()
    {
        var cut = RenderTable(p => p
            .Add(x => x.GroupBy, e => e.Day)
            .Add(x => x.GroupHeaderTemplate, g => $"Day {g.Key} ({g.Items.Count})"));

        Assert.Equal(["Day 15 (2)", "Day 16 (1)", "Day 15 (1)"],
            cut.FindAll(".trazos-table-group").Select(r => r.TextContent.Trim()));
    }

    [Fact]
    public void Without_GroupBy_there_are_no_headers_and_stacked_groups_keep_their_roles()
    {
        Assert.Equal(["A", "B", "C", "D"], Rows(RenderTable(_ => { })));

        var stacked = RenderTable(p => p.Add(x => x.GroupBy, e => e.Day).Add(x => x.Stacked, TableStackedMode.Always));
        Assert.Equal("row", stacked.Find(".trazos-table-group").GetAttribute("role"));
        Assert.Equal("rowheader", stacked.Find(".trazos-table-group th").GetAttribute("role"));
    }
}
