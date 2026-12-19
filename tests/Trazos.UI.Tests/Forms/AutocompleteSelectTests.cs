using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Trazos.UI.Components;
using Trazos.UI.Tests.Fixtures;

namespace Trazos.UI.Tests.Forms;

public class AutocompleteSelectTests : BunitContext
{
    [Fact]
    public void Focusing_with_min_chars_zero_lists_every_preloaded_item()
    {
        var cut = Render<EmployeePickerForm>();

        cut.Find("#employee").Focus();

        cut.WaitForAssertion(() => Assert.Equal(3, cut.FindAll("[role='option']").Count));
    }

    [Fact]
    public void Typing_filters_the_preloaded_list_and_choosing_binds_the_id()
    {
        var model = new EmployeePickerForm.PickerModel();
        var cut = Render<EmployeePickerForm>(p => p.Add(x => x.Model, model));

        cut.Find("#employee").Focus();
        cut.Find("#employee").Input("ospi");
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[role='option']")));

        cut.Find("[role='option']").MouseDown();

        Assert.Equal(2, model.EmployeeId);
        Assert.Contains("Julián Ospina", cut.Markup);
    }

    [Fact]
    public void An_existing_id_shows_its_item_and_clearing_resets_the_value()
    {
        var model = new EmployeePickerForm.PickerModel { EmployeeId = 3 };
        var cut = Render<EmployeePickerForm>(p => p.Add(x => x.Model, model));

        Assert.Contains("Luisa Fernanda Gil", cut.Markup);

        cut.Find(".trazos-autocomplete-clear").Click();

        Assert.Equal(0, model.EmployeeId);
    }

    [Fact]
    public void It_shows_the_validation_message_of_the_bound_id()
    {
        var cut = Render<EmployeePickerForm>();

        cut.Find("form").Submit();

        var input = cut.Find("#employee");
        var error = cut.Find(".trazos-input-error");
        Assert.Contains("trazos-input-error", error.ClassList);
        Assert.Contains("trazos-autocomplete-error", error.ClassList);
        Assert.Equal("Choose an employee.", error.TextContent);
        Assert.Equal("alert", error.GetAttribute("role"));
        Assert.Equal("employee-error", error.GetAttribute("id"));
        Assert.Equal("employee-error", input.GetAttribute("aria-describedby"));
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
    }

    [Fact]
    public void Helper_text_uses_trazos_input_helper_and_error_replaces_it()
    {
        var cut = Render<AutocompleteSelect<EmployeePickerForm.Employee, int>>(p => p
            .Add(x => x.Id, "employee")
            .Add(x => x.Items, EmployeePickerForm.Employees)
            .Add(x => x.ItemText, e => e.Name)
            .Add(x => x.ValueSelector, e => e.Id)
            .Add(x => x.HelperText, "Pick an employee"));

        var input = cut.Find("#employee");
        var helper = cut.Find(".trazos-input-helper");
        Assert.Contains("trazos-input-helper", helper.ClassList);
        Assert.Contains("trazos-autocomplete-helper", helper.ClassList);
        Assert.Equal("Pick an employee", helper.TextContent);
        Assert.Equal("employee-hint", helper.GetAttribute("id"));
        Assert.Equal("employee-hint", input.GetAttribute("aria-describedby"));
        Assert.Null(input.GetAttribute("aria-invalid"));

        cut.Render(p => p
            .Add(x => x.Id, "employee")
            .Add(x => x.Items, EmployeePickerForm.Employees)
            .Add(x => x.ItemText, e => e.Name)
            .Add(x => x.ValueSelector, e => e.Id)
            .Add(x => x.HelperText, "Pick an employee")
            .Add(x => x.Error, "Required"));

        input = cut.Find("#employee");
        var error = cut.Find(".trazos-input-error");
        Assert.Contains("trazos-input-error", error.ClassList);
        Assert.Contains("trazos-autocomplete-error", error.ClassList);
        Assert.Equal("Required", error.TextContent);
        Assert.Equal("alert", error.GetAttribute("role"));
        Assert.Equal("employee-error", error.GetAttribute("id"));
        Assert.Equal("employee-error", input.GetAttribute("aria-describedby"));
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        Assert.Empty(cut.FindAll(".trazos-input-helper"));
        Assert.Empty(cut.FindAll(".trazos-autocomplete-helper"));
    }

