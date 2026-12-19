using AngleSharp.Dom;
using Trazos.UI.Components;
using Trazos.UI.Tests.Fixtures;

namespace Trazos.UI.Tests.Forms;

public class FormWizardTests : BunitContext
{
    public FormWizardTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    private static string VisibleStep(IRenderedComponent<EmployeeWizard> cut) =>
        cut.Find(".trazos-form-wizard-step:not([hidden])").GetAttribute("aria-label")!;

    private static IElement Submit(IRenderedComponent<EmployeeWizard> cut) => cut.Find("button[type='submit']");

    [Fact]
    public void Next_validates_only_the_fields_of_the_step()
    {
        var cut = Render<EmployeeWizard>();

        cut.Find("form").Submit();

        Assert.Equal("Person", VisibleStep(cut));
        Assert.Equal("Name is required.", Assert.Single(cut.FindAll(".trazos-input-error")).TextContent);

        cut.Find("#name").Input("Ana");
        cut.Find("form").Submit();

        Assert.Equal("Job", VisibleStep(cut));
        Assert.Empty(cut.FindAll(".trazos-input-error"));
        Assert.Equal("Job", cut.Find("[aria-current='step'] .trazos-stepper-title").TextContent);
    }

    [Fact]
    public void Back_keeps_the_values_and_the_last_step_finishes()
    {
        var finished = 0;
        var data = new EmployeeWizard.Employee { Name = "Ana", Job = "Cook" };
        var cut = Render<EmployeeWizard>(p => p.Add(x => x.Data, data).Add(x => x.OnFinish, () => { finished++; return Task.CompletedTask; }));
        Assert.Equal("Next", Submit(cut).TextContent.Trim());

        cut.Find("form").Submit();
        Assert.Equal("Finish", Submit(cut).TextContent.Trim());
        cut.Find("button[type='button']").Click();
        Assert.Equal("Person", VisibleStep(cut));
        Assert.Equal("Ana", cut.Find("#name").GetAttribute("value"));

        cut.Find("form").Submit();
        cut.Find("form").Submit();
        Assert.Equal(1, finished);
    }

    [Fact]
    public void Finishing_returns_to_the_first_step_with_an_error()
    {
        var finished = false;
        var data = new EmployeeWizard.Employee { Name = "Ana", Job = "Cook" };
        var cut = Render<EmployeeWizard>(p => p.Add(x => x.Data, data).Add(x => x.OnFinish, () => { finished = true; return Task.CompletedTask; }));
        cut.Find("form").Submit();

        data.Name = null;
        cut.Find("form").Submit();

        Assert.Equal("Person", VisibleStep(cut));
        Assert.False(finished);
    }

    [Fact]
    public async Task The_button_is_busy_while_the_step_validates_and_false_keeps_the_step()
    {
        var pending = new TaskCompletionSource<bool>();
        var finished = false;
        var data = new EmployeeWizard.Employee { Name = "Ana", Job = "Cook" };
        var cut = Render<EmployeeWizard>(p => p.Add(x => x.Data, data).Add(x => x.ValidateJob, () => pending.Task)
            .Add(x => x.OnFinish, () => { finished = true; return Task.CompletedTask; }));
        cut.Find("form").Submit();

        var submit = cut.Find("form").SubmitAsync();
        Assert.True(Submit(cut).HasAttribute("disabled"));
        pending.SetResult(false);
        await submit;

        Assert.False(Submit(cut).HasAttribute("disabled"));
        Assert.Equal("Job", VisibleStep(cut));
        Assert.False(finished);
    }
}
