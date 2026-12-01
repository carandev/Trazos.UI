using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Trazos.UI.Components;

/// <summary>
/// Compact integer quantity stepper (− / value / +) with optional bounds, step size,
/// 44px touch hit areas, and EditForm integration. Uses <c>role="group"</c> with
/// <c>aria-live="polite"</c> on the value so screen readers announce changes when
/// pressing the buttons.
/// </summary>
public partial class QuantityStepper : FormFieldBase<int>
{
    [Inject]
    private IServiceProvider QuantityServices { get; set; } = default!;

    private TrazosLocalization _localization = TrazosLocalization.Default();
    private bool _localizationResolved;

    public QuantityStepper() : base("trazos-qty")
    {
    }

    /// <summary>Smallest allowed value. Values are clamped and the decrease button disables at this bound.</summary>
    [Parameter]
    public int? Min { get; set; }

    /// <summary>Largest allowed value. Values are clamped and the increase button disables at this bound.</summary>
    [Parameter]
    public int? Max { get; set; }

    /// <summary>Amount added or subtracted per click. Defaults to 1.</summary>
    [Parameter]
    public int Step { get; set; } = 1;

    /// <summary>Accessible name for the group when <see cref="FormFieldBase{TValue}.Label"/> is omitted (e.g. in table rows).</summary>
    [Parameter]
    public string? AriaLabel { get; set; }

    /// <summary>Accessible name of the decrease button. Defaults to <see cref="TrazosLocalization.QuantityDecreaseLabel"/>.</summary>
    [Parameter]
    public string? DecreaseLabel { get; set; }

    /// <summary>Accessible name of the increase button. Defaults to <see cref="TrazosLocalization.QuantityIncreaseLabel"/>.</summary>
    [Parameter]
    public string? IncreaseLabel { get; set; }

    /// <inheritdoc />
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_localizationResolved)
        {
            _localizationResolved = true;
            _localization = TrazosLocalization.Resolve(QuantityServices);
        }

        return base.SetParametersAsync(parameters);
    }

    private string LabelId => $"{Id}-label";

    private string EffectiveDecreaseLabel => DecreaseLabel ?? _localization.QuantityDecreaseLabel;

    private string EffectiveIncreaseLabel => IncreaseLabel ?? _localization.QuantityIncreaseLabel;

    private bool IsDecreaseDisabled => Disabled || (Min is { } min && Value <= min);

    private bool IsIncreaseDisabled => Disabled || (Max is { } max && Value >= max);

    private int Clamp(long candidate)
    {
        var min = Min ?? int.MinValue;
        var max = Max ?? int.MaxValue;
        if (candidate < min) return min;
        if (candidate > max) return max;
        return (int)candidate;
    }

    private Task DecrementAsync()
    {
        if (IsDecreaseDisabled)
        {
            return Task.CompletedTask;
        }

        var step = Math.Max(1, Step);
        return SetValueAsync(Clamp((long)Value - step));
    }

    private Task IncrementAsync()
    {
        if (IsIncreaseDisabled)
        {
            return Task.CompletedTask;
        }

        var step = Math.Max(1, Step);
        return SetValueAsync(Clamp((long)Value + step));
    }
}
