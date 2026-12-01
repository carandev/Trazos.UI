using Microsoft.Extensions.DependencyInjection;
using Trazos.UI.Components;
using Trazos.UI.Extensions;
using Trazos.UI.Services;

namespace Trazos.UI.Tests.Feedback;

public class PromptDialogTests : BunitContext
{
    public PromptDialogTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddTrazosUI();
    }

    private static PromptDialogOptions Options => new(
        Message: "The payroll will go back to draft.",
        Title: "Reject payroll",
        InputLabel: "Reason",
        ConfirmText: "Reject",
        MinLength: 10,
        RequiredMessage: "Write a reason.",
        MinLengthMessage: "Use at least {0} characters.");

    [Fact]
    public async Task The_prompt_requires_valid_text_before_confirming()
    {
        var cut = Render<ConfirmDialogContainer>();
        var service = Services.GetRequiredService<IPromptDialogService>();

        Task<PromptResult> pending = null!;
        await cut.InvokeAsync(() => { pending = service.PromptAsync(Options); });
        cut.WaitForElement("textarea");
        Assert.Equal("The payroll will go back to draft.", cut.Find(".trazos-confirm-message").TextContent);

        cut.Find("button.trazos-prompt-confirm").Click();
        Assert.Equal("Write a reason.", cut.Find(".trazos-input-error").TextContent);
        Assert.False(pending.IsCompleted);

        cut.Find("textarea").Input("too short");
        cut.Find("button.trazos-prompt-confirm").Click();
        Assert.Equal("Use at least 10 characters.", cut.Find(".trazos-input-error").TextContent);

        cut.Find("textarea").Input("  Wrong overtime hours  ");
        cut.Find("button.trazos-prompt-confirm").Click();

        var result = await pending;
        Assert.True(result.Confirmed);
        Assert.Equal("Wrong overtime hours", result.Text);
    }

    [Fact]
    public async Task Cancelling_returns_an_unconfirmed_result()
    {
        var cut = Render<ConfirmDialogContainer>();
        var service = Services.GetRequiredService<IPromptDialogService>();

        Task<PromptResult> pending = null!;
        await cut.InvokeAsync(() => { pending = service.PromptAsync(Options); });
        cut.WaitForElement("textarea");
        cut.Find("button.trazos-prompt-cancel").Click();

        var result = await pending;
        Assert.False(result.Confirmed);
        Assert.Null(result.Text);
    }

    [Fact]
    public void The_same_service_instance_handles_confirm_and_prompt()
    {
        Assert.Same(Services.GetRequiredService<IDialogService>(), Services.GetRequiredService<IPromptDialogService>());
    }

    [Fact]
    public async Task Spanish_preset_localizes_default_prompt_texts_and_errors()
    {
        using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddTrazosUI(o => o.Localization = TrazosLocalization.Spanish());

        var cut = ctx.Render<ConfirmDialogContainer>();
        var service = ctx.Services.GetRequiredService<IPromptDialogService>();

        Task<PromptResult> pending = null!;
        await cut.InvokeAsync(() => { pending = service.PromptAsync(new PromptDialogOptions("La nómina volverá a borrador.", MinLength: 5)); });
        var textarea = cut.WaitForElement("textarea");
        var textareaId = textarea.GetAttribute("id");

        Assert.Equal("Confirmar acción", cut.Find(".modal-title").TextContent.Trim());
        Assert.Equal("Motivo*", cut.Find($"label[for='{textareaId}']").TextContent.Trim());
        Assert.Equal("Cancelar", cut.Find("button.trazos-prompt-cancel").TextContent.Trim());
        Assert.Equal("Confirmar", cut.Find("button.trazos-prompt-confirm").TextContent.Trim());

        cut.Find("button.trazos-prompt-confirm").Click();
        Assert.Equal("Este campo es obligatorio.", cut.Find(".trazos-input-error").TextContent.Trim());

        cut.Find("textarea").Input("abc");
        cut.Find("button.trazos-prompt-confirm").Click();
        Assert.Equal("Escribe al menos 5 caracteres.", cut.Find(".trazos-input-error").TextContent.Trim());

        cut.Find("button.trazos-prompt-cancel").Click();
        Assert.False((await pending).Confirmed);
    }

    [Fact]
    public async Task Explicit_prompt_options_win_over_the_spanish_preset()
    {
        using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddTrazosUI(o => o.Localization = TrazosLocalization.Spanish());

        var cut = ctx.Render<ConfirmDialogContainer>();
        var service = ctx.Services.GetRequiredService<IPromptDialogService>();

        Task<PromptResult> pending = null!;
        await cut.InvokeAsync(() =>
        {
            pending = service.PromptAsync(new PromptDialogOptions(
                Message: "¿Por qué?",
                ConfirmText: "Rechazar",
                CancelText: "Volver"));
        });
        cut.WaitForElement("textarea");

        Assert.Equal("Confirmar acción", cut.Find(".modal-title").TextContent.Trim());
        Assert.Equal("Volver", cut.Find("button.trazos-prompt-cancel").TextContent.Trim());
        Assert.Equal("Rechazar", cut.Find("button.trazos-prompt-confirm").TextContent.Trim());

        cut.Find("button.trazos-prompt-cancel").Click();
        Assert.False((await pending).Confirmed);
    }

    [Fact]
    public async Task Default_preset_keeps_shipped_prompt_texts()
    {
        var cut = Render<ConfirmDialogContainer>();
        var service = Services.GetRequiredService<IPromptDialogService>();

        Task<PromptResult> pending = null!;
        await cut.InvokeAsync(() => { pending = service.PromptAsync(new PromptDialogOptions("Why?", MinLength: 5)); });
        var textarea = cut.WaitForElement("textarea");
        var textareaId = textarea.GetAttribute("id");

        Assert.Equal("Confirm action", cut.Find(".modal-title").TextContent.Trim());
        Assert.Equal("Reason*", cut.Find($"label[for='{textareaId}']").TextContent.Trim());
        Assert.Equal("Cancel", cut.Find("button.trazos-prompt-cancel").TextContent.Trim());
        Assert.Equal("Confirm", cut.Find("button.trazos-prompt-confirm").TextContent.Trim());

        cut.Find("button.trazos-prompt-confirm").Click();
        Assert.Equal("This field is required.", cut.Find(".trazos-input-error").TextContent.Trim());

        cut.Find("button.trazos-prompt-cancel").Click();
        Assert.False((await pending).Confirmed);
    }
}
