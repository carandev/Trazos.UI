using AngleSharp.Dom;
using Microsoft.AspNetCore.Components.Web;
using Trazos.UI.Components;
using Trazos.UI.Extensions;
using Trazos.UI.Tests.Fixtures;

namespace Trazos.UI.Tests.Display;

/// <summary>
/// The DropdownMenu opens a themed menu of actions, links or choices, and the RowActions is
/// its preset for the secondary actions of a table row.
/// </summary>
public class DropdownMenuTests : BunitContext
{
    private readonly List<string> _focused = [];

    public DropdownMenuTests()
    {
        // The menu asks the browser to place it, to watch the outside click and to move the
        // focus, all through the library's own JS module.
        var module = JSInterop.SetupModule("./_content/Trazos.UI/trazos.js");
        module.SetupVoid("watchMenu", _ => true).SetVoidResult();
        module.SetupVoid("unwatchMenu", _ => true).SetVoidResult();
        module.SetupVoid("focusById", invocation =>
        {
            _focused.Add(invocation.Arguments.Count > 0 ? invocation.Arguments[0] as string ?? string.Empty : string.Empty);
            return true;
        }).SetVoidResult();
    }

    private static readonly DropdownMenuItem[] Items =
    [
        new() { Id = "view", Text = "View detail" },
        new() { Id = "copy", Text = "Duplicate", Href = "/payroll/12" },
        new() { IsSeparator = true },
        new() { Id = "delete", Text = "Delete", Danger = true },
        new() { Id = "renew", Text = "Renew", Disabled = true },
    ];

    private IRenderedComponent<DropdownMenu> RenderMenu(Action<ComponentParameterCollectionBuilder<DropdownMenu>>? extra = null) =>
        Render<DropdownMenu>(p =>
        {
            p.Add(x => x.Text, "Actions");
            p.Add(x => x.Items, Items);
            extra?.Invoke(p);
        });

    private static IElement Item(IRenderedComponent<DropdownMenu> cut, string text) =>
        cut.FindAll("[role=menuitem]").Single(item => item.TextContent.Trim() == text);

    [Fact]
    public void The_trigger_announces_the_menu_it_opens()
    {
        var cut = RenderMenu();

        var trigger = cut.Find("button");
        Assert.Equal("menu", trigger.GetAttribute("aria-haspopup"));
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        Assert.NotNull(trigger.GetAttribute("aria-controls"));
        Assert.Empty(cut.FindAll("[role=menu]"));
    }

    [Fact]
    public void Clicking_the_trigger_opens_the_menu()
    {
        var cut = RenderMenu();

        cut.Find("button").Click();

        Assert.Equal("true", cut.Find("button").GetAttribute("aria-expanded"));
        var menu = cut.Find("[role=menu]");
        Assert.Equal(cut.Find("button").GetAttribute("aria-controls"), menu.Id);
        // The separator is not an entry of the menu.
        Assert.Equal(4, cut.FindAll("[role=menuitem]").Count);
    }