    [Fact]
    public void Autocomplete_filters_items_without_a_search_function()
    {
        string? picked = null;
        var cut = Render<Autocomplete<string>>(p => p
            .Add(x => x.Items, ["Bogotá", "Medellín", "Cali"])
            .Add(x => x.ItemText, s => s)
            .Add(x => x.MinChars, 1)
            .Add(x => x.DebounceMs, 0)
            .Add(x => x.SelectedItemChanged, (string? s) => picked = s));

        cut.Find("input").Focus();
        cut.Find("input").Input("MED");
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[role='option']")));
        cut.Find("[role='option']").MouseDown();

        Assert.Equal("Medellín", picked);
    }

    [Fact]
    public void Autocomplete_with_a_search_function_keeps_its_previous_behavior()
    {
        var terms = new List<string>();
        var cut = Render<Autocomplete<string>>(p => p
            .Add(x => x.SearchFunc, (term, _) => { terms.Add(term); return Task.FromResult<IEnumerable<string>>(["Bogotá"]); })
            .Add(x => x.ItemText, s => s)
            .Add(x => x.DebounceMs, 0));

        cut.Find("input").Focus();
        cut.Find("input").Input("b");
        Assert.Empty(terms);

        cut.Find("input").Input("bo");
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[role='option']")));
        Assert.Equal(["bo"], terms);
    }

    [Fact]
    public void Create_row_is_not_shown_without_OnCreate()
    {
        var cut = Render<EmployeePickerForm>();

        cut.Find("#employee").Focus();
        cut.Find("#employee").Input("Gerente");
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[role='option']")));
        Assert.Contains("No results", cut.Markup);
    }

    [Fact]
    public void Create_row_appears_for_unmatched_text_and_invokes_OnCreate_on_mousedown()
    {
        string? created = null;
        var cut = Render<AutocompleteSelect<EmployeePickerForm.Employee, int>>(p => p
            .Add(x => x.Items, EmployeePickerForm.Employees)
            .Add(x => x.ItemText, e => e.Name)
            .Add(x => x.ValueSelector, e => e.Id)
            .Add(x => x.DebounceMs, 0)
            .Add(x => x.OnCreate, text => created = text));

        var input = cut.Find("input");
        input.Focus();
        input.Input("  Ana  ");

        cut.WaitForAssertion(() =>
        {
            var options = cut.FindAll("[role='option']");
            Assert.Equal(2, options.Count);
            Assert.Equal("Create «Ana»", options[1].TextContent.Trim());
        });

        cut.FindAll("[role='option']")[1].MouseDown();

        Assert.Equal("Ana", created);
        Assert.Empty(cut.FindAll("[role='listbox']"));
    }

    [Fact]
    public void Create_row_replaces_no_results_and_is_reachable_with_keyboard()
    {
        string? created = null;
        var cut = Render<AutocompleteSelect<EmployeePickerForm.Employee, int>>(p => p
            .Add(x => x.Items, EmployeePickerForm.Employees)
            .Add(x => x.ItemText, e => e.Name)
            .Add(x => x.ValueSelector, e => e.Id)
            .Add(x => x.DebounceMs, 0)
            .Add(x => x.OnCreate, text => created = text));

        var input = cut.Find("input");
        input.Focus();
        input.Input("Carlos");

        cut.WaitForAssertion(() =>
        {
            var options = cut.FindAll("[role='option']");
            Assert.Single(options);
            Assert.Equal("Create «Carlos»", options[0].TextContent.Trim());
        });
        Assert.DoesNotContain("No results", cut.Markup);

        input.KeyDown("Enter");

        Assert.Equal("Carlos", created);
        Assert.Empty(cut.FindAll("[role='listbox']"));
    }

