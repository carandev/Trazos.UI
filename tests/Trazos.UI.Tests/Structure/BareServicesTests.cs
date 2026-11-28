using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Trazos.UI.Components;

namespace Trazos.UI.Tests.Structure;

/// <summary>
/// Apps that render static HTML (emails, reports) use HtmlRenderer with a bare service collection:
/// no NavigationManager, no IJSRuntime. Components that do not need them must keep rendering.
/// </summary>
public class BareServicesTests
{
    private static async Task<string> RenderAsync<TComponent>(Dictionary<string, object?> parameters) where TComponent : IComponent
    {
        await using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<TComponent>(ParameterView.FromDictionary(parameters))).ToHtmlString());
    }

    [Fact]
    public async Task Tabs_render_without_a_NavigationManager()
    {
        var html = await RenderAsync<Tabs>(new() { ["ChildContent"] = (RenderFragment)(_ => { }) });
        Assert.Contains("trazos-tabs", html);
    }

    [Fact]
    public async Task An_open_Modal_renders_without_a_JS_runtime()
    {
        var html = await RenderAsync<Modal>(new() { ["IsOpen"] = true, ["Title"] = "Edit" });
        Assert.Contains("role=\"dialog\"", html);
    }

    [Fact]
    public async Task TrazosForm_renders_without_a_JS_runtime()
    {
        var html = await RenderAsync<TrazosForm>(new() { ["Model"] = new object() });
        Assert.Contains("trazos-form", html);
    }
}