    [Fact]
    public void Choosing_an_entry_runs_it_and_closes_the_menu()
    {
        var chosen = 0;
        var cut = RenderMenu(p => p.Add(x => x.OnSelect, (DropdownMenuItem item) => chosen++));

        cut.Find("button").Click();
        Item(cut, "View detail").Click();

        Assert.Equal(1, chosen);
        Assert.Empty(cut.FindAll("[role=menu]"));
        Assert.Equal("false", cut.Find("button").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void A_disabled_entry_does_not_run()
    {
        var chosen = 0;
        var cut = RenderMenu(p => p.Add(x => x.OnSelect, (DropdownMenuItem item) => chosen++));

        cut.Find("button").Click();
        Item(cut, "Renew").Click();

        Assert.Equal(0, chosen);
        Assert.NotEmpty(cut.FindAll("[role=menu]"));
    }

    [Fact]
    public void A_link_entry_renders_its_href()
    {
        var cut = RenderMenu();

        cut.Find("button").Click();

        Assert.Equal("/payroll/12", Item(cut, "Duplicate").GetAttribute("href"));
    }

    [Fact]
    public void The_danger_entry_is_marked_and_a_separator_divides_the_menu()
    {
        var cut = RenderMenu();

        cut.Find("button").Click();

        Assert.Contains("trazos-menu-item-danger", Item(cut, "Delete").ClassList);
        Assert.Single(cut.FindAll("[role=separator]"));
    }

    [Fact]
    public void Escape_closes_the_menu_and_gives_the_focus_back_to_the_trigger()
    {
        var cut = RenderMenu();
        var triggerId = cut.Find("button").Id;

        cut.Find("button").Click();
        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.Empty(cut.FindAll("[role=menu]"));
        cut.WaitForAssertion(() => Assert.Equal(triggerId, _focused[^1]));
    }

    [Fact]
    public void The_down_arrow_opens_the_menu_on_the_first_entry()
    {
        var cut = RenderMenu();

        cut.Find("button").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        Assert.Equal("true", cut.Find("button").GetAttribute("aria-expanded"));
        cut.WaitForAssertion(() => Assert.EndsWith("-item-0", _focused[^1]));
    }

    [Fact]
    public void The_up_arrow_opens_the_menu_on_the_last_entry_that_is_not_disabled()
    {
        var cut = RenderMenu();

        cut.Find("button").KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });

        cut.WaitForAssertion(() => Assert.EndsWith("-item-3", _focused[^1]));
    }

