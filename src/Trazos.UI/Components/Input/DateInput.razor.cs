using System;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Trazos.UI.Components;

/// <summary>
/// Date field for <c>DateOnly</c>, <c>DateTime</c> and their nullable forms.
/// <para>
/// Without a culture it is built on the native date picker, so it follows the
/// browser's locale and works with the keyboard and mobile pickers. With a
/// culture (the <see cref="Culture"/> parameter or the culture of the
/// registered <see cref="TrazosLocalization"/>) it shows a text box that reads
/// and writes the date the way the culture writes it, such as
/// <c>27/11/2026</c> in <c>es-CO</c>. <see cref="Native"/> keeps the native
/// picker even with a culture. <see cref="MonthOnly"/> turns it into a month
/// picker that binds the first day of the month. A <c>DateTime</c> keeps its
/// time of day when the date changes.
/// </para>
/// <para>
/// Works standalone or bound inside an EditForm.
/// </para>
/// </summary>
public partial class DateInput<TValue> : FormFieldBase<TValue>
{
    private static readonly Type UnderlyingType = Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue);

    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private TrazosLocalization _localization = TrazosLocalization.Default();
    private bool _localizationResolved;

    public DateInput() : base("trazos-date")
    {
        if (UnderlyingType != typeof(DateOnly) && UnderlyingType != typeof(DateTime))
        {
            throw new InvalidOperationException(
                $"DateInput does not support {typeof(TValue)}. Use DateOnly or DateTime, or their nullable forms.");
        }
    }

    /// <summary>Picks a month instead of a day. The bound value is the first day of that month.</summary>
    [Parameter]
    public bool MonthOnly { get; set; }

    /// <summary>Earliest date the picker offers.</summary>
    [Parameter]
    public DateOnly? Min { get; set; }

    /// <summary>Latest date the picker offers.</summary>
    [Parameter]
    public DateOnly? Max { get; set; }

    /// <summary>
    /// Culture that shows and parses the date, such as <c>es-CO</c>. It wins over the
    /// culture of the registered <see cref="TrazosLocalization"/>. Without a culture the
    /// field keeps the native picker.
    /// </summary>
    [Parameter]
    public CultureInfo? Culture { get; set; }

    /// <summary>Keeps the native date picker even when a culture is configured.</summary>
    [Parameter]
    public bool Native { get; set; }

    [Parameter]
    public bool ReadOnly { get; set; }

    [Parameter]
    public RenderFragment? LeadingIcon { get; set; }

    [Parameter]
    public RenderFragment? TrailingIcon { get; set; }

    /// <summary>The culture that shows and parses the date: the parameter, then the localization, then none.</summary>
    private CultureInfo? EffectiveCulture => Culture ?? _localization.Culture;

    /// <summary>Whether the field shows the native picker instead of a text box.</summary>
    private bool UsesNativePicker => Native || EffectiveCulture is null;

    private string Format => MonthOnly ? "yyyy-MM" : "yyyy-MM-dd";

    /// <summary>The pattern the date is written with: the culture's short date, with two digits.</summary>
    private string DisplayPattern => MonthOnly ? "MM/yyyy" : NormalizePattern(EffectiveCulture!.DateTimeFormat.ShortDatePattern);

    /// <summary>The pattern the date is read with: the culture's own, which accepts one or two digits.</summary>
    private string ParsePattern => MonthOnly ? "M/yyyy" : EffectiveCulture!.DateTimeFormat.ShortDatePattern;

    private string? FormatDate(DateOnly? date) => date?.ToString(Format, CultureInfo.InvariantCulture);

    protected override string? FormatValueAsString(TValue value) => value switch
    {
        DateOnly date => FormatForControl(date),
        DateTime dateTime => FormatForControl(DateOnly.FromDateTime(dateTime)),
        _ => string.Empty,
    };

    private string FormatForControl(DateOnly date) => UsesNativePicker
        ? date.ToString(Format, CultureInfo.InvariantCulture)
        : date.ToString(DisplayPattern, EffectiveCulture!);

    /// <summary>The placeholder of the text box: the pattern of the culture with localized letters.</summary>
    private string? Placeholder => UsesNativePicker ? null : BuildPlaceholder();

    private string BuildPlaceholder()
    {
        var separator = EffectiveCulture!.DateTimeFormat.DateSeparator;
        if (MonthOnly)
        {
            return $"{_localization.DatePlaceholderMonth}{separator}{_localization.DatePlaceholderYear}";
        }

        return ReplacePatternLetters(DisplayPattern);
    }

    /// <summary>Writes the day and the month of a .NET date pattern with two digits, as the culture reads them.</summary>
    private static string NormalizePattern(string pattern)
    {
        var builder = new StringBuilder();
        var index = 0;

        while (index < pattern.Length)
        {
            var current = pattern[index];
            if (current is 'd' or 'M' or 'y')
            {
                while (index < pattern.Length && pattern[index] == current)
                {
                    index++;
                }

                builder.Append(current switch
                {
                    'd' => "dd",
                    'M' => "MM",
                    _ => "yyyy",
                });
            }
            else
            {
                builder.Append(current);
                index++;
            }
        }

        return builder.ToString();
    }

    /// <summary>Replaces the day, month and year of a .NET date pattern with the localized letters.</summary>
    private string ReplacePatternLetters(string pattern)
    {
        var builder = new StringBuilder();
        var index = 0;

        while (index < pattern.Length)
        {
            var current = pattern[index];
            if (current is 'd' or 'M' or 'y')
            {
                while (index < pattern.Length && pattern[index] == current)
                {
                    index++;
                }

                builder.Append(current switch
                {
                    'd' => _localization.DatePlaceholderDay,
                    'M' => _localization.DatePlaceholderMonth,
                    _ => _localization.DatePlaceholderYear,
                });
            }
            else
            {
                builder.Append(current);
                index++;
            }
        }

        return builder.ToString();
    }

    /// <inheritdoc />
    protected override string DefaultParseErrorMessage(TrazosLocalization localization) => localization.InvalidDateMessage;

    protected override bool TryParseValueFromString(string? text, out TValue value)
    {
        value = default!;
        if (string.IsNullOrWhiteSpace(text))
        {
            return default(TValue) is null;
        }

        if (!TryParseDate(text, out var date))
        {
            return false;
        }

        if (UnderlyingType == typeof(DateOnly))
        {
            value = (TValue)(object)date;
            return true;
        }

        var time = Value is DateTime current ? current.TimeOfDay : TimeSpan.Zero;
        var kind = Value is DateTime previous ? previous.Kind : DateTimeKind.Unspecified;
        value = (TValue)(object)DateTime.SpecifyKind(date.ToDateTime(TimeOnly.FromTimeSpan(time)), kind);
        return true;
    }

    private bool TryParseDate(string text, out DateOnly date)
    {
        date = default;

        if (UsesNativePicker)
        {
            return DateOnly.TryParseExact(text, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
        }

        if (!DateOnly.TryParseExact(text, ParsePattern, EffectiveCulture, DateTimeStyles.None, out var parsed))
        {
            return false;
        }

        // The text box has no picker to grey out the days out of range, so the
        // field keeps the limits itself.
        date = Clamp(parsed);
        return true;
    }

    private DateOnly Clamp(DateOnly date)
    {
        if (Min is { } min && date < min)
        {
            return min;
        }

        if (Max is { } max && date > max)
        {
            return max;
        }

        return date;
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

    private Task OnChanged(ChangeEventArgs e) => SetValueFromStringAsync(e.Value?.ToString());
}
