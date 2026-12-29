using Microsoft.Extensions.DependencyInjection;
using Trazos.UI.Components;
using Trazos.UI.Extensions;
using Trazos.UI.Services;

namespace Trazos.UI.Tests.Feedback;

public class ToastTests : BunitContext
{
    public ToastTests()
    {
        Services.AddTrazosUI();
    }

    private IToastService Toasts => Services.GetRequiredService<IToastService>();

    [Fact]
    public void Both_live_regions_are_on_the_page_before_any_toast()
    {
        var cut = Render<Toast>();

        var status = cut.Find(".toast-live[role='status']");
        var alert = cut.Find(".toast-live[role='alert']");
        Assert.Equal("polite", status.GetAttribute("aria-live"));
        Assert.Equal("assertive", alert.GetAttribute("aria-live"));
        Assert.Empty(status.Children);
        Assert.Empty(alert.Children);
    }

    [Theory]
    [InlineData(Toast.ToastType.Success, "status")]
    [InlineData(Toast.ToastType.Warning, "status")]
    [InlineData(Toast.ToastType.Info, "status")]
    [InlineData(Toast.ToastType.Error, "alert")]
    public void A_toast_is_announced_in_its_region_with_its_title(Toast.ToastType type, string role)
    {
        var cut = Render<Toast>();

        Toasts.Show(type, "Saved", "Done");

        Assert.Equal("Done. Saved", cut.Find($".toast-live[role='{role}']").TextContent.Trim());
        var other = role == "alert" ? "status" : "alert";
        Assert.Empty(cut.Find($".toast-live[role='{other}']").Children);
    }

    [Fact]
    public void A_toast_without_a_title_is_announced_by_its_message()
    {
        var cut = Render<Toast>();

        Toasts.ShowInfo("Only message");

        Assert.Equal("Only message", cut.Find(".toast-live[role='status'] p").TextContent);
    }

    [Fact]
    public void The_same_message_twice_is_two_announcements()
    {
        var cut = Render<Toast>();

        Toasts.ShowSuccess("Saved");
        Toasts.ShowSuccess("Saved");

        Assert.Equal(["Saved", "Saved"], cut.FindAll(".toast-live[role='status'] p").Select(p => p.TextContent));
    }

    [Fact]
    public void The_visible_toasts_are_not_live_regions()
    {
        var cut = Render<Toast>();

        Toasts.ShowError("No connection");

        var toast = cut.Find(".toast-container .toast");
        Assert.False(toast.HasAttribute("role"));
        Assert.False(toast.HasAttribute("aria-live"));
        Assert.Equal("true", cut.Find(".toast-icon").GetAttribute("aria-hidden"));
        Assert.Equal("button", cut.Find(".toast-close").GetAttribute("type"));
    }
}