    [Fact]
    public void The_arrows_move_between_the_entries_and_skip_the_disabled_ones()
    {
        var cut = RenderMenu();

        cut.Find("button").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        cut.WaitForAssertion(() => Assert.EndsWith("-item-1", _focused[^1]));

        // "Duplicate" is a link, "Delete" comes after the separator and "Renew" is disabled.
        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        cut.WaitForAssertion(() => Assert.EndsWith("-item-3", _focused[^1]));

        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "End" });
        cut.WaitForAssertion(() => Assert.EndsWith("-item-3", _focused[^1]));

        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "Home" });
        cut.WaitForAssertion(() => Assert.EndsWith("-item-0", _focused[^1]));
    }

    [Fact]
    public void Tab_closes_the_menu()
    {
        var cut = RenderMenu();

        cut.Find("button").Click();
        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "Tab" });

        Assert.Empty(cut.FindAll("[role=menu]"));
    }

    [Fact]
    public async Task A_click_outside_the_menu_closes_it()
    {
        var cut = RenderMenu();

        cut.Find("button").Click();

        // The browser tells the component that the user clicked outside of the menu.
        await cut.InvokeAsync(() => cut.Instance.CloseMenu());

        Assert.Empty(cut.FindAll("[role=menu]"));
    }

    [Fact]
    public void The_menu_can_open_at_the_end_of_the_row()
    {
        var cut = RenderMenu(p => p.Add(x => x.Align, MenuAlign.End));

        cut.Find("button").Click();

        Assert.Contains("trazos-menu-popup-end", cut.Find(".trazos-menu-popup").ClassList);
    }

    [Fact]
    public void A_listbox_marks_the_chosen_entry()
    {
        var cut = RenderMenu(p => p
            .Add(x => x.Role, MenuRole.Listbox)
            .Add(x => x.SelectedId, "copy"));

        cut.Find("button").Click();

        Assert.Equal("listbox", cut.Find("button").GetAttribute("aria-haspopup"));
        var chosen = cut.FindAll("[role=option]").Single(option => option.GetAttribute("aria-selected") == "true");
        Assert.Equal("Duplicate", chosen.QuerySelector(".trazos-menu-item-text")!.TextContent.Trim());
    }

    [Fact]
    public void The_filter_box_leaves_only_the_matching_entries()
    {
        var cut = RenderMenu(p => p
            .Add(x => x.ShowFilter, true)
            .Add(x => x.FilterLabel, "Filter")
            .Add(x => x.FilterPlaceholder, "Type to filter"));

        cut.Find("button").Click();
        cut.Find(".trazos-menu-filter-input").Input("dupl");

        var entries = cut.FindAll("[role=menuitem]");
        Assert.Single(entries);
        Assert.Equal("Duplicate", entries[0].TextContent.Trim());
    }

    [Fact]
    public void A_loading_entry_shows_a_spinner_and_aria_busy_and_does_not_run()
    {
        var chosen = 0;
        DropdownMenuItem[] loadingItems =
        [
            new() { Id = "sync", Text = "Sync", Loading = true, OnClick = Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, () => chosen++) },
        ];
        var cut = Render<DropdownMenu>(p => p
            .Add(x => x.Text, "Actions")
            .Add(x => x.Items, loadingItems)
            .Add(x => x.OnSelect, _ => chosen++));

        cut.Find("button").Click();
        var item = cut.FindAll("[role=menuitem]").Single();

        Assert.Equal("true", item.GetAttribute("aria-busy"));
        Assert.NotNull(item.QuerySelector(".loading-spinner"));

        item.Click();
        Assert.Equal(0, chosen);
        Assert.NotEmpty(cut.FindAll("[role=menu]"));
    }

    [Fact]
    public async Task An_async_click_keeps_the_menu_open_with_a_spinner_and_closes_when_it_completes()
    {
        var tcs = new TaskCompletionSource();
        var clicks = 0;
        DropdownMenuItem[] asyncItems =
        [
            new()
            {
                Id = "approve",
                Text = "Approve",
                OnClick = Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, async () =>
                {
                    clicks++;
                    await tcs.Task;
                }),
            },
        ];
        var cut = Render<DropdownMenu>(p => p
            .Add(x => x.Text, "Actions")
            .Add(x => x.Items, asyncItems));

        cut.Find("button").Click();
        var item = Item(cut, "Approve");
        var firstClick = cut.InvokeAsync(() => item.Click());

        await cut.WaitForAssertionAsync(() =>
        {
            var current = cut.FindAll("[role=menuitem]").Single();
            Assert.Equal("true", current.GetAttribute("aria-busy"));
            Assert.NotNull(current.QuerySelector(".loading-spinner"));
        });
        Assert.Equal(1, clicks);
        Assert.NotEmpty(cut.FindAll("[role=menu]"));

        // Second click while loading must not re-invoke the handler.
        cut.FindAll("[role=menuitem]").Single().Click();
        Assert.Equal(1, clicks);

        tcs.SetResult();
        await firstClick;

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[role=menu]")));
        Assert.Equal("false", cut.Find("button").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void A_disabled_entry_with_a_reason_exposes_it_via_aria_describedby_and_title_and_stays_focusable()
    {
        var chosen = 0;
        DropdownMenuItem[] itemsWithReason =
        [
            new() { Id = "approve", Text = "Approve", Disabled = true, DisabledReason = "Already approved" },
        ];
        var cut = Render<DropdownMenu>(p => p
            .Add(x => x.Text, "Actions")
            .Add(x => x.Items, itemsWithReason)
            .Add(x => x.OnSelect, _ => chosen++));

        cut.Find("button").Click();
        var item = cut.FindAll("[role=menuitem]").Single();

        Assert.False(item.HasAttribute("disabled"));
        Assert.Equal("true", item.GetAttribute("aria-disabled"));
        Assert.Equal("-1", item.GetAttribute("tabindex"));
        Assert.Equal("Already approved", item.GetAttribute("title"));

        var describedBy = item.GetAttribute("aria-describedby");
        Assert.False(string.IsNullOrWhiteSpace(describedBy));
        var reasonEl = cut.Find($"#{describedBy}");
        Assert.Equal("Already approved", reasonEl.TextContent.Trim());

        item.Click();
        Assert.Equal(0, chosen);
        Assert.NotEmpty(cut.FindAll("[role=menu]"));
    }

    [Fact]
    public void UserMenuItem_forwards_Loading_and_DisabledReason()
    {
        var cut = Render<UserMenu>(p => p
            .Add(x => x.Name, "Ana")
            .AddChildContent<UserMenuItem>(item => item
                .Add(x => x.Text, "Export")
                .Add(x => x.Loading, true)
                .Add(x => x.Disabled, true)
                .Add(x => x.DisabledReason, "Pending approval")));

        cut.Find("button").Click();
        var menuItem = cut.FindAll("[role=menuitem]").Single();
        Assert.Equal("true", menuItem.GetAttribute("aria-busy"));
        Assert.Equal("Pending approval", menuItem.GetAttribute("title"));
    }

    [Fact]
    public async Task A_throwing_OnClick_clears_loading_and_leaves_menu_open()
    {
        var tcs = new TaskCompletionSource();
        DropdownMenuItem[] asyncItems =
        [
            new()
            {
                Id = "fail",
                Text = "Fail",
                OnClick = Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, async () => await tcs.Task),
            },
        ];
        var cut = Render<DropdownMenu>(p => p
            .Add(x => x.Text, "Actions")
            .Add(x => x.Items, asyncItems));

        cut.Find("button").Click();
        var pending = Item(cut, "Fail").ClickAsync(new MouseEventArgs());

        await cut.WaitForAssertionAsync(() =>
            Assert.Equal("true", cut.FindAll("[role=menuitem]").Single().GetAttribute("aria-busy")));

        tcs.SetException(new InvalidOperationException("boom"));
        await pending;

        var ex = await Renderer.UnhandledException;
        Assert.IsType<InvalidOperationException>(ex);

        var item = cut.FindAll("[role=menuitem]").Single();
        Assert.Null(item.GetAttribute("aria-busy"));
        Assert.Null(item.QuerySelector(".loading-spinner"));
        Assert.NotEmpty(cut.FindAll("[role=menu]"));
    }

    [Fact]
    public async Task Disposing_while_an_async_click_is_pending_does_not_throw_when_it_completes()
    {
        var tcs = new TaskCompletionSource();
        DropdownMenuItem[] asyncItems =
        [
            new()
            {
                Id = "approve",
                Text = "Approve",
                OnClick = Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, async () => await tcs.Task),
            },
        ];
        var cut = Render<DropdownMenu>(p => p
            .Add(x => x.Text, "Actions")
            .Add(x => x.Items, asyncItems));

        cut.Find("button").Click();
        var pending = cut.InvokeAsync(() => Item(cut, "Approve").Click());

        await cut.WaitForAssertionAsync(() =>
            Assert.Equal("true", cut.FindAll("[role=menuitem]").Single().GetAttribute("aria-busy")));

        cut.Instance.Dispose();
        tcs.SetResult();
        await pending;
    }

    [Fact]
    public void A_disabled_entry_with_Href_renders_no_href()
    {
        DropdownMenuItem[] linkItems =
        [
            new() { Id = "copy", Text = "Duplicate", Href = "/payroll/12", Disabled = true },
        ];
        var cut = Render<DropdownMenu>(p => p
            .Add(x => x.Text, "Actions")
            .Add(x => x.Items, linkItems));

        cut.Find("button").Click();
        var item = cut.FindAll("[role=menuitem]").Single();

        Assert.False(item.HasAttribute("href"));
        Assert.Equal("true", item.GetAttribute("aria-disabled"));
    }

    [Fact]
    public async Task Re_rendering_with_new_DropdownMenuItem_instances_while_pending_keeps_loading()
    {
        var tcs = new TaskCompletionSource();
        var clicks = 0;
        DropdownMenuItem[] MakeItems() =>
        [
            new()
            {
                Id = "approve",
                Text = "Approve",
                OnClick = Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, async () =>
                {
                    clicks++;
                    await tcs.Task;
                }),
            },
        ];

        var cut = Render<DropdownMenu>(p => p
            .Add(x => x.Text, "Actions")
            .Add(x => x.Items, MakeItems()));

        cut.Find("button").Click();
        var pending = cut.InvokeAsync(() => Item(cut, "Approve").Click());

        await cut.WaitForAssertionAsync(() =>
            Assert.Equal("true", cut.FindAll("[role=menuitem]").Single().GetAttribute("aria-busy")));

        // Parent re-renders with fresh DropdownMenuItem instances.
        cut.Render(p => p.Add(x => x.Items, MakeItems()));

        var itemAfterRerender = cut.FindAll("[role=menuitem]").Single();
        Assert.Equal("true", itemAfterRerender.GetAttribute("aria-busy"));
        Assert.NotNull(itemAfterRerender.QuerySelector(".loading-spinner"));

        itemAfterRerender.Click();
        Assert.Equal(1, clicks);

        tcs.SetResult();
        await pending;
    }

    [Fact]
    public async Task Closing_the_menu_via_outside_click_while_an_async_click_is_pending_marks_trigger_busy_and_restores_when_done()
    {
        var tcs = new TaskCompletionSource();
        DropdownMenuItem[] asyncItems =
        [
            new()
            {
                Id = "approve",
                Text = "Approve",
                OnClick = Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, async () => await tcs.Task),
            },
        ];
        var cut = Render<DropdownMenu>(p => p
            .Add(x => x.Text, "Actions")
            .Add(x => x.Items, asyncItems));

        cut.Find("button").Click();
        var pending = cut.InvokeAsync(() => Item(cut, "Approve").Click());

        await cut.WaitForAssertionAsync(() =>
            Assert.Equal("true", cut.FindAll("[role=menuitem]").Single().GetAttribute("aria-busy")));

        // Browser outside-click (e.g. answering a confirm dialog) closes the menu while the handler is still running.
        await cut.InvokeAsync(() => cut.Instance.CloseMenu());

        Assert.Empty(cut.FindAll("[role=menu]"));
        var trigger = cut.Find("button");
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        Assert.Equal("true", trigger.GetAttribute("aria-busy"));
        Assert.Equal("true", trigger.GetAttribute("aria-disabled"));
        Assert.False(trigger.HasAttribute("disabled"));
        Assert.NotNull(trigger.QuerySelector(".loading-spinner"));
        Assert.Contains("Actions", trigger.TextContent);

        // Clicking the busy trigger must not reopen the menu.
        trigger.Click();
        Assert.Empty(cut.FindAll("[role=menu]"));

        tcs.SetResult();
        await pending;

        cut.WaitForAssertion(() =>
        {
            var restored = cut.Find("button");
            Assert.Null(restored.GetAttribute("aria-busy"));
            Assert.Null(restored.GetAttribute("aria-disabled"));
            Assert.Null(restored.QuerySelector(".loading-spinner"));
        });

        cut.Find("button").Click();
        Assert.NotEmpty(cut.FindAll("[role=menu]"));
    }

    [Fact]
    public async Task Closing_the_menu_via_Escape_while_async_click_is_pending_marks_trigger_busy_and_restores_on_exception()
    {
        var tcs = new TaskCompletionSource();
        DropdownMenuItem[] asyncItems =
        [
            new()
            {
                Id = "fail",
                Text = "Fail",
                OnClick = Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, async () => await tcs.Task),
            },
        ];
        var cut = Render<DropdownMenu>(p => p
            .Add(x => x.Text, "Actions")
            .Add(x => x.Items, asyncItems));

        cut.Find("button").Click();
        var pending = Item(cut, "Fail").ClickAsync(new MouseEventArgs());

        await cut.WaitForAssertionAsync(() =>
            Assert.Equal("true", cut.FindAll("[role=menuitem]").Single().GetAttribute("aria-busy")));

        var triggerId = cut.Find("button").Id;
        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.Empty(cut.FindAll("[role=menu]"));
        var trigger = cut.Find("button");
        Assert.Equal("true", trigger.GetAttribute("aria-busy"));
        Assert.Equal("true", trigger.GetAttribute("aria-disabled"));
        Assert.False(trigger.HasAttribute("disabled"));
        Assert.NotNull(trigger.QuerySelector(".loading-spinner"));
        cut.WaitForAssertion(() => Assert.Equal(triggerId, _focused[^1]));

        tcs.SetException(new InvalidOperationException("boom"));
        await pending;

        var ex = await Renderer.UnhandledException;
        Assert.IsType<InvalidOperationException>(ex);

        var restored = cut.Find("button");
        Assert.Null(restored.GetAttribute("aria-busy"));
        Assert.Null(restored.GetAttribute("aria-disabled"));
        Assert.Null(restored.QuerySelector(".loading-spinner"));
    }

    [Fact]
    public async Task Closing_the_menu_via_Tab_while_async_click_is_pending_does_not_steal_focus_when_handler_finishes()
    {
        var tcs = new TaskCompletionSource();
        DropdownMenuItem[] asyncItems =
        [
            new()
            {
                Id = "approve",
                Text = "Approve",
                OnClick = Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, async () => await tcs.Task),
            },
        ];
        var cut = Render<DropdownMenu>(p => p
            .Add(x => x.Text, "Actions")
            .Add(x => x.Items, asyncItems));

        cut.Find("button").Click();
        var pending = cut.InvokeAsync(() => Item(cut, "Approve").Click());

        await cut.WaitForAssertionAsync(() =>
            Assert.Equal("true", cut.FindAll("[role=menuitem]").Single().GetAttribute("aria-busy")));

        _focused.Clear();
        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "Tab" });

        Assert.Empty(cut.FindAll("[role=menu]"));
        Assert.DoesNotContain(cut.Find("button").Id, _focused);

        tcs.SetResult();
        await pending;

        Assert.DoesNotContain(cut.Find("button").Id, _focused);
    }

    [Fact]
    public async Task Custom_trigger_without_Label_keeps_accessible_text_while_busy()
    {
        var tcs = new TaskCompletionSource();
        DropdownMenuItem[] asyncItems =
        [
            new()
            {
                Id = "approve",
                Text = "Approve",
                OnClick = Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, async () => await tcs.Task),
            },
        ];
        var cut = Render<DropdownMenu>(p => p
            .Add(x => x.Items, asyncItems)
            .Add(x => x.Trigger, builder =>
            {
                builder.OpenElement(0, "span");
                builder.AddContent(1, "Row menu");
                builder.CloseElement();
            }));

        cut.Find("button").Click();
        var pending = cut.InvokeAsync(() => Item(cut, "Approve").Click());

        await cut.WaitForAssertionAsync(() =>
            Assert.Equal("true", cut.FindAll("[role=menuitem]").Single().GetAttribute("aria-busy")));

        await cut.InvokeAsync(() => cut.Instance.CloseMenu());

        var trigger = cut.Find("button");
        Assert.Equal("true", trigger.GetAttribute("aria-busy"));
        Assert.Equal("true", trigger.GetAttribute("aria-disabled"));
        Assert.NotNull(trigger.QuerySelector(".loading-spinner"));
        var hidden = trigger.QuerySelector(".trazos-visually-hidden");
        Assert.NotNull(hidden);
        Assert.Equal("Row menu", hidden!.TextContent.Trim());

        tcs.SetResult();
        await pending;

        cut.WaitForAssertion(() =>
        {
            var restored = cut.Find("button");
            Assert.Null(restored.GetAttribute("aria-busy"));
            Assert.Null(restored.QuerySelector(".trazos-visually-hidden"));
            Assert.Contains("Row menu", restored.TextContent);
        });
    }
}

