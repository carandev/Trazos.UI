using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Trazos.UI.Internal;

namespace Trazos.UI.Components;

/// <summary>
/// A long form split into <see cref="FormWizardStep"/> steps, with a <see cref="Stepper"/> on top.
/// <para>
/// It is the form itself: do not wrap it in an <see cref="EditForm"/>. The next button (or Enter)
/// validates only the fields of the current step and moves on when they are valid. The last step
/// validates the whole model, and goes back to the first step with an error if there is one.
/// Every step stays in the page, so what the user typed is kept when they move between steps.
/// </para>
/// </summary>
public partial class FormWizard
{
    private enum FocusTarget
    {
        None,
        Step,
        InvalidField,
    }

    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private readonly List<FormWizardStep> _steps = [];
    private EditContext _context = new(new object());
    private object? _contextModel;
    private FocusTarget _focus;
    private bool _localized;
    private bool _isBusy;
    private bool _showSummary;

    /// <summary>The object the fields are bound to. Set this or <see cref="EditContext"/>.</summary>
    [Parameter]
    public object? Model { get; set; }

    /// <summary>The edit context of the form, when the app creates its own.</summary>
    [Parameter]
    public EditContext? EditContext { get; set; }

    /// <summary>Zero-based index of the current step. Supports <c>@bind-Current</c>.</summary>
    [Parameter]
    public int Current { get; set; }

    /// <summary>Raised when the step changes.</summary>
    [Parameter]
    public EventCallback<int> CurrentChanged { get; set; }

    /// <summary>Raised on the last step when the whole form is valid. The button stays busy until it ends.</summary>
    [Parameter]
    public EventCallback<EditContext> OnValidSubmit { get; set; }

    /// <summary>Accessible name of the list of steps, such as the name of the process.</summary>
    [Parameter]
    public string? Label { get; set; }

    [Parameter]
    public string BackText { get; set; } = "Back";

    [Parameter]
    public string NextText { get; set; } = "Next";

    /// <summary>Text of the button of the last step.</summary>
    [Parameter]
    public string FinishText { get; set; } = "Finish";

    /// <summary>The <see cref="FormWizardStep"/> steps, in order.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public string? Class { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private bool IsLast => Current >= _steps.Count - 1;

    private List<StepperStep> StepperSteps => _steps.ConvertAll(step => new StepperStep(step.Title, step.Description));

    /// <inheritdoc />
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_localized)
        {
            _localized = true;
            var localization = TrazosLocalization.Resolve(TrazosServices);
            BackText = localization.WizardBackText;
            NextText = localization.WizardNextText;
            FinishText = localization.WizardFinishText;
        }

        return base.SetParametersAsync(parameters);
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (EditContext is not null)
        {
            _context = EditContext;
        }
        else if (Model is not null && !ReferenceEquals(Model, _contextModel))
        {
            _contextModel = Model;
            _context = new EditContext(Model);
        }
    }

    internal bool IsCurrent(FormWizardStep step) => _steps.IndexOf(step) == Current;

    internal void Add(FormWizardStep step)
    {
        _steps.Add(step);
        StateHasChanged();
    }

    internal void Remove(FormWizardStep step)
    {
        _steps.Remove(step);
        StateHasChanged();
    }

    internal void StepChanged() => StateHasChanged();

    private Task BackAsync() => GoToAsync(Current - 1, FocusTarget.Step);

    private async Task GoToAsync(int index, FocusTarget focus)
    {
        _focus = focus;
        if (index == Current)
        {
            return;
        }

        _showSummary = false;
        Current = index;
        await CurrentChanged.InvokeAsync(index);
    }

    private async Task SubmitAsync()
    {
        if (_isBusy || _steps.Count == 0)
        {
            return;
        }

        _isBusy = true;
        try
        {
            if (IsLast)
            {
                await FinishAsync();
            }
            else if (await _steps[Current].ValidateAsync(_context))
            {
                await GoToAsync(Current + 1, FocusTarget.Step);
            }
            else
            {
                _focus = FocusTarget.InvalidField;
            }
        }
        finally
        {
            _isBusy = false;
            // Blazor does not render again after a failed handler, and the button must stop looking busy.
            StateHasChanged();
        }
    }

    private async Task FinishAsync()
    {
        var isModelValid = _context.Validate();
        for (var i = 0; i < _steps.Count; i++)
        {
            if (_steps[i].HasErrors(_context) || !await _steps[i].RunOwnValidationAsync())
            {
                await GoToAsync(i, FocusTarget.InvalidField);
                return;
            }
        }

        // The error belongs to no field of the wizard, so a summary shows it.
        _showSummary = !isModelValid;
        if (isModelValid)
        {
            await OnValidSubmit.InvokeAsync(_context);
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focus == FocusTarget.None || _isBusy || Current < 0 || Current >= _steps.Count)
        {
            return;
        }

        var function = _focus == FocusTarget.Step ? "focusById" : "focusFirstInvalid";
        _focus = FocusTarget.None;
        if (TrazosServices.GetService<IJSRuntime>() is not { } js)
        {
            return;
        }

        try
        {
            await using var module = await TrazosModule.ImportAsync(js);
            await module.InvokeVoidAsync(function, _steps[Current].PanelId);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            // Without JavaScript the focus stays where it was.
        }
    }
}