    [Fact]
    public void Create_row_can_be_reached_with_arrow_down_after_results()
    {
        string? created = null;
        var cut = Render<AutocompleteSelect<EmployeePickerForm.Employee, int>>(p => p
            .Add(x => x.Items, EmployeePickerForm.Employees)
            .Add(x => x.ItemText, e => e.Name)
            .Add(x => x.ValueSelector, e => e.Id)
            .Add(x => x.DebounceMs, 0)
            .Add(x => x.OnCreate, text => created = text));

        var input = cut.Find("input");
        input.Focus();
        input.Input("Ana");

        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("[role='option']").Count));

        input.KeyDown("ArrowDown");
        input.KeyDown("Enter");

        Assert.Equal("Ana", created);
    }

    [Fact]
    public void Create_row_is_hidden_for_exact_match_or_whitespace()
    {
        var cut = Render<AutocompleteSelect<EmployeePickerForm.Employee, int>>(p => p
            .Add(x => x.Items, EmployeePickerForm.Employees)
            .Add(x => x.ItemText, e => e.Name)
            .Add(x => x.ValueSelector, e => e.Id)
            .Add(x => x.DebounceMs, 0)
            .Add(x => x.OnCreate, _ => { }));

        var input = cut.Find("input");
        input.Focus();
        input.Input("   ");
        cut.WaitForAssertion(() => Assert.Equal(3, cut.FindAll("[role='option']").Count));

        input.Input("  ana maría restrepo  ");
        cut.WaitForAssertion(() =>
        {
            var options = cut.FindAll("[role='option']");
            Assert.Single(options);
            Assert.Equal("Ana María Restrepo", options[0].TextContent.Trim());
        });
    }

    [Fact]
    public void Create_row_uses_spanish_localization()
    {
        Services.AddSingleton(TrazosLocalization.Spanish());
        var cut = Render<AutocompleteSelect<EmployeePickerForm.Employee, int>>(p => p
            .Add(x => x.Items, EmployeePickerForm.Employees)
            .Add(x => x.ItemText, e => e.Name)
            .Add(x => x.ValueSelector, e => e.Id)
            .Add(x => x.DebounceMs, 0)
            .Add(x => x.OnCreate, _ => { }));

        var input = cut.Find("input");
        input.Focus();
        input.Input("Coordinador");

        cut.WaitForAssertion(() =>
        {
            var option = cut.Find("[role='option']");
            Assert.Equal("Crear «Coordinador»", option.TextContent.Trim());
        });
    }

    private IRenderedComponent<AutocompleteSelect<EmployeePickerForm.Employee, int>> RenderCreating(Func<string, Task> onCreate)
    {
        var cut = Render<AutocompleteSelect<EmployeePickerForm.Employee, int>>(p => p
            .Add(x => x.Items, EmployeePickerForm.Employees)
            .Add(x => x.ItemText, e => e.Name)
            .Add(x => x.ValueSelector, e => e.Id)
            .Add(x => x.DebounceMs, 0)
            .Add(x => x.OnCreate, onCreate));
        cut.Find("input").Focus();
        cut.Find("input").Input("Carlos");
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".trazos-autocomplete-create")));
        return cut;
    }

    [Fact]
    public async Task Create_row_is_busy_and_runs_once_until_OnCreate_ends()
    {
        var pending = new TaskCompletionSource();
        var calls = 0;
        var cut = RenderCreating(_ =>
        {
            calls++;
            return pending.Task;
        });

        var first = cut.Find(".trazos-autocomplete-create").MouseDownAsync(new());
        _ = cut.Find(".trazos-autocomplete-create").MouseDownAsync(new());
        _ = cut.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });
        _ = cut.Find("input").BlurAsync(new());

        var row = cut.Find(".trazos-autocomplete-create");
        Assert.Equal(1, calls);
        Assert.Equal("true", row.GetAttribute("aria-disabled"));
        Assert.Equal("Creating «Carlos»…", row.TextContent.Trim());
        Assert.Equal("Creating «Carlos»…", cut.Find("[role='status']").TextContent);
        Assert.NotNull(cut.Find(".trazos-autocomplete-spinner"));
        Assert.True(cut.Find("input").HasAttribute("readonly"));

        pending.SetResult();
        await first;

        Assert.Empty(cut.FindAll("[role='listbox']"));
        Assert.Empty(cut.FindAll(".trazos-autocomplete-spinner"));
        Assert.False(cut.Find("input").HasAttribute("readonly"));
        Assert.True(string.IsNullOrEmpty(cut.Find("input").GetAttribute("value")));
    }

    [Fact]
    public async Task A_failed_create_keeps_the_text_and_can_be_retried()
    {
        var cut = RenderCreating(async _ =>
        {
            await Task.Yield();
            throw new InvalidOperationException("No connection");
        });

        await cut.Find(".trazos-autocomplete-create").MouseDownAsync(new());
        Assert.IsType<InvalidOperationException>(await Renderer.UnhandledException);

        Assert.Equal("Carlos", cut.Find("input").GetAttribute("value"));
        Assert.False(cut.Find(".trazos-autocomplete-create").HasAttribute("aria-disabled"));
    }
}
