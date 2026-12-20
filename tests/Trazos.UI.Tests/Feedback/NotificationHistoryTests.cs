using Microsoft.Extensions.DependencyInjection;
using Trazos.UI.Components;
using Trazos.UI.Extensions;
using Trazos.UI.Services;

namespace Trazos.UI.Tests.Feedback;

public class NotificationHistoryTests : BunitContext
{
    private IToastService Toasts => Services.GetRequiredService<IToastService>();

    [Fact]
    public void The_service_shows_the_toast_and_the_history_lists_it_newest_first()
    {
        Services.AddTrazosUI();
        var toast = Render<Toast>();
        var history = Render<NotificationHistory>();
        Assert.Contains("No notifications yet.", history.Markup);

        Toasts.ShowSuccess("Saved", "Done");
        Toasts.ShowError("No connection");

        Assert.Equal(2, toast.FindAll(".toast").Count);
        Assert.Equal(["No connection", "Saved"], history.FindAll(".trazos-notifications-message").Select(m => m.TextContent));
        Assert.Contains("trazos-notifications-error", history.Find("li").ClassList);

        history.Find(".trazos-notifications-clear").Click();
        Assert.Empty(history.FindAll("li"));
        Assert.Equal(2, toast.FindAll(".toast").Count);
    }

    [Fact]
    public void The_static_methods_also_reach_the_history()
    {
        Services.AddTrazosUI();
        var toast = Render<Toast>();

        toast.InvokeAsync(() => Toast.ShowInfo("Static call from the history test"));

        Assert.Equal("Static call from the history test", Assert.Single(Toasts.History).Message);
        Assert.Single(toast.FindAll(".toast"));
    }

    [Fact]
    public void The_history_keeps_only_the_configured_number()
    {
        Services.AddTrazosUI(o => o.NotificationHistoryLimit = 2);

        foreach (var text in new[] { "a", "b", "c" })
        {
            Toasts.ShowInfo(text);
        }

        Assert.Equal(["c", "b"], Toasts.History.Select(n => n.Message));
        Assert.Single(Render<NotificationHistory>(p => p.Add(x => x.MaxItems, 1)).FindAll("li"));
    }

    [Fact]
    public void Each_scope_has_its_own_history()
    {
        Services.AddTrazosUI();
        Toasts.ShowInfo("mine");

        using var other = Services.CreateScope();

        Assert.Empty(other.ServiceProvider.GetRequiredService<IToastService>().History);
    }
}
