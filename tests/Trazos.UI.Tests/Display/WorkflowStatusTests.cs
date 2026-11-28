using Trazos.UI.Components;

namespace Trazos.UI.Tests.Display;

public class WorkflowStatusTests : BunitContext
{
    private static readonly IReadOnlyList<WorkflowState> States =
    [
        new() { Key = "borrador", Label = "Borrador" },
        new() { Key = "calculado", Label = "Calculado" },
        new() { Key = "aprobado", Label = "Aprobado" },
        new() { Key = "pagado", Label = "Pagado" },
    ];

    [Fact]
    public void It_shows_the_path_of_states_and_marks_the_current_one()
    {
        var cut = Render<WorkflowStatus>(p => p
            .Add(x => x.States, States)
            .Add(x => x.Current, "calculado")
            .Add(x => x.Label, "Nómina"));

        var steps = cut.FindAll("li.trazos-stepper-step");
        Assert.Equal(4, steps.Count);
        Assert.Equal("Borrador", steps[0].QuerySelector(".trazos-stepper-title")?.TextContent);
        Assert.Contains("is-complete", steps[0].ClassList);
        Assert.Contains("is-current", steps[1].ClassList);
        Assert.Equal("step", steps[1].GetAttribute("aria-current"));
        Assert.Null(steps[2].GetAttribute("aria-current"));
        Assert.Contains("is-upcoming", steps[2].ClassList);
    }

    [Fact]
    public void It_shows_only_the_actions_allowed_from_the_current_state()
    {
        var cut = Render<WorkflowStatus>(p => p
            .Add(x => x.States, States)
            .Add(x => x.Current, "calculado")
            .Add(x => x.Actions, new[]
            {
                new WorkflowAction { Label = "Aprobar", Target = "aprobado", AllowedFrom = new[] { "calculado" } },
                new WorkflowAction { Label = "Pagar", Target = "pagado", AllowedFrom = new[] { "aprobado" } },
            }));

        var buttons = cut.FindAll(".trazos-workflow-actions button");
        Assert.Single(buttons);
        Assert.Equal("Aprobar", buttons[0].TextContent.Trim());
    }

    [Fact]
    public void An_action_without_allowed_from_shows_in_every_state()
    {
        var cut = Render<WorkflowStatus>(p => p
            .Add(x => x.States, States)
            .Add(x => x.Current, "borrador")
            .Add(x => x.Actions, new[] { new WorkflowAction { Label = "Calcular", Target = "calculado" } }));

        Assert.Single(cut.FindAll(".trazos-workflow-actions button"));
    }

    [Fact]
    public void Clicking_an_action_reports_it_with_its_target()
    {
        WorkflowAction? chosen = null;

        var cut = Render<WorkflowStatus>(p => p
            .Add(x => x.States, States)
            .Add(x => x.Current, "calculado")
            .Add(x => x.Actions, new[] { new WorkflowAction { Label = "Aprobar", Target = "aprobado" } })
            .Add(x => x.OnAction, action => chosen = action));

        cut.Find(".trazos-workflow-actions button").Click();

        Assert.NotNull(chosen);
        Assert.Equal("aprobado", chosen.Target);
    }

    [Fact]
    public void A_dangerous_action_uses_the_danger_style()
    {
        var cut = Render<WorkflowStatus>(p => p
            .Add(x => x.States, States)
            .Add(x => x.Current, "calculado")
            .Add(x => x.Actions, new[] { new WorkflowAction { Label = "Rechazar", Target = "borrador", Danger = true } }));

        Assert.Contains("trazos-btn-wine", cut.Find(".trazos-workflow-actions button").ClassList);
    }

    [Fact]
    public void A_disabled_action_shows_but_does_not_run()
    {
        var clicks = 0;

        var cut = Render<WorkflowStatus>(p => p
            .Add(x => x.States, States)
            .Add(x => x.Current, "calculado")
            .Add(x => x.Actions, new[] { new WorkflowAction { Label = "Aprobar", Target = "aprobado", Disabled = true } })
            .Add(x => x.OnAction, _ => clicks++));

        var button = cut.Find(".trazos-workflow-actions button");
        Assert.True(button.HasAttribute("disabled"));

        button.Click();

        Assert.Equal(0, clicks);
    }

    [Fact]
    public void A_terminal_state_has_no_actions_and_shows_the_completed_note()
    {
        var cut = Render<WorkflowStatus>(p => p
            .Add(x => x.States, States)
            .Add(x => x.Current, "pagado")
            .Add(x => x.Actions, new[] { new WorkflowAction { Label = "Aprobar", Target = "aprobado", AllowedFrom = new[] { "calculado" } } })
            .Add(x => x.CompletedText, "La nómina quedó pagada."));

        Assert.Empty(cut.FindAll(".trazos-workflow-actions button"));
        Assert.Equal("La nómina quedó pagada.", cut.Find(".trazos-workflow-note").TextContent);
    }

    [Fact]
    public void Without_a_completed_text_a_terminal_state_shows_no_note()
    {
        var cut = Render<WorkflowStatus>(p => p
            .Add(x => x.States, States)
            .Add(x => x.Current, "pagado"));

        Assert.Empty(cut.FindAll(".trazos-workflow-note"));
    }
}
