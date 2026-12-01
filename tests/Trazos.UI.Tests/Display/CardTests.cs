using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Trazos.UI.Components;

namespace Trazos.UI.Tests.Display;

public class CardTests : BunitContext
{
    private readonly BunitJSModuleInterop _module;

    public CardTests()
    {
        _module = JSInterop.SetupModule("./_content/Trazos.UI/trazos.js");
        _module.SetupVoid("registerCardSpaceGuard").SetVoidResult();
    }
    [Fact]
    public void Plain_card_has_no_role_tabindex_or_aria_pressed()
    {
        var cut = Render<Card>(p => p
            .AddChildContent("Plain content"));

        var card = cut.Find(".trazos-card-box");
        Assert.Null(card.GetAttribute("role"));
        Assert.Null(card.GetAttribute("tabindex"));
        Assert.Null(card.GetAttribute("aria-pressed"));
        Assert.Null(card.GetAttribute("aria-disabled"));
        Assert.DoesNotContain("trazos-card-clickable", card.ClassList);
    }

    [Fact]
    public void Interactive_variant_without_OnClick_or_Selectable_has_no_role_or_tabindex()
    {
        var cut = Render<Card>(p => p
            .Add(x => x.Variant, CardVariant.Interactive)
            .AddChildContent("Hover only"));

        var card = cut.Find(".trazos-card-box");
        Assert.Contains("trazos-card-interactive", card.ClassList);
        Assert.Null(card.GetAttribute("role"));
        Assert.Null(card.GetAttribute("tabindex"));
    }

    [Fact]
    public void Clickable_card_with_OnClick_has_button_role_and_tabindex_zero()
    {
        var cut = Render<Card>(p => p
            .Add(x => x.OnClick, EventCallback.Factory.Create<MouseEventArgs>(this, _ => { }))
            .AddChildContent("Clickable"));

        var card = cut.Find(".trazos-card-box");
        Assert.Equal("button", card.GetAttribute("role"));
        Assert.Equal("0", card.GetAttribute("tabindex"));
        Assert.Contains("trazos-card-clickable", card.ClassList);
    }

    [Fact]
    public async Task Enter_and_Space_keyup_invoke_OnClick_once()
    {
        var clicks = 0;
        var cut = Render<Card>(p => p
            .Add(x => x.OnClick, EventCallback.Factory.Create<MouseEventArgs>(this, _ => clicks++))
            .AddChildContent("Clickable"));

        var card = cut.Find(".trazos-card-box");

        await card.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });
        Assert.Equal(1, clicks);

        await card.KeyDownAsync(new KeyboardEventArgs { Key = " " });
        Assert.Equal(1, clicks);

        await card.KeyUpAsync(new KeyboardEventArgs { Key = " " });
        Assert.Equal(2, clicks);
    }

    [Fact]
    public void Selectable_card_sets_aria_pressed_and_selected_class()
    {
        var unselected = Render<Card>(p => p
            .Add(x => x.Selectable, true)
            .Add(x => x.Selected, false)
            .AddChildContent("Item"));

        var unselectedCard = unselected.Find(".trazos-card-box");
        Assert.Equal("button", unselectedCard.GetAttribute("role"));
        Assert.Equal("0", unselectedCard.GetAttribute("tabindex"));
        Assert.Equal("false", unselectedCard.GetAttribute("aria-pressed"));
        Assert.DoesNotContain("trazos-card-selected", unselectedCard.ClassList);

        var selected = Render<Card>(p => p
            .Add(x => x.Selectable, true)
            .Add(x => x.Selected, true)
            .AddChildContent("Item"));

        var selectedCard = selected.Find(".trazos-card-box");
        Assert.Equal("true", selectedCard.GetAttribute("aria-pressed"));
        Assert.Contains("trazos-card-selected", selectedCard.ClassList);
    }

    [Fact]
    public void Badge_slot_renders_in_badge_wrapper()
    {
        var cut = Render<Card>(p => p
            .Add(x => x.Badge, (RenderFragment)(b => b.AddContent(0, "3")))
            .AddChildContent("Item"));

        var badge = cut.Find(".trazos-card-badge");
        Assert.Equal("3", badge.TextContent);
    }

    [Fact]
    public async Task Disabled_clickable_card_sets_aria_disabled_omits_tabindex_and_ignores_activation()
    {
        var clicks = 0;
        var cut = Render<Card>(p => p
            .Add(x => x.OnClick, EventCallback.Factory.Create<MouseEventArgs>(this, _ => clicks++))
            .Add(x => x.Disabled, true)
            .AddChildContent("Disabled"));

        var card = cut.Find(".trazos-card-box");
        Assert.Equal("button", card.GetAttribute("role"));
        Assert.Equal("true", card.GetAttribute("aria-disabled"));
        Assert.Null(card.GetAttribute("tabindex"));
        Assert.Contains("trazos-card-disabled", card.ClassList);

        await card.ClickAsync(new MouseEventArgs());
        await card.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });
        await card.KeyUpAsync(new KeyboardEventArgs { Key = " " });
        Assert.Equal(0, clicks);
    }

    [Fact]
    public async Task Enter_ignores_repeat_keydown_and_does_not_fire_on_keyup()
    {
        var clicks = 0;
        var cut = Render<Card>(p => p
            .Add(x => x.OnClick, EventCallback.Factory.Create<MouseEventArgs>(this, _ => clicks++))
            .AddChildContent("Clickable"));

        var card = cut.Find(".trazos-card-box");

        await card.KeyDownAsync(new KeyboardEventArgs { Key = "Enter", Repeat = false });
        Assert.Equal(1, clicks);

        await card.KeyDownAsync(new KeyboardEventArgs { Key = "Enter", Repeat = true });
        Assert.Equal(1, clicks);

        await card.KeyUpAsync(new KeyboardEventArgs { Key = "Enter" });
        Assert.Equal(1, clicks);
    }

    [Fact]
    public void Interactive_card_registers_space_guard_and_plain_card_does_not()
    {
        Render<Card>(p => p.AddChildContent("Plain"));
        Assert.Empty(_module.Invocations);

        Render<Card>(p => p
            .Add(x => x.OnClick, EventCallback.Factory.Create<MouseEventArgs>(this, _ => { }))
            .AddChildContent("Clickable"));

        _module.VerifyInvoke("registerCardSpaceGuard", 1);
    }

    [Fact]
    public async Task Interactive_card_renders_and_activates_in_strict_JSInterop_without_SetupModule()
    {
        using var ctx = new BunitContext();
        var clicks = 0;
        var cut = ctx.Render<Card>(p => p
            .Add(x => x.OnClick, EventCallback.Factory.Create<MouseEventArgs>(this, _ => clicks++))
            .AddChildContent("Clickable"));

        await cut.Find(".trazos-card-box").ClickAsync(new MouseEventArgs());
        Assert.Equal(1, clicks);
    }

    [Fact]
    public async Task Interactive_card_renders_and_activates_in_loose_JSInterop()
    {
        using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        var clicks = 0;
        var cut = ctx.Render<Card>(p => p
            .Add(x => x.OnClick, EventCallback.Factory.Create<MouseEventArgs>(this, _ => clicks++))
            .AddChildContent("Clickable"));

        await cut.Find(".trazos-card-box").ClickAsync(new MouseEventArgs());
        Assert.Equal(1, clicks);
    }
}