/// <summary>RowActions is the DropdownMenu of the secondary actions of a row.</summary>
public class RowActionsTests : BunitContext
{
    public RowActionsTests()
    {
        var module = JSInterop.SetupModule("./_content/Trazos.UI/trazos.js");
        module.SetupVoid("watchMenu", _ => true).SetVoidResult();
        module.SetupVoid("unwatchMenu", _ => true).SetVoidResult();
        module.SetupVoid("focusById", _ => true).SetVoidResult();
    }

    private static readonly DropdownMenuItem[] Items =
    [
        new() { Text = "View detail" },
        new() { Text = "Duplicate" },
        new() { Text = "Delete", Danger = true },
    ];

    [Fact]
    public void The_trigger_is_named_more_actions()
    {
        var cut = Render<RowActions>(p => p.Add(x => x.Items, Items));

        var trigger = cut.Find("button");
        Assert.Equal("More actions", trigger.GetAttribute("aria-label"));
        Assert.Equal("menu", trigger.GetAttribute("aria-haspopup"));
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
    }

    [Fact]
    public void The_name_can_be_given_for_the_row()
    {
        var cut = Render<RowActions>(p => p.Add(x => x.Items, Items).Add(x => x.Label, "Actions of Juan"));

        Assert.Equal("Actions of Juan", cut.Find("button").GetAttribute("aria-label"));
    }

