using Microsoft.Extensions.DependencyInjection;
using Trazos.UI.Components;
using Trazos.UI.Extensions;
using Trazos.UI.Services;

namespace Trazos.UI.Tests.Feedback;

public class TypedConfirmDialogTests : BunitContext
{
    public TypedConfirmDialogTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddTrazosUI();
    }

    [Fact]
    public async Task Confirm_button_is_disabled_until_required_text_matches_exactly()
    {
        var cut = Render<ConfirmDialogContainer>();
        var service = Services.GetRequiredService<IDialogService>();

        Task<bool> pending = null!;
        await cut.InvokeAsync(() =>
        {
            pending = service.ConfirmAsync(new ConfirmDialogOptions(
                Message: "This removes the contract permanently.",
                Title: "Delete contract",
                ConfirmText: "Delete",
                CancelText: "Cancel",
                ConfirmVariant: ButtonVariant.Wine)
            {
                RequiredText = "Contrato-001",
            });
        });

        var input = cut.WaitForElement("input.trazos-input-control");
        var buttons = cut.FindAll(".modal-footer button");
        var cancelButton = buttons[0];
        var confirmButton = buttons[1];

        Assert.True(confirmButton.HasAttribute("disabled"));
        Assert.Contains("trazos-btn-wine", confirmButton.ClassList);
        Assert.False(cancelButton.HasAttribute("disabled"));

        // Case-sensitive mismatch keeps button disabled and Enter does not confirm.
        input.Input("contrato-001");
        Assert.True(cut.FindAll(".modal-footer button")[1].HasAttribute("disabled"));
        input.KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter" });
        Assert.False(pending.IsCompleted);

        // Exact match ignoring surrounding whitespace enables the button.
        input.Input("  Contrato-001  ");
        confirmButton = cut.FindAll(".modal-footer button")[1];
        Assert.False(confirmButton.HasAttribute("disabled"));

        confirmButton.Click();
        Assert.True(await pending);
    }

    [Fact]
    public async Task Pressing_enter_confirms_when_required_text_matches()
    {
        var cut = Render<ConfirmDialogContainer>();
        var service = Services.GetRequiredService<IDialogService>();

        Task<bool> pending = null!;
        await cut.InvokeAsync(() =>
        {
            pending = service.ConfirmAsync(new ConfirmDialogOptions(
                Message: "Remove position.")
            {
                RequiredText = "Gerente",
            });
        });

        var input = cut.WaitForElement("input.trazos-input-control");
        input.Input("Gerente");
        input.KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter" });

        Assert.True(await pending);
    }

    [Fact]
    public async Task Cancelling_typed_confirm_returns_false()
    {
        var cut = Render<ConfirmDialogContainer>();
        var service = Services.GetRequiredService<IDialogService>();

        Task<bool> pending = null!;
        await cut.InvokeAsync(() =>
        {
            pending = service.ConfirmAsync(new ConfirmDialogOptions(
                Message: "Remove position.")
            {
                RequiredText = "Gerente",
            });
        });

        var input = cut.WaitForElement("input.trazos-input-control");
        input.Input("Gerente");
        cut.FindAll(".modal-footer button")[0].Click();

        Assert.False(await pending);
    }

    [Fact]
    public async Task Typed_confirm_input_has_accessible_label_and_describedby()
    {
        var cut = Render<ConfirmDialogContainer>();
        var service = Services.GetRequiredService<IDialogService>();

        Task<bool> pending = null!;
        await cut.InvokeAsync(() =>
        {
            pending = service.ConfirmAsync(new ConfirmDialogOptions(
                Message: "Permanent action.")
            {
                RequiredText = "Payroll-2026",
            });
        });

        var input = cut.WaitForElement("input.trazos-input-control");
        var inputId = input.GetAttribute("id");
        var label = cut.Find($"label[for='{inputId}']");
        var message = cut.Find(".trazos-confirm-message");
        var messageId = message.GetAttribute("id");

        Assert.Equal("Type Payroll-2026 to confirm", label.TextContent.Trim());
        Assert.False(string.IsNullOrWhiteSpace(messageId));
        Assert.Contains(messageId!, input.GetAttribute("aria-describedby") ?? string.Empty);

        cut.FindAll(".modal-footer button")[0].Click();
        Assert.False(await pending);
    }

    [Fact]
    public async Task Confirm_delete_uses_spanish_localization_and_wine_variant()
    {
        var spanishServices = new ServiceCollection();
        spanishServices.AddTrazosUI(o => o.Localization = TrazosLocalization.Spanish());
        using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        foreach (var descriptor in spanishServices)
        {
            ctx.Services.Add(descriptor);
        }

        var cut = ctx.Render<ConfirmDialogContainer>();
        var service = ctx.Services.GetRequiredService<IDialogService>();

        Task<bool> pending = null!;
        await cut.InvokeAsync(() => { pending = service.ConfirmDeleteAsync("Ana Pérez"); });

        var input = cut.WaitForElement("input.trazos-input-control");
        var inputId = input.GetAttribute("id");
        var label = cut.Find($"label[for='{inputId}']");
        Assert.Equal("Escribe Ana Pérez para confirmar", label.TextContent.Trim());

        var buttons = cut.FindAll(".modal-footer button");
        Assert.Equal("Cancelar", buttons[0].TextContent.Trim());
        Assert.Equal("Eliminar", buttons[1].TextContent.Trim());
        Assert.Contains("trazos-btn-wine", buttons[1].ClassList);
        Assert.True(buttons[1].HasAttribute("disabled"));

        input.Input("Ana Pérez");
        cut.FindAll(".modal-footer button")[1].Click();
        Assert.True(await pending);
    }

    [Fact]
    public async Task Plain_confirm_without_required_text_keeps_confirm_enabled_and_renders_no_input()
    {
        var cut = Render<ConfirmDialogContainer>();
        var service = Services.GetRequiredService<IDialogService>();

        Task<bool> pending = null!;
        await cut.InvokeAsync(() => { pending = service.ConfirmAsync(new ConfirmDialogOptions(Message: "Proceed?")); });
        cut.WaitForElement(".trazos-confirm-message");

        Assert.Empty(cut.FindAll("input.trazos-input-control"));
        var confirmButton = cut.FindAll(".modal-footer button")[1];
        Assert.False(confirmButton.HasAttribute("disabled"));
        confirmButton.Click();
        Assert.True(await pending);
    }

    [Fact]
    public async Task Minimal_fake_implementing_only_original_IDialogService_compiles_and_supports_ConfirmDeleteAsync()
    {
        IDialogService fake = new MinimalDialogServiceFake();

        var confirmed = await fake.ConfirmDeleteAsync("Contrato-001");

        Assert.True(confirmed);
        var captured = ((MinimalDialogServiceFake)fake).LastOptions;
        Assert.NotNull(captured);
        Assert.Equal("Contrato-001", captured.RequiredText);
        Assert.Equal(ButtonVariant.Wine, captured.ConfirmVariant);
    }

    private sealed class MinimalDialogServiceFake : IDialogService
    {
        public ConfirmDialogOptions? LastOptions { get; private set; }

        public event Func<ConfirmDialogOptions, Task<bool>>? OnConfirmRequested
        {
            add { }
            remove { }
        }

        public Task<bool> ConfirmAsync(ConfirmDialogOptions options)
        {
            LastOptions = options;
            return Task.FromResult(true);
        }

        public Task<bool> ConfirmAsync(
            string message,
            string title = "Confirmar acción",
            string confirmText = "Confirmar",
            string cancelText = "Cancelar",
            ButtonVariant confirmVariant = ButtonVariant.Primary) =>
            ConfirmAsync(new ConfirmDialogOptions(message, title, confirmText, cancelText, confirmVariant));
    }
}
