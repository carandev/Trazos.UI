using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Trazos.UI.Internal;

namespace Trazos.UI.Components;

/// <summary>
/// Date field for <c>DateOnly</c>, <c>DateTime</c> and their nullable forms.
/// <para>
/// Without a culture it is built on the native date picker, so it follows the
/// browser's locale and works with the keyboard and mobile pickers. With a
/// culture (the <see cref="Culture"/> parameter or the culture of the
/// registered <see cref="TrazosLocalization"/>) it shows a text box that reads
/// and writes the date the way the culture writes it, such as
/// <c>27/11/2026</c> in <c>es-CO</c>, with a button that opens a calendar in that culture. The text box
/// adds the separators while the user types, and also reads the date with other separators or with
/// none, such as <c>27112026</c>, so it can be typed with the numeric keyboard of a phone.
/// <see cref="Native"/> keeps the native picker even with a culture. <see cref="MonthOnly"/> turns it into a month
/// picker that binds the first day of the month. A <c>DateTime</c> keeps its
/// time of day when the date changes.
/// </para>
/// <para>
/// A typed date before <see cref="Min"/>, after <see cref="Max"/> or rejected by
/// <see cref="IsDateDisabled"/> is kept as typed and shows an error, and the bound value does not change.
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

    /// <summary>
    /// Days that cannot be picked, besides the ones out of <see cref="Min"/> and <see cref="Max"/>, such as
    /// weekends or holidays. The calendar shows them disabled and a typed one shows an error. Not used
    /// with <see cref="MonthOnly"/>.
    /// </summary>
    [Parameter]
    public Func<DateOnly, bool>? IsDateDisabled { get; set; }

    /// <summary>Shows the button that opens the calendar of a culture-aware field. On by default.</summary>
    [Parameter]
    public bool ShowCalendarButton { get; set; } = true;

    /// <summary>Keeps the native date picker even when a culture is configured.</summary>
    [Parameter]
    public bool Native { get; set; }

    /// <summary>First day of the week in the calendar of a culture-aware field. Defaults to the one of the culture.</summary>
    [Parameter]
    public DayOfWeek? FirstDayOfWeek { get; set; }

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

        value = ToValue(date);
        return true;
    }

    /// <summary>The date as the bound type. A <c>DateTime</c> keeps its time of day.</summary>
    private TValue ToValue(DateOnly date)
    {
        if (UnderlyingType == typeof(DateOnly))
        {
            return (TValue)(object)date;
        }

        var time = Value is DateTime current ? current.TimeOfDay : TimeSpan.Zero;
        var kind = Value is DateTime previous ? previous.Kind : DateTimeKind.Unspecified;
        return (TValue)(object)DateTime.SpecifyKind(date.ToDateTime(TimeOnly.FromTimeSpan(time)), kind);
    }

    private enum Rejection
    {
        None,
        Invalid,
        BeforeMin,
        AfterMax,
        Unavailable,
    }

    // Why the last text was rejected, for the message of the error.
    private Rejection _rejection;

    private bool TryParseDate(string text, out DateOnly date)
    {
        _rejection = Rejection.Invalid;
        date = default;

        DateOnly parsed;
        if (UsesNativePicker)
        {
            if (!DateOnly.TryParseExact(text, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                return false;
            }
        }
        else if (!TryParseCulture(text, out parsed))
        {
            return false;
        }

        // A date out of the limits is kept as typed, with an error that says why.
        _rejection = Check(parsed);
        if (_rejection != Rejection.None)
        {
            return false;
        }

        date = parsed;
        return true;
    }

    private DateOnly Normalize(DateOnly date) => MonthOnly ? new DateOnly(date.Year, date.Month, 1) : date;

    private Rejection Check(DateOnly date)
    {
        if (Min is { } min && date < Normalize(min))
        {
            return Rejection.BeforeMin;
        }

        if (Max is { } max && date > Normalize(max))
        {
            return Rejection.AfterMax;
        }

        return !MonthOnly && IsDateDisabled is not null && IsDateDisabled(date) ? Rejection.Unavailable : Rejection.None;
    }

    /// <inheritdoc />
    protected override string GetParseErrorMessage(string? text) => _rejection switch
    {
        Rejection.BeforeMin when Min is { } min => string.Format(CultureInfo.CurrentCulture, _localization.DateMinMessageFormat, DescribeLimit(min)),
        Rejection.AfterMax when Max is { } max => string.Format(CultureInfo.CurrentCulture, _localization.DateMaxMessageFormat, DescribeLimit(max)),
        Rejection.Unavailable => _localization.DateUnavailableMessage,
        _ => ParseErrorMessage,
    };

    /// <summary>A limit of the field, written the way the field shows dates.</summary>
    private string DescribeLimit(DateOnly date) => UsesNativePicker
        ? date.ToString(MonthOnly ? "Y" : "d", CultureInfo.CurrentCulture)
        : FormatForControl(Normalize(date));

    /// <summary>The fields of the date in the order of the culture: <c>d</c>, <c>M</c> and <c>y</c>.</summary>
    private List<char> FieldOrder()
    {
        var order = new List<char>();
        var quoted = false;
        foreach (var current in ParsePattern)
        {
            if (current == '\'')
            {
                quoted = !quoted;
            }
            else if (!quoted && current is ('d' or 'M' or 'y') && !order.Contains(current))
            {
                order.Add(current);
            }
        }

        return order;
    }

    /// <summary>
    /// Reads a date written in the order of the culture, with its separator, another usual one
    /// (<c>/ - . ,</c> or a space) or none at all, such as <c>27112026</c>.
    /// </summary>
    private bool TryParseCulture(string text, out DateOnly date)
    {
        date = default;
        var culture = EffectiveCulture!;
        var order = FieldOrder();
        var literals = DisplayPattern.Where(c => c is not ('d' or 'M' or 'y' or '\'')).ToHashSet();

        if (text.Any(c => !char.IsAsciiDigit(c) && !char.IsWhiteSpace(c) && "/-.,".IndexOf(c) < 0 && !literals.Contains(c)))
        {
            return false;
        }

        var groups = new List<string>();
        var digits = new StringBuilder();
        foreach (var current in text.Append(' '))
        {
            if (char.IsAsciiDigit(current))
            {
                digits.Append(current);
            }
            else if (digits.Length > 0)
            {
                groups.Add(digits.ToString());
                digits.Clear();
            }
        }

        // Only digits: two for the day and the month, four for the year.
        var length = order.Sum(field => field == 'y' ? 4 : 2);
        if (groups.Count == 1 && groups[0].Length == length && order.Count > 1)
        {
            var whole = groups[0];
            groups.Clear();
            var index = 0;
            foreach (var field in order)
            {
                var size = field == 'y' ? 4 : 2;
                groups.Add(whole.Substring(index, size));
                index += size;
            }
        }

        if (groups.Count != order.Count)
        {
            return false;
        }

        int day = 1, month = 0, year = 0;
        for (var i = 0; i < order.Count; i++)
        {
            var group = groups[i];
            if (order[i] == 'y' ? group.Length != 4 : group.Length > 2)
            {
                return false;
            }

            var value = int.Parse(group, CultureInfo.InvariantCulture);
            switch (order[i])
            {
                case 'd': day = value; break;
                case 'M': month = value; break;
                default: year = value; break;
            }
        }

        try
        {
            // The year and the month are the ones of the calendar of the culture, as they are shown.
            date = DateOnly.FromDateTime(culture.DateTimeFormat.Calendar.ToDateTime(year, month, day, 0, 0, 0, 0));
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    /// <summary>The pattern the text box adds the separators with, as the script reads it.</summary>
    private string? DateMask => UsesNativePicker || ReadOnly ? null : DisplayPattern.Replace("'", string.Empty, StringComparison.Ordinal);

    private bool _maskWatched;

    /// <summary>
    /// Loads the script of the separators the first time the user enters the field, so a page that
    /// only shows dates (or a test that only renders them) makes no call to JavaScript.
    /// </summary>
    private IReadOnlyDictionary<string, object>? InputAttributes
    {
        get
        {
            if (_maskWatched || DateMask is null)
            {
                return AdditionalAttributes;
            }

            // The attributes of the app win, as they would without the script.
            var attributes = new Dictionary<string, object>
            {
                ["onfocusin"] = EventCallback.Factory.Create<FocusEventArgs>(this, WatchMaskAsync),
            };
            foreach (var (name, value) in AdditionalAttributes ?? [])
            {
                attributes[name] = value;
            }

            return attributes;
        }
    }

    private async Task WatchMaskAsync()
    {
        if (_maskWatched || TrazosServices.GetService<IJSRuntime>() is not { } js)
        {
            return;
        }

        _maskWatched = true;
        try
        {
            var module = await TrazosModule.ImportAsync(js);
            await module.InvokeVoidAsync("watchDateMasks");
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            // Without the script the separators are typed by hand, and the field reads the date without them.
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

    private ElementReference _trigger;
    private bool _isOpen;

    // Changes when a date is picked, so the text box drops any invalid text the user had typed.
    private int _inputVersion;

    private string PickerId => $"{Id}-picker";

    private DayOfWeek EffectiveFirstDayOfWeek => FirstDayOfWeek ?? EffectiveCulture!.DateTimeFormat.FirstDayOfWeek;

    private DateOnly? CurrentDate => Value switch
    {
        DateOnly date => date,
        DateTime dateTime => DateOnly.FromDateTime(dateTime),
        _ => null,
    };

    /// <summary>The name of the calendar, with the name of the field so two of them on a page differ.</summary>
    private string PickerLabel
    {
        get
        {
            var action = MonthOnly ? _localization.DatePickerOpenMonthLabel : _localization.DatePickerOpenLabel;
            var fieldName = Label;
            if (string.IsNullOrEmpty(fieldName) && AdditionalAttributes?.TryGetValue("aria-label", out var name) == true)
            {
                fieldName = name?.ToString();
            }

            return string.IsNullOrEmpty(fieldName) ? action : $"{action}: {fieldName}";
        }
    }

    private async Task PickAsync(DateOnly date)
    {
        _inputVersion++;
        await ClosePickerAsync(returnFocus: true);
        await SetValueAsync(ToValue(date));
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

    private Task OnChanged(ChangeEventArgs e) => SetValueFromStringAsync(e.Value?.ToString());
}
