using Microsoft.Extensions.DependencyInjection;
using Trazos.UI.Components;
using Trazos.UI.Extensions;
using Trazos.UI.Services;

namespace Trazos.UI.Tests.Feedback;

public class ConfirmDialogTests : BunitContext
{
    public ConfirmDialogTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddTrazosUI();
    }

    [Fact]
    public async Task The_cancel_button_is_quieter_than_the_confirm_one()
    {
        var cut = Render<ConfirmDialogContainer>();
        var service = Services.GetRequiredService<IDialogService>();

        Task<bool> pending = null!;
        await cut.InvokeAsync(() => { pending = service.ConfirmAsync(new ConfirmDialogOptions(Message: "Remove it.")); });
        cut.WaitForElement(".trazos-confirm-message");

        var buttons = cut.FindAll(".modal-footer button");
        Assert.Equal(2, buttons.Count);
        Assert.Contains("trazos-btn-ghost", buttons[0].ClassList);
        Assert.Contains("trazos-btn-primary", buttons[1].ClassList);

        buttons[0].Click();
        Assert.False(await pending);
    }

    [Fact]
    public async Task The_prompt_cancel_button_is_quieter_than_the_confirm_one()
    {
        var cut = Render<ConfirmDialogContainer>();
        var service = Services.GetRequiredService<IPromptDialogService>();

        Task<PromptResult> pending = null!;
        await cut.InvokeAsync(() => { pending = service.PromptAsync(new PromptDialogOptions(Message: "Why?")); });
        cut.WaitForElement(".trazos-prompt-body");

        Assert.Contains("trazos-btn-ghost", cut.Find(".trazos-prompt-cancel").ClassList);
        Assert.Contains("trazos-btn-primary", cut.Find(".trazos-prompt-confirm").ClassList);

        cut.Find(".trazos-prompt-cancel").Click();
        var result = await pending;
        Assert.False(result.Confirmed);
    }

    [Fact]
    public async Task Default_preset_keeps_shipped_confirm_texts()
    {
        var cut = Render<ConfirmDialogContainer>();
        var service = Services.GetRequiredService<IDialogService>();

        Task<bool> pending = null!;
        await cut.InvokeAsync(() => { pending = service.ConfirmAsync(new ConfirmDialogOptions(Message: "Remove it?")); });
        cut.WaitForElement(".trazos-confirm-message");

        Assert.Equal("Confirmar acción", cut.Find(".modal-title").TextContent.Trim());
        var buttons = cut.FindAll(".modal-footer button");
        Assert.Equal("Cancelar", buttons[0].TextContent.Trim());
        Assert.Equal("Confirmar", buttons[1].TextContent.Trim());

        buttons[0].Click();
        Assert.False(await pending);
    }

    [Fact]
    public async Task English_preset_localizes_default_confirm_texts_and_respects_overrides()
    {
        using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddTrazosUI(o => o.Localization = TrazosLocalization.English());

        var cut = ctx.Render<ConfirmDialogContainer>();
        var service = ctx.Services.GetRequiredService<IDialogService>();

        Task<bool> pending = null!;
        await cut.InvokeAsync(() => { pending = service.ConfirmAsync(new ConfirmDialogOptions(Message: "Remove it?")); });
        cut.WaitForElement(".trazos-confirm-message");

        Assert.Equal("Confirm action", cut.Find(".modal-title").TextContent.Trim());
        var buttons = cut.FindAll(".modal-footer button");
        Assert.Equal("Cancel", buttons[0].TextContent.Trim());
        Assert.Equal("Confirm", buttons[1].TextContent.Trim());

        buttons[0].Click();
        Assert.False(await pending);

        await cut.InvokeAsync(() =>
        {
            pending = service.ConfirmAsync(new ConfirmDialogOptions(Message: "Remove it?", CancelText: "Keep"));
        });
        cut.WaitForElement(".trazos-confirm-message");
        Assert.Equal("Keep", cut.FindAll(".modal-footer button")[0].TextContent.Trim());
        cut.FindAll(".modal-footer button")[0].Click();
        Assert.False(await pending);
    }
}
