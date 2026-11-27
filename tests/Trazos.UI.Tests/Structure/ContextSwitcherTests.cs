using Trazos.UI.Components;
using Trazos.UI.Extensions;

namespace Trazos.UI.Tests.Structure;

/// <summary>
/// The ContextSwitcher picks the context the app works in, such as the active company, and
/// can keep the choice in the session storage.
/// </summary>
public class ContextSwitcherTests : BunitContext
{
    private readonly List<string> _stored = [];
    private int _reads;

    /// <summary>
    /// Sets up the library's JS module, the one that keeps the choice in the session storage.
    /// </summary>
    private void SetupJs(string? stored = null)
    {
        var module = JSInterop.SetupModule("./_content/Trazos.UI/trazos.js");
        module.SetupVoid("watchMenu", _ => true).SetVoidResult();
        module.SetupVoid("unwatchMenu", _ => true).SetVoidResult();
        module.SetupVoid("focusById", _ => true).SetVoidResult();
        module.Setup<string?>("getSessionItem", _ =>
        {
            _reads++;
            return true;
        }).SetResult(stored);
        module.SetupVoid("setSessionItem", invocation =>
        {
            var key = invocation.Arguments.Count > 0 ? invocation.Arguments[0] as string ?? string.Empty : string.Empty;
            var value = invocation.Arguments.Count > 1 ? invocation.Arguments[1] as string ?? string.Empty : string.Empty;
            _stored.Add($"{key}={value}");
            return true;
        }).SetVoidResult();
    }

    private static readonly ContextSwitcherItem[] Items =
    [
        new() { Id = "acme", Label = "Acme S.A.S.", Description = "900.123.456-7" },
        new() { Id = "globex", Label = "Globex Ltda.", Description = "900.987.654-3" },
        new() { Id = "initech", Label = "Initech", Description = "901.555.111-2" },
    ];

    private IRenderedComponent<ContextSwitcher> RenderSwitcher(Action<ComponentParameterCollectionBuilder<ContextSwitcher>>? extra = null) =>
        Render<ContextSwitcher>(p =>
        {
            p.Add(x => x.Items, Items);
            extra?.Invoke(p);
        });

    [Fact]
    public void The_trigger_is_a_listbox_button_named_by_its_label()
    {
        SetupJs();
        var cut = RenderSwitcher();

        var trigger = cut.Find("button");
        Assert.Equal("listbox", trigger.GetAttribute("aria-haspopup"));
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        Assert.NotNull(trigger.GetAttribute("aria-controls"));
        // The name of the trigger is its label and the context it shows.
        var labelledBy = (trigger.GetAttribute("aria-labelledby") ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, labelledBy.Length);
        Assert.Equal("Active context", cut.Find($"#{labelledBy[0]}").TextContent.Trim());
        Assert.Equal("Select…", cut.Find($"#{labelledBy[1]}").TextContent.Trim());
    }

    [Fact]
    public void Choosing_a_context_reports_it_and_closes_the_list()
    {
        SetupJs();
        string? chosen = null;
        var cut = RenderSwitcher(p => p.Add(x => x.ValueChanged, (string? value) => chosen = value));

        cut.Find("button").Click();
        cut.FindAll("[role=option]")[1].Click();

        Assert.Equal("globex", chosen);
        Assert.Empty(cut.FindAll("[role=listbox]"));
    }

    [Fact]
    public void The_chosen_context_is_marked_and_shown_in_the_trigger()
    {
        SetupJs();
        var cut = RenderSwitcher(p => p.Add(x => x.Value, "globex"));

        cut.Find("button").Click();

        var marked = cut.FindAll("[role=option]").Single(option => option.GetAttribute("aria-selected") == "true");
        Assert.Equal("Globex Ltda.", marked.QuerySelector(".trazos-menu-item-text")!.TextContent.Trim());
        Assert.Equal("Globex Ltda.", cut.Find(".trazos-context-switcher-value").TextContent.Trim());
    }

    [Fact]
    public void The_choice_is_kept_in_the_session_storage()
    {
        SetupJs();
        var cut = RenderSwitcher(p => p.Add(x => x.StorageKey, "trazos-context"));

        cut.Find("button").Click();
        cut.FindAll("[role=option]")[1].Click();

        cut.WaitForAssertion(() => Assert.Equal(["trazos-context=globex"], _stored));
    }

    [Fact]
    public void The_choice_is_restored_from_the_session_storage()
    {
        SetupJs("globex");
        string? chosen = null;
        var cut = RenderSwitcher(p => p
            .Add(x => x.StorageKey, "trazos-context")
            .Add(x => x.ValueChanged, (string? value) => chosen = value));

        cut.WaitForAssertion(() => Assert.Equal("globex", chosen));
        Assert.Equal("Globex Ltda.", cut.Find(".trazos-context-switcher-value").TextContent.Trim());
    }

    [Fact]
    public void A_context_that_is_not_in_the_list_is_ignored()
    {
        SetupJs("unknown");
        string? chosen = null;
        var cut = RenderSwitcher(p => p
            .Add(x => x.StorageKey, "trazos-context")
            .Add(x => x.ValueChanged, (string? value) => chosen = value));

        cut.WaitForAssertion(() => Assert.Equal(1, _reads));
        Assert.Null(chosen);
        Assert.Equal("Select…", cut.Find(".trazos-context-switcher-value").TextContent.Trim());
    }

    [Fact]
    public void The_label_comes_from_the_localization()
    {
        SetupJs();
        Services.AddTrazosUI(o => o.Localization = TrazosLocalization.Spanish());

        var cut = RenderSwitcher();

        Assert.Equal("Contexto activo", cut.Find(".trazos-visually-hidden").TextContent.Trim());
    }

    [Fact]
    public void The_filter_box_appears_only_with_a_long_list()
    {
        SetupJs();
        var cut = RenderSwitcher();

        cut.Find("button").Click();

        Assert.Empty(cut.FindAll(".trazos-menu-filter-input"));
    }

    [Fact]
    public void The_filter_box_appears_with_more_than_eight_contexts()
    {
        SetupJs();
        var many = Enumerable.Range(0, 9)
            .Select(index => new ContextSwitcherItem { Id = $"c{index}", Label = $"Company {index}" })
            .ToArray();
        var cut = Render<ContextSwitcher>(p => p.Add(x => x.Items, many));

        cut.Find("button").Click();

        Assert.Single(cut.FindAll(".trazos-menu-filter-input"));
    }
}
