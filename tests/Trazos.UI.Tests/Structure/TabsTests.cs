using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.DependencyInjection;
using Trazos.UI.Components;
using Trazos.UI.Extensions;

namespace Trazos.UI.Tests.Structure;

public class TabsTests : BunitContext
{
    private BunitNavigationManager Navigation =>
        Services.GetRequiredService<NavigationManager>() as BunitNavigationManager
        ?? throw new InvalidOperationException("The bUnit navigation manager is not registered.");

    /// <summary>The parameters of a Tabs component with the given items.</summary>
    private static Action<ComponentParameterCollectionBuilder<Tabs>> TabsWith(bool bindToQuery, params (string? Key, string Title)[] items) =>
        parameters =>
        {
            parameters.Add(x => x.BindToQuery, bindToQuery);
            foreach (var (key, title) in items)
            {
                parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, key).Add(x => x.Title, title));
            }
        };

    private static int ActiveIndex(IRenderedComponent<Tabs> cut)
    {
        var buttons = cut.FindAll("button.trazos-tab-btn");
        for (var i = 0; i < buttons.Count; i++)
        {
            if (buttons[i].ClassList.Contains("trazos-tab-btn--active")) return i;
        }

        return -1;
    }

    [Fact]
    public void Selects_the_tab_of_the_query_string_on_the_first_render()
    {
        Navigation.NavigateTo("/events?tab=beta");

        var cut = Render<Tabs>(TabsWith(true, ("alpha", "Alpha"), ("beta", "Beta")));

        cut.WaitForAssertion(() => Assert.Equal(1, ActiveIndex(cut)));
    }

    [Fact]
    public void Matches_the_key_of_the_query_string_without_caring_about_the_case()
    {
        Navigation.NavigateTo("/events?tab=BETA");

        var cut = Render<Tabs>(TabsWith(true, ("alpha", "Alpha"), ("beta", "Beta")));

        cut.WaitForAssertion(() => Assert.Equal(1, ActiveIndex(cut)));
    }

    [Fact]
    public void Falls_back_to_the_index_when_the_tabs_have_no_key()
    {
        Navigation.NavigateTo("/events?tab=1");

        var cut = Render<Tabs>(TabsWith(true, (null, "One"), (null, "Two"), (null, "Three")));

        cut.WaitForAssertion(() => Assert.Equal(1, ActiveIndex(cut)));
    }

    [Fact]
    public void Keeps_the_default_tab_when_the_query_string_has_an_unknown_value()
    {
        Navigation.NavigateTo("/events?tab=nope");

        var cut = Render<Tabs>(TabsWith(true, ("alpha", "Alpha"), ("beta", "Beta")));

        cut.WaitForAssertion(() => Assert.Equal(0, ActiveIndex(cut)));
    }

    [Fact]
    public void Reads_the_tab_from_a_query_parameter_with_another_name()
    {
        Navigation.NavigateTo("/events?section=beta");

        var cut = Render<Tabs>(parameters =>
        {
            parameters.Add(x => x.BindToQuery, true);
            parameters.Add(x => x.QueryParameter, "section");
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "alpha").Add(x => x.Title, "Alpha"));
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "beta").Add(x => x.Title, "Beta"));
        });

        cut.WaitForAssertion(() => Assert.Equal(1, ActiveIndex(cut)));
    }

    [Fact]
    public void Writes_the_selected_tab_to_the_query_string_and_keeps_the_other_parameters()
    {
        Navigation.NavigateTo("/events?tab=alpha&filter=open");

        var cut = Render<Tabs>(TabsWith(true, ("alpha", "Alpha"), ("beta", "Beta")));
        cut.WaitForAssertion(() => Assert.Equal(0, ActiveIndex(cut)));

        cut.FindAll("button.trazos-tab-btn")[1].Click();

        var navigation = Navigation.History.First();
        Assert.Contains("tab=beta", navigation.Uri);
        Assert.Contains("filter=open", navigation.Uri);
        Assert.StartsWith("http://localhost/events?", navigation.Uri);
    }

    [Fact]
    public void Replaces_the_history_entry_instead_of_adding_one()
    {
        Navigation.NavigateTo("/events?tab=alpha");

        var cut = Render<Tabs>(TabsWith(true, ("alpha", "Alpha"), ("beta", "Beta")));
        cut.WaitForAssertion(() => Assert.Equal(0, ActiveIndex(cut)));

        cut.FindAll("button.trazos-tab-btn")[1].Click();

        Assert.True(Navigation.History.First().Options.ReplaceHistoryEntry);
    }

    [Fact]
    public void Writes_the_index_of_a_tab_without_a_key()
    {
        Navigation.NavigateTo("/events");

        var cut = Render<Tabs>(TabsWith(true, (null, "One"), (null, "Two")));

        cut.FindAll("button.trazos-tab-btn")[1].Click();

        Assert.Contains("tab=1", Navigation.History.First().Uri);
    }

    [Fact]
    public void Leaves_the_url_alone_when_BindToQuery_is_off()
    {
        Navigation.NavigateTo("/events?tab=alpha");
        var navigationsBefore = Navigation.History.Count;

        var cut = Render<Tabs>(TabsWith(false, ("alpha", "Alpha"), ("beta", "Beta")));

        cut.FindAll("button.trazos-tab-btn")[1].Click();

        Assert.Equal(navigationsBefore, Navigation.History.Count);
        Assert.Equal("http://localhost/events?tab=alpha", Navigation.Uri);
        Assert.Equal(1, ActiveIndex(cut));
    }

    [Fact]
    public void Selects_the_tab_of_the_url_when_the_location_changes()
    {
        Navigation.NavigateTo("/events?tab=alpha");

        var cut = Render<Tabs>(TabsWith(true, ("alpha", "Alpha"), ("beta", "Beta")));
        cut.WaitForAssertion(() => Assert.Equal(0, ActiveIndex(cut)));

        // The browser goes back or forward to another URL.
        Navigation.NavigateTo("/events?tab=beta");

        cut.WaitForAssertion(() => Assert.Equal(1, ActiveIndex(cut)));
    }

    [Fact]
    public void Raises_the_changed_callbacks_when_the_tab_changes()
    {
        Navigation.NavigateTo("/events?tab=alpha");

        var indexes = new List<int>();
        var keys = new List<string?>();

        var cut = Render<Tabs>(parameters =>
        {
            parameters.Add(x => x.BindToQuery, true);
            parameters.Add(x => x.ActiveIndexChanged, EventCallback.Factory.Create<int>(this, value => indexes.Add(value)));
            parameters.Add(x => x.ActiveKeyChanged, EventCallback.Factory.Create<string?>(this, value => keys.Add(value)));
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "alpha").Add(x => x.Title, "Alpha"));
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "beta").Add(x => x.Title, "Beta"));
        });
        cut.WaitForAssertion(() => Assert.Equal([0], indexes));

        cut.FindAll("button.trazos-tab-btn")[1].Click();

        // The tab of the query string, then the one the user picked: once each.
        Assert.Equal([0, 1], indexes);
        Assert.Equal(["alpha", "beta"], keys);
    }

    [Fact]
    public void Selects_tab_and_updates_query_when_ActiveKey_changes_after_a_click()
    {
        Navigation.NavigateTo("/events?tab=a");

        var currentKey = "a";
        var cut = Render<Tabs>(parameters =>
        {
            parameters.Add(x => x.BindToQuery, true);
            parameters.Add(x => x.ActiveKey, currentKey);
            parameters.Add(x => x.ActiveKeyChanged, EventCallback.Factory.Create<string?>(this, value => currentKey = value ?? ""));
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "a").Add(x => x.Title, "Alpha"));
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "b").Add(x => x.Title, "Beta"));
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "c").Add(x => x.Title, "Gamma"));
        });
        cut.WaitForAssertion(() => Assert.Equal(0, ActiveIndex(cut)));

        cut.FindAll("button.trazos-tab-btn")[1].Click();
        Assert.Equal(1, ActiveIndex(cut));
        Assert.Contains("tab=b", Navigation.Uri);
        var historyAfterClick = Navigation.History.Count;
        var locationChanges = 0;
        Navigation.LocationChanged += (_, _) => locationChanges++;

        cut.Render(parameters =>
        {
            parameters.Add(x => x.ActiveKey, "c");
        });

        Assert.Equal(2, ActiveIndex(cut));
        Assert.Contains("tab=c", Navigation.Uri);
        Assert.Equal(1, locationChanges);
        Assert.Equal(historyAfterClick, Navigation.History.Count);
    }

    [Fact]
    public void Keeps_clicked_tab_when_parent_rerenders_with_unchanged_ActiveKey()
    {
        Navigation.NavigateTo("/events?tab=a");

        var cut = Render<Tabs>(parameters =>
        {
            parameters.Add(x => x.BindToQuery, true);
            parameters.Add(x => x.ActiveKey, "a");
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "a").Add(x => x.Title, "Alpha"));
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "b").Add(x => x.Title, "Beta"));
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "c").Add(x => x.Title, "Gamma"));
        });
        cut.WaitForAssertion(() => Assert.Equal(0, ActiveIndex(cut)));

        cut.FindAll("button.trazos-tab-btn")[1].Click();
        Assert.Equal(1, ActiveIndex(cut));
        var historyAfterClick = Navigation.History.Count;

        // Unrelated re-render passing the same ActiveKey="a" must not override the user's click.
        cut.Render(parameters =>
        {
            parameters.Add(x => x.ActiveKey, "a");
        });

        Assert.Equal(1, ActiveIndex(cut));
        Assert.Contains("tab=b", Navigation.Uri);
        Assert.Equal(historyAfterClick, Navigation.History.Count);
    }

    [Fact]
    public void Back_navigation_still_works_after_programmatic_ActiveKey_change()
    {
        Navigation.NavigateTo("/events?tab=a");

        var currentKey = "a";
        var cut = Render<Tabs>(parameters =>
        {
            parameters.Add(x => x.BindToQuery, true);
            parameters.Add(x => x.ActiveKey, currentKey);
            parameters.Add(x => x.ActiveKeyChanged, EventCallback.Factory.Create<string?>(this, value => currentKey = value ?? ""));
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "a").Add(x => x.Title, "Alpha"));
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "b").Add(x => x.Title, "Beta"));
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "c").Add(x => x.Title, "Gamma"));
        });
        cut.WaitForAssertion(() => Assert.Equal(0, ActiveIndex(cut)));
        var historyBefore = Navigation.History.Count;
        var locationChanges = 0;
        Navigation.LocationChanged += (_, _) => locationChanges++;

        cut.Render(parameters =>
        {
            parameters.Add(x => x.ActiveKey, "c");
        });
        Assert.Equal(2, ActiveIndex(cut));
        Assert.Equal(1, locationChanges);
        Assert.Equal(historyBefore, Navigation.History.Count);

        Navigation.NavigateTo("/events?tab=b");
        cut.WaitForAssertion(() => Assert.Equal(1, ActiveIndex(cut)));
    }

    [Fact]
    public async Task Click_with_async_ActiveKeyChanged_navigates_only_once()
    {
        Navigation.NavigateTo("/events?tab=a");

        var currentKey = "a";
        var rendered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var initialSynced = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        IRenderedComponent<Tabs>? cut = null;
        cut = Render<Tabs>(parameters =>
        {
            parameters.Add(x => x.BindToQuery, true);
            parameters.Add(x => x.ActiveKey, currentKey);
            parameters.Add(x => x.ActiveKeyChanged, EventCallback.Factory.Create<string?>(this, async value =>
            {
                await Task.Yield();
                await rendered.Task;
                currentKey = value ?? "";
                cut!.Render(p => p.Add(x => x.ActiveKey, currentKey));
                initialSynced.TrySetResult();
            }));
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "a").Add(x => x.Title, "Alpha"));
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "b").Add(x => x.Title, "Beta"));
            parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Key, "c").Add(x => x.Title, "Gamma"));
        });
        rendered.SetResult();
        await initialSynced.Task;
        cut.WaitForAssertion(() => Assert.Equal(0, ActiveIndex(cut)));
        var historyBefore = Navigation.History.Count;
        var locationChanges = 0;
        Navigation.LocationChanged += (_, _) => locationChanges++;

        await cut.FindAll("button.trazos-tab-btn")[1].ClickAsync();

        cut.WaitForAssertion(() => Assert.Equal(1, ActiveIndex(cut)));
        Assert.Contains("tab=b", Navigation.Uri);
        Assert.Equal(1, locationChanges);
        Assert.Equal(historyBefore, Navigation.History.Count);
    }

    private static Action<ComponentParameterCollectionBuilder<Tabs>> SixTabs(TabsOverflow? overflow = null, int activeIndex = 0) =>
        parameters =>
        {
            if (overflow is { } value) parameters.Add(x => x.Overflow, value);
            parameters.Add(x => x.ActiveIndex, activeIndex);
            foreach (var title in new[] { "A", "B", "C", "D", "E", "F" })
            {
                parameters.AddChildContent<TabItem>(tab => tab.Add(x => x.Title, title));
            }
        };

    [Fact]
    public void Wraps_by_default()
    {
        Services.AddTrazosUI();

        var cut = Render<Tabs>(SixTabs());

        Assert.DoesNotContain("trazos-tabs-scroll", cut.Find(".trazos-tabs").ClassList);
    }

    [Fact]
    public void Scrolls_with_Overflow_Scroll_and_keeps_the_active_tab_in_view()
    {
        Services.AddTrazosUI();
        var module = JSInterop.SetupModule("./_content/Trazos.UI/trazos.js");
        module.SetupVoid("scrollActiveTabIntoView", _ => true).SetVoidResult();

        var cut = Render<Tabs>(SixTabs(TabsOverflow.Scroll));
        var nav = cut.Find("[role='tablist']");

        Assert.Contains("trazos-tabs-scroll", cut.Find(".trazos-tabs").ClassList);
        cut.WaitForAssertion(() =>
            Assert.Equal(nav.Id, Assert.Single(module.Invocations, i => i.Identifier == "scrollActiveTabIntoView").Arguments[0]));

        cut.FindAll("button.trazos-tab-btn")[4].Click();

        cut.WaitForAssertion(() => Assert.Equal(2, module.Invocations.Count(i => i.Identifier == "scrollActiveTabIntoView")));

        // Rendering again on the same tab does not scroll again.
        cut.Render();
        Assert.Equal(2, module.Invocations.Count(i => i.Identifier == "scrollActiveTabIntoView"));
    }

    [Fact]
    public void Takes_the_overflow_of_the_options_and_an_explicit_value_wins()
    {
        Services.AddTrazosUI(o => o.TabsOverflow = TabsOverflow.Scroll);
        JSInterop.Mode = JSRuntimeMode.Loose;

        Assert.Contains("trazos-tabs-scroll", Render<Tabs>(SixTabs()).Find(".trazos-tabs").ClassList);
        Assert.DoesNotContain("trazos-tabs-scroll", Render<Tabs>(SixTabs(TabsOverflow.Wrap)).Find(".trazos-tabs").ClassList);
    }

    [Fact]
    public void Wrapping_tabs_never_call_JavaScript()
    {
        Services.AddTrazosUI();

        var cut = Render<Tabs>(SixTabs(activeIndex: 5));
        cut.FindAll("button.trazos-tab-btn")[2].Click();

        Assert.Empty(JSInterop.Invocations);
    }

    [Fact]
    public void Scrolling_tabs_render_without_a_configured_JS_runtime()
    {
        Services.AddTrazosUI();

        var cut = Render<Tabs>(SixTabs(TabsOverflow.Scroll));

        Assert.Equal(6, cut.FindAll("button.trazos-tab-btn").Count);
    }

    [Theory]
    [InlineData("src/Trazos.UI/Components/Tabs/Tabs.razor.css")]
    [InlineData("packages/react/src/components/Tabs/Tabs.css")]
    public void Scrolling_tabs_keep_one_row_and_draw_the_line_inside_it(string path)
    {
        var css = File.ReadAllText(Trazos.UI.Tests.Fixtures.RepoPaths.File(path));

        Assert.Contains(".trazos-tabs-scroll > .trazos-tabs-nav {\n    flex-wrap: nowrap;\n    overflow-x: auto;", css.ReplaceLineEndings("\n"));
        Assert.Contains("transition-property: color, background-color, border-color, box-shadow;", css);
        Assert.Contains(".trazos-tabs-scroll.trazos-tabs-underline > .trazos-tabs-nav {\n    border-bottom: none;\n    box-shadow: inset 0 -2px 0 var(--trazos-border);", css.ReplaceLineEndings("\n"));
        Assert.Contains(".trazos-tabs-scroll.trazos-tabs-contained > .trazos-tabs-nav {\n    border-bottom: none;\n    box-shadow: inset 0 -1px 0 var(--trazos-border);", css.ReplaceLineEndings("\n"));
    }
}
