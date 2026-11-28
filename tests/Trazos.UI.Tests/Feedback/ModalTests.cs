using Microsoft.AspNetCore.Components.Web;
using Trazos.UI.Components;
using Trazos.UI.Extensions;

namespace Trazos.UI.Tests.Feedback;

public class ModalTests : BunitContext
{
    private string? _focusedId;
    private int _focusCalls;

    public ModalTests()
    {
        Services.AddTrazosUI();

        // The modal asks the browser to move the focus into the dialog through the
        // library's own JS module, the same one the skip link uses.
        var module = JSInterop.SetupModule("./_content/Trazos.UI/trazos.js");
        _module = module;
        foreach (var focusing in new[] { "focusById", "trapFocus" })
        {
            module.SetupVoid(focusing, invocation =>
            {
                _focusCalls++;
                _focusedId = invocation.Arguments.Count > 0 ? invocation.Arguments[0] as string : null;
                return true;
            });
        }
        module.SetupVoid("releaseFocus", _ => true).SetVoidResult();
    }

    private readonly BunitJSModuleInterop _module;

    [Fact]
    public void Opening_traps_the_focus_in_the_dialog_and_closing_gives_it_back()
    {
        var cut = Render<Modal>(p => p.Add(x => x.IsOpen, true).Add(x => x.Title, "Edit"));
        var dialogId = cut.Find("div[role='dialog']").Id;

        cut.WaitForAssertion(() =>
            Assert.Equal(dialogId, Assert.Single(_module.Invocations, i => i.Identifier == "trapFocus").Arguments[0]));

        cut.Render(p => p.Add(x => x.IsOpen, false));

        cut.WaitForAssertion(() =>
            Assert.Equal(dialogId, Assert.Single(_module.Invocations, i => i.Identifier == "releaseFocus").Arguments[0]));
    }

    [Fact]
    public void The_modal_is_a_dialog_named_by_its_title()
    {
        var cut = Render<Modal>(p => p.Add(x => x.IsOpen, true).Add(x => x.Title, "Edit event"));

        var dialog = cut.Find("div[role='dialog']");
        Assert.Equal("true", dialog.GetAttribute("aria-modal"));

        var title = cut.Find("h3.modal-title");
        Assert.Equal("Edit event", title.TextContent);
        Assert.Equal(title.Id, dialog.GetAttribute("aria-labelledby"));
    }

    [Fact]
    public void A_modal_without_a_title_is_not_named()
    {
        var cut = Render<Modal>(p => p.Add(x => x.IsOpen, true));

        Assert.Null(cut.Find("div[role='dialog']").GetAttribute("aria-labelledby"));
    }

    [Fact]
    public void The_close_button_has_an_accessible_name()
    {
        var cut = Render<Modal>(p => p.Add(x => x.IsOpen, true));

        Assert.Equal("Cerrar", cut.Find("button.modal-close").GetAttribute("aria-label"));
    }

    [Fact]
    public void The_close_label_can_be_overridden()
    {
        var cut = Render<Modal>(p => p.Add(x => x.IsOpen, true).Add(x => x.CloseLabel, "Close"));

        Assert.Equal("Close", cut.Find("button.modal-close").GetAttribute("aria-label"));
    }

    [Fact]
    public void Escape_closes_the_modal()
    {
        var closed = false;
        var cut = Render<Modal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, () => closed = true));

        cut.Find("div[role='dialog']").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.True(closed);
        Assert.Empty(cut.FindAll("div[role='dialog']"));
    }

    [Fact]
    public void The_modal_moves_the_focus_into_the_dialog_when_it_opens()
    {
        var cut = Render<Modal>(p => p.Add(x => x.IsOpen, true));

        var dialog = cut.Find("div[role='dialog']");
        Assert.Equal("-1", dialog.GetAttribute("tabindex"));
        cut.WaitForAssertion(() => Assert.Equal(dialog.Id, _focusedId));
    }

    [Fact]
    public void A_closed_modal_shows_nothing()
    {
        var cut = Render<Modal>(p => p.Add(x => x.IsOpen, false).Add(x => x.Title, "Edit event"));

        Assert.Empty(cut.FindAll("div[role='dialog']"));
        Assert.Empty(cut.FindAll("button.modal-close"));
    }

    [Fact]
    public void The_close_button_closes_the_modal()
    {
        var closed = false;
        var cut = Render<Modal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, () => closed = true));

        cut.Find("button.modal-close").Click();

        Assert.True(closed);
        Assert.Empty(cut.FindAll("div[role='dialog']"));
    }

    [Fact]
    public void The_backdrop_closes_the_modal_but_a_click_inside_does_not()
    {
        var closed = 0;
        var inside = 0;
        var cut = Render<Modal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, () => closed++)
            .AddChildContent<Button>(b => b.Add(x => x.OnClick, () => inside++)));

        cut.Find(".modal-body button").Click();
        Assert.Equal(1, inside);
        Assert.Equal(0, closed);

        cut.Find(".modal-backdrop").Click();
        Assert.Equal(1, closed);
    }

    [Fact]
    public void The_backdrop_does_not_close_the_modal_when_it_is_turned_off()
    {
        var closed = 0;
        var cut = Render<Modal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.CloseOnBackdropClick, false)
            .Add(x => x.OnClose, () => closed++));

        cut.Find(".modal-backdrop").Click();

        Assert.Equal(0, closed);
    }

    [Fact]
    public void A_backdrop_click_that_does_not_close_the_modal_keeps_the_focus_inside_it()
    {
        var cut = Render<Modal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.CloseOnBackdropClick, false));

        var dialog = cut.Find("div[role='dialog']");
        cut.WaitForAssertion(() => Assert.Equal(1, _focusCalls));

        cut.Find(".modal-backdrop").Click();

        // The focus comes back to the dialog, so Escape still closes it.
        cut.WaitForAssertion(() => Assert.Equal(2, _focusCalls));
        Assert.Equal(dialog.Id, _focusedId);
    }

    [Fact]
    public async Task Disposing_a_closed_modal_calls_no_JS()
    {
        var cut = Render<Modal>(p => p.Add(x => x.IsOpen, false));

        await cut.Instance.DisposeAsync();

        Assert.Empty(_module.Invocations);
    }

    [Fact]
    public async Task Disposing_an_open_modal_gives_the_focus_back()
    {
        var cut = Render<Modal>(p => p.Add(x => x.IsOpen, true).Add(x => x.Title, "Edit"));
        var dialogId = cut.Find("div[role='dialog']").Id;
        cut.WaitForAssertion(() => Assert.Contains(_module.Invocations, i => i.Identifier == "trapFocus"));

        await cut.Instance.DisposeAsync();

        Assert.Equal(dialogId, Assert.Single(_module.Invocations, i => i.Identifier == "releaseFocus").Arguments[0]);
    }
}

/// <summary>The close button takes its name from the registered localization.</summary>
public class ModalLocalizationTests : BunitContext
{
    public ModalLocalizationTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddTrazosUI(o => o.Localization = TrazosLocalization.English());
    }

    [Fact]
    public void The_close_label_comes_from_the_localization()
    {
        var cut = Render<Modal>(p => p.Add(x => x.IsOpen, true));

        Assert.Equal("Close", cut.Find("button.modal-close").GetAttribute("aria-label"));
    }

    [Fact]
    public void An_explicit_close_label_wins_over_the_localization()
    {
        var cut = Render<Modal>(p => p.Add(x => x.IsOpen, true).Add(x => x.CloseLabel, "Cerrar"));

        Assert.Equal("Cerrar", cut.Find("button.modal-close").GetAttribute("aria-label"));
    }
}