    [Fact]
    public void The_name_comes_from_the_localization()
    {
        Services.AddTrazosUI(o => o.Localization = TrazosLocalization.Spanish());

        var cut = Render<RowActions>(p => p.Add(x => x.Items, Items));

        Assert.Equal("Más acciones", cut.Find("button").GetAttribute("aria-label"));
    }

    [Fact]
    public void An_explicit_name_wins_over_the_localization()
    {
        Services.AddTrazosUI(o => o.Localization = TrazosLocalization.Spanish());

        var cut = Render<RowActions>(p => p.Add(x => x.Items, Items).Add(x => x.Label, "Actions of Juan"));

        Assert.Equal("Actions of Juan", cut.Find("button").GetAttribute("aria-label"));
    }

    [Fact]
    public void The_menu_holds_the_actions_of_the_row()
    {
        var cut = Render<RowActions>(p => p.Add(x => x.Items, Items));

        cut.Find("button").Click();

        Assert.Equal(3, cut.FindAll("[role=menuitem]").Count);
    }

    [Fact]
    public void The_menu_works_inside_the_actions_column_of_a_table()
    {
        var cut = Render<PayrollTableWithMenu>();

        var trigger = cut.Find(".trazos-table-actions button");
        Assert.Equal("More actions", trigger.GetAttribute("aria-label"));

        trigger.Click();

        Assert.Equal(3, cut.FindAll("[role=menuitem]").Count);
    }

