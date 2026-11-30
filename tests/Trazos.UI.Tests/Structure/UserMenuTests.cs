using Microsoft.AspNetCore.Components;
using Trazos.UI.Components;
using Trazos.UI.Extensions;
using Trazos.UI.Layout;

namespace Trazos.UI.Tests.Structure;

/// <summary>
/// The UserMenu sits in the AppShell UserMenu slot, shows the user's name or email with
/// optional avatar or initials, and opens a DropdownMenu of account actions.
/// </summary>
public class UserMenuTests : BunitContext
{
    private void SetupJs()
    {
        var module = JSInterop.SetupModule("./_content/Trazos.UI/trazos.js");
        module.SetupVoid("watchMenu", _ => true).SetVoidResult();
        module.SetupVoid("unwatchMenu", _ => true).SetVoidResult();
        module.SetupVoid("focusById", _ => true).SetVoidResult();
    }

    [Fact]
    public void Trigger_shows_name_and_computed_initials_with_default_localized_aria_label()
    {
        SetupJs();
        var cut = Render<UserMenu>(p => p
            .Add(x => x.Name, "Ana Gómez")
            .Add(x => x.Email, "ana@acme.co"));

        var trigger = cut.Find("button.trazos-menu-trigger");
        Assert.Equal("User menu", trigger.GetAttribute("aria-label"));
        Assert.Equal("AG", cut.Find(".trazos-user-menu-initials").TextContent.Trim());
        Assert.Equal("Ana Gómez", cut.Find(".trazos-user-menu-name").TextContent.Trim());
    }

    [Fact]
    public void Trigger_falls_back_to_email_when_name_is_not_set()
    {
        SetupJs();
        var cut = Render<UserMenu>(p => p
            .Add(x => x.Email, "ana@acme.co"));

        Assert.Equal("A", cut.Find(".trazos-user-menu-initials").TextContent.Trim());
        Assert.Equal("ana@acme.co", cut.Find(".trazos-user-menu-name").TextContent.Trim());
    }

    [Fact]
    public void Trigger_shows_avatar_instead_of_initials_when_AvatarUrl_is_set()
    {
        SetupJs();
        var cut = Render<UserMenu>(p => p
            .Add(x => x.Name, "Ana Gómez")
            .Add(x => x.AvatarUrl, "https://example.com/ana.png"));

        var img = cut.Find("img.trazos-user-menu-avatar");
        Assert.Equal("https://example.com/ana.png", img.GetAttribute("src"));
        Assert.Empty(cut.FindAll(".trazos-user-menu-initials"));
    }

    [Fact]
    public void Trigger_aria_label_uses_Spanish_localization()
    {
        SetupJs();
        Services.AddTrazosUI(o => o.Localization = TrazosLocalization.Spanish());

        var cut = Render<UserMenu>(p => p.Add(x => x.Name, "Ana Gómez"));

        Assert.Equal("Menú de usuario", cut.Find("button.trazos-menu-trigger").GetAttribute("aria-label"));
    }

    [Fact]
    public void Trigger_aria_label_uses_English_localization()
    {
        SetupJs();
        Services.AddTrazosUI(o => o.Localization = TrazosLocalization.English());

        var cut = Render<UserMenu>(p => p.Add(x => x.Name, "Ana Gómez"));

        Assert.Equal("User menu", cut.Find("button.trazos-menu-trigger").GetAttribute("aria-label"));
    }

    [Fact]
    public void Renders_child_menu_items_with_danger_style_and_invokes_callbacks()
    {
        SetupJs();
        var signedOut = false;

        var cut = Render<UserMenu>(p => p
            .Add(x => x.Name, "Ana Gómez")
            .AddChildContent<UserMenuItem>(item => item
                .Add(i => i.Href, "/account/password")
                .AddChildContent("Cambiar contraseña"))
            .AddChildContent<UserMenuItem>(item => item
                .Add(i => i.IsSeparator, true))
            .AddChildContent<UserMenuItem>(item => item
                .Add(i => i.Danger, true)
                .Add(i => i.OnClick, EventCallback.Factory.Create(this, () => signedOut = true))
                .AddChildContent("Cerrar sesión")));

        cut.Find("button.trazos-menu-trigger").Click();

        var menuItems = cut.FindAll("[role=menuitem]");
        Assert.Equal(2, menuItems.Count);
        Assert.Equal("Cambiar contraseña", menuItems[0].TextContent.Trim());
        Assert.Equal("/account/password", menuItems[0].GetAttribute("href"));
        Assert.Single(cut.FindAll("[role=separator]"));

        Assert.Equal("Cerrar sesión", menuItems[1].TextContent.Trim());
        Assert.Contains("trazos-menu-item-danger", menuItems[1].ClassList);

        menuItems[1].Click();
        Assert.True(signedOut);
    }

    [Fact]
    public void Two_instances_in_AppShell_topbar_and_drawer_have_distinct_ids()
    {
        SetupJs();
        Services.AddTrazosUI();

        RenderFragment userMenu = builder =>
        {
            builder.OpenComponent<UserMenu>(0);
            builder.AddAttribute(1, nameof(UserMenu.Name), "Ana Gómez");
            builder.AddAttribute(2, nameof(UserMenu.ChildContent), (RenderFragment)(b =>
            {
                b.OpenComponent<UserMenuItem>(0);
                b.AddAttribute(1, nameof(UserMenuItem.Danger), true);
                b.AddAttribute(2, nameof(UserMenuItem.ChildContent), (RenderFragment)(c => c.AddContent(0, "Sign out")));
                b.CloseComponent();
            }));
            builder.CloseComponent();
        };

        var cut = Render<AppShell>(p => p
            .Add(x => x.UserMenu, userMenu)
            .Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p>Page</p>"))));

        var triggers = cut.FindAll("button.trazos-menu-trigger");
        Assert.Equal(2, triggers.Count);

        var id1 = triggers[0].GetAttribute("id");
        var id2 = triggers[1].GetAttribute("id");
        Assert.False(string.IsNullOrEmpty(id1));
        Assert.False(string.IsNullOrEmpty(id2));
        Assert.NotEqual(id1, id2);
        Assert.NotEqual(triggers[0].GetAttribute("aria-controls"), triggers[1].GetAttribute("aria-controls"));
    }
}
