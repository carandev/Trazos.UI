using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Trazos.UI.Components;
using Trazos.UI.Tests.Fixtures;

namespace Trazos.UI.Tests.Forms;

/// <summary>
/// CSS isolation only scopes elements written in a component's own markup. TrazosForm renders its
/// &lt;form&gt; through EditForm, a child component, so an unscoped-to-EditForm rule like
/// <c>.trazos-form</c> never reaches the rendered &lt;form&gt; (issue #49). These tests read the
/// generated CSS bundle and verify the flex/gap rules actually match the rendered &lt;form&gt;.
/// </summary>
public class TrazosFormStylesTests : BunitContext
{
    private static string ScopedCssBundle()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Trazos.UI.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var bundle = Directory
            .GetFiles(Path.Combine(dir!.FullName, "src", "Trazos.UI", "obj"), "Trazos.UI.styles.css", SearchOption.AllDirectories)
            .Where(f => f.Replace('\\', '/').Contains("/scopedcss/bundle/"))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();
        Assert.NotNull(bundle);
        return File.ReadAllText(bundle!);
    }

    /// <summary>Selectors of the bundle rules whose body declares <paramref name="property"/>.</summary>
    private static IEnumerable<string> SelectorsDeclaring(string css, string property)
    {
        var withoutComments = Regex.Replace(css, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        foreach (Match rule in Regex.Matches(withoutComments, @"([^{}@]+)\{([^{}]*)\}"))
        {
            if (!Regex.IsMatch(rule.Groups[2].Value, $@"(^|[;\s]){property}\s*:"))
            {
                continue;
            }

            foreach (var selector in rule.Groups[1].Value.Split(','))
            {
                yield return selector.Trim();
            }
        }
    }

    private IRenderedComponent<TrazosForm> RenderForm()
    {
        var model = new ProfileModel();
        return Render<TrazosForm>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.ChildContent, (RenderFragment<EditContext>)(_ => builder =>
            {
                builder.OpenComponent<TextInput>(0);
                builder.AddAttribute(1, "Id", "name");
                builder.CloseComponent();
            })));
    }

    [Fact]
    public void The_gap_rule_of_the_bundle_reaches_the_rendered_form()
    {
        var form = RenderForm().Find("form.trazos-form");
        var selectors = SelectorsDeclaring(ScopedCssBundle(), "gap")
            .Where(s => s.Contains(".trazos-form"))
            .ToList();

        Assert.NotEmpty(selectors);
        Assert.Contains(selectors, form.Matches);
    }

    [Fact]
    public void The_flex_column_layout_of_the_bundle_reaches_the_rendered_form()
    {
        var form = RenderForm().Find("form.trazos-form");
        var bundle = ScopedCssBundle();

        var displaySelectors = SelectorsDeclaring(bundle, "display")
            .Where(s => s.Contains(".trazos-form"))
            .ToList();
        var directionSelectors = SelectorsDeclaring(bundle, "flex-direction")
            .Where(s => s.Contains(".trazos-form"))
            .ToList();

        Assert.NotEmpty(displaySelectors);
        Assert.Contains(displaySelectors, form.Matches);
        Assert.NotEmpty(directionSelectors);
        Assert.Contains(directionSelectors, form.Matches);
    }
}
