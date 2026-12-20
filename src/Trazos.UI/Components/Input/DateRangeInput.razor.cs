using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace Trazos.UI.Components;

/// <summary>
/// Two dates, a start and an end, in one field with one label: a period of
/// vacations, a billing range, a report between two days.
/// <para>
/// The two dates are <see cref="DateInput{TValue}"/> fields, so they read and
/// write the date the way the culture of the app writes it. The range shows a
/// single error: the one of the range itself, when the end date falls before
/// the start date, and the messages of the model once each, even when both
/// fields carry the same one.
/// </para>
/// <para>
/// Bound inside an <see cref="EditForm"/> or a <c>TrazosForm</c>, the two
/// fields notify the <see cref="EditContext"/> of their changes, so the model
/// is validated again when a date moves.
/// </para>
/// </summary>
/// <typeparam name=" TValue">Type of the bound dates: <c>DateOnly</c>, <c>DateTime</c> or their nullable forms.</typeparam>
public partial class DateRangeInput<TValue> : IDisposable
{
    private static readonly Type UnderlyingType = Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue);

    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    [CascadingParameter]
    private EditContext? CascadedEditContext { get; set; }

    // Lets a wizard validate the fields of one step.
    [CascadingParameter]
    private FormWizardStep? WizardStep { get; set; }

    private TrazosLocalization _localization = TrazosLocalization.Default();
    private bool _localizationResolved;
    private EditContext? _subscribedContext;
    private FieldIdentifier? _startField;
    private FieldIdentifier? _endField;
    private bool _disposed;

    public DateRangeInput()
    {
        Id = $"trazos-date-range-{Guid.NewGuid():N}";

        if (UnderlyingType != typeof(DateOnly) && UnderlyingType != typeof(DateTime))
        {
            throw new InvalidOperationException(
                $"DateRangeInput does not support {typeof(TValue)}. Use DateOnly or DateTime, or their nullable forms.");
        }
    }

    /// <summary>Id of the group. Generated when not set.</summary>
    [Parameter]
    public string Id { get; set; }

    /// <summary>First date of the range. Supports <c>@bind-Start</c>.</summary>
    [Parameter]
    public TValue Start { get; set; } = default!;

    /// <summary>Raised when the first date changes.</summary>
    [Parameter]
    public EventCallback<TValue> StartChanged { get; set; }

    /// <summary>Set by <c>@bind-Start</c>. Links the field to the EditContext of an EditForm.</summary>
    [Parameter]
    public Expression<Func<TValue>>? StartExpression { get; set; }

    /// <summary>Second date of the range. Supports <c>@bind-End</c>.</summary>
    [Parameter]
    public TValue End { get; set; } = default!;

    /// <summary>Raised when the second date changes.</summary>
    [Parameter]
    public EventCallback<TValue> EndChanged { get; set; }

    /// <summary>Set by <c>@bind-End</c>. Links the field to the EditContext of an EditForm.</summary>
    [Parameter]
    public Expression<Func<TValue>>? EndExpression { get; set; }

    /// <summary>Label of the range. It names the group of the two dates.</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>Text shown under the two dates.</summary>
    [Parameter]
    public string? HelperText { get; set; }

    /// <summary>Error message. When set, it replaces the messages of the range and of the model.</summary>
    [Parameter]
    public string? Error { get; set; }

    /// <summary>Message shown when the end date falls before the start date.</summary>
    [Parameter]
    public string? RangeErrorMessage { get; set; }

    [Parameter]
    public bool Required { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public bool ReadOnly { get; set; }

    [Parameter]
    public string? Class { get; set; }

    /// <summary>Earliest date the two fields offer.</summary>
    [Parameter]
    public DateOnly? Min { get; set; }

    /// <summary>Latest date the two fields offer.</summary>
    [Parameter]
    public DateOnly? Max { get; set; }

    /// <summary>
    /// Culture that shows and parses the dates, such as <c>es-CO</c>. It wins over the
    /// culture of the registered <see cref="TrazosLocalization"/>.
    /// </summary>
    [Parameter]
    public CultureInfo? Culture { get; set; }

    /// <summary>Keeps the native date pickers even when a culture is configured.</summary>
    [Parameter]
    public bool Native { get; set; }

    /// <summary>The start date, as a calendar day.</summary>
    /// <summary>First day of the week of the calendar. Defaults to the one of the culture.</summary>
    [Parameter]
    public DayOfWeek? FirstDayOfWeek { get; set; }

    /// <summary>
    /// Days that cannot be picked as the start or the end of the range, besides the ones out of
    /// <see cref="Min"/> and <see cref="Max"/>. A range can still go across them.
    /// </summary>
    [Parameter]
    public Func<DateOnly, bool>? IsDateDisabled { get; set; }

    /// <summary>
    /// Shortcuts of the calendar, such as <c>DateRangePreset.LastDays("Last 7 days", 7)</c>. Shown only
    /// with a culture, where the range has its own calendar.
    /// </summary>
    [Parameter]
    public IReadOnlyList<DateRangePreset>? Presets { get; set; }

    private ElementReference _trigger;
    private bool _isOpen;

    // Changes when a range is picked, so both fields drop the text and the error they had.
    private int _pickVersion;

    private CultureInfo? EffectiveCulture => Culture ?? _localization.Culture;

    /// <summary>With a culture the range has one calendar, which picks both dates, instead of one per field.</summary>
    private bool UsesRangeCalendar => !Native && !ReadOnly && EffectiveCulture is not null;

    private DayOfWeek EffectiveFirstDayOfWeek => FirstDayOfWeek ?? EffectiveCulture!.DateTimeFormat.FirstDayOfWeek;

    private string PickerId => $"{Id}-picker";

    private string PickerLabel =>
        string.IsNullOrEmpty(Label) ? _localization.DatePickerOpenRangeLabel : $"{_localization.DatePickerOpenRangeLabel}: {Label}";

    private async Task PickRangeAsync((DateOnly Start, DateOnly End) range)
    {
        _pickVersion++;
        await ClosePickerAsync(returnFocus: true);

        // Both values are kept before the callbacks: the parent re-renders after the first one and
        // would pass the old end back.
        var start = ToValue(range.Start, Start);
        var end = ToValue(range.End, End);
        Start = start;
        End = end;
        await StartChanged.InvokeAsync(start);
        await EndChanged.InvokeAsync(end);
        NotifyDatesChanged();
    }

    /// <summary>The date as the bound type. A <c>DateTime</c> keeps its time of day.</summary>
    private static TValue ToValue(DateOnly date, TValue previous)
    {
        if (UnderlyingType == typeof(DateOnly))
        {
            return (TValue)(object)date;
        }

        var time = previous is DateTime current ? current.TimeOfDay : TimeSpan.Zero;
        var kind = previous is DateTime old ? old.Kind : DateTimeKind.Unspecified;
        return (TValue)(object)DateTime.SpecifyKind(date.ToDateTime(TimeOnly.FromTimeSpan(time)), kind);
    }

    private async Task ClosePickerAsync(bool returnFocus)
    {
        _isOpen = false;
        if (!returnFocus)
        {
            return;
        }

        try
        {
            await _trigger.FocusAsync();
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            // Without JavaScript the focus stays where it was.
        }
    }

    private DateOnly? StartDate => ToDateOnly(Start);

    /// <summary>The end date, as a calendar day.</summary>
    private DateOnly? EndDate => ToDateOnly(End);

    /// <summary>Whether the end date falls before the start date.</summary>
    private bool HasRangeError => StartDate is { } start && EndDate is { } end && end < start;

    private bool GroupInvalid => !string.IsNullOrEmpty(Error) || HasRangeError;

    private bool HasFieldError(FieldIdentifier? field) =>
        field is { } id && _subscribedContext is { } context && context.GetValidationMessages(id).Any();

    private bool StartInvalid => GroupInvalid || HasFieldError(_startField);

    private bool EndInvalid => GroupInvalid || HasFieldError(_endField);

    /// <summary>The messages the range shows: the one of the range, then the ones of the model, each once.</summary>
    private IReadOnlyList<string> GetMessages()
    {
        if (!string.IsNullOrEmpty(Error))
        {
            return [Error];
        }

        var messages = new List<string>();
        if (HasRangeError)
        {
            messages.Add(RangeErrorMessage ?? _localization.DateRangeInvalidMessage);
        }

        messages.AddRange(ModelMessages);
        return messages;
    }

    /// <summary>The messages of the model for the two dates, without repetitions.</summary>
    private IReadOnlyList<string> ModelMessages
    {
        get
        {
            if (_subscribedContext is not { } context)
            {
                return Array.Empty<string>();
            }

            var messages = new List<string>();
            if (_startField is { } start)
            {
                messages.AddRange(context.GetValidationMessages(start));
            }

            if (_endField is { } end)
            {
                messages.AddRange(context.GetValidationMessages(end));
            }

            return messages.Distinct().ToArray();
        }
    }

    /// <summary>Id of the message with the given index.</summary>
    private string ErrorId(int index) => index == 0 ? $"{Id}-error" : $"{Id}-error-{index}";

    /// <summary>Ids of the messages, for the aria-describedby of the group.</summary>
    private string? ErrorIds(int count)
    {
        if (count == 0)
        {
            return null;
        }

        return string.Join(' ', Enumerable.Range(0, count).Select(ErrorId));
    }

    private static DateOnly? ToDateOnly(TValue value) => value switch
    {
        null => null,
        DateOnly date => date,
        DateTime dateTime => DateOnly.FromDateTime(dateTime),
        _ => null,
    };

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        _startField = StartExpression is null ? null : FieldIdentifier.Create(StartExpression);
        _endField = EndExpression is null ? null : FieldIdentifier.Create(EndExpression);
        WizardStep?.Track(this, _startField, _endField);

        var context = CascadedEditContext;
        if (!ReferenceEquals(context, _subscribedContext))
        {
            DetachContext();
            if (context is not null)
            {
                context.OnValidationStateChanged += HandleValidationStateChanged;
            }

            _subscribedContext = context;
        }
    }

    private async Task OnStartChanged(TValue value)
    {
        Start = value;
        await StartChanged.InvokeAsync(value);
        NotifyDatesChanged();
    }

    private async Task OnEndChanged(TValue value)
    {
        End = value;
        await EndChanged.InvokeAsync(value);
        NotifyDatesChanged();
    }

    /// <summary>Tells the form that the dates changed, so the model is validated again.</summary>
    private void NotifyDatesChanged()
    {
        if (_subscribedContext is not { } context)
        {
            return;
        }

        if (_startField is { } start)
        {
            context.NotifyFieldChanged(start);
        }

        if (_endField is { } end)
        {
            context.NotifyFieldChanged(end);
        }
    }

    private void HandleValidationStateChanged(object? sender, ValidationStateChangedEventArgs e) =>
        _ = InvokeAsync(StateHasChanged);

    private void DetachContext()
    {
        if (_subscribedContext is not null)
        {
            _subscribedContext.OnValidationStateChanged -= HandleValidationStateChanged;
            _subscribedContext = null;
        }
    }

    /// <inheritdoc />
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_localizationResolved)
        {
            _localizationResolved = true;
            _localization = TrazosLocalization.Resolve(TrazosServices);
        }

        return base.SetParametersAsync(parameters);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the subscription to the edit context.</summary>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (disposing)
        {
            DetachContext();
        }
    }
}