    [Fact]
    public async Task Closing_RowActions_while_an_async_click_is_pending_shows_spinner_on_trigger_and_restores_when_done()
    {
        var tcs = new TaskCompletionSource();
        DropdownMenuItem[] asyncItems =
        [
            new()
            {
                Id = "delete",
                Text = "Delete",
                Danger = true,
                OnClick = Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, async () => await tcs.Task),
            },
        ];
        var cut = Render<RowActions>(p => p.Add(x => x.Items, asyncItems));

        cut.Find("button").Click();
        var pending = cut.InvokeAsync(() => cut.FindAll("[role=menuitem]").Single().Click());

        await cut.WaitForAssertionAsync(() =>
            Assert.Equal("true", cut.FindAll("[role=menuitem]").Single().GetAttribute("aria-busy")));

        // Browser outside-click closes the menu while the async action is still running.
        await cut.InvokeAsync(() => cut.FindComponent<DropdownMenu>().Instance.CloseMenu());

        Assert.Empty(cut.FindAll("[role=menu]"));
        var trigger = cut.Find("button");
        Assert.Equal("More actions", trigger.GetAttribute("aria-label"));
        Assert.Equal("true", trigger.GetAttribute("aria-busy"));
        Assert.Equal("true", trigger.GetAttribute("aria-disabled"));
        Assert.False(trigger.HasAttribute("disabled"));
        Assert.NotNull(trigger.QuerySelector(".loading-spinner"));
        Assert.NotNull(trigger.QuerySelector(".trazos-visually-hidden .trazos-row-actions-icon"));

        tcs.SetResult();
        await pending;

        cut.WaitForAssertion(() =>
        {
            var restored = cut.Find("button");
            Assert.Equal("More actions", restored.GetAttribute("aria-label"));
            Assert.Null(restored.GetAttribute("aria-busy"));
            Assert.Null(restored.GetAttribute("aria-disabled"));
            Assert.Null(restored.QuerySelector(".loading-spinner"));
            Assert.Null(restored.QuerySelector(".trazos-visually-hidden"));
            Assert.NotNull(restored.QuerySelector(".trazos-row-actions-icon"));
        });
    }
}
