using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Trazos.UI.Internal;

namespace Trazos.UI.Components;

/// <summary>
/// The calendar that <see cref="DateInput{TValue}"/> opens. It is part of the field; apps do not use it directly.
/// <para>
/// Keyboard: the arrows move by day and by week, Home and End go to the edges of the week, Page Up and
/// Page Down change the month (the year with Shift), Enter or Space picks the day and Escape closes.
/// </para>
/// </summary>
public partial class DatePickerPopup : IDisposable
{
    private const int DaysPerWeek = 7;
    private const int MonthsPerRow = 3;

    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private ElementReference _popup;
    private IJSObjectReference? _module;
    private DotNetObjectReference<DatePickerPopup>? _reference;
    private DateOnly _focused;
    private bool _moveFocus = true;
    private bool _disposed;

    /// <summary>Id of the popup.</summary>
    [Parameter, EditorRequired]
    public string Id { get; set; } = string.Empty;

    /// <summary>Accessible name of the popup.</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>The button that opened the popup, which is placed next to it.</summary>
    [Parameter]
    public ElementReference Trigger { get; set; }

    /// <summary>The date of the field.</summary>
    [Parameter]
    public DateOnly? Value { get; set; }

    /// <summary>Earliest date that can be picked.</summary>
    [Parameter]
    public DateOnly? Min { get; set; }

    /// <summary>Latest date that can be picked.</summary>
    [Parameter]
    public DateOnly? Max { get; set; }

    /// <summary>Picks a month instead of a day.</summary>
    [Parameter]
    public bool MonthOnly { get; set; }

    /// <summary>Culture of the names of the days and months.</summary>
    [Parameter]
    public CultureInfo Culture { get; set; } = CultureInfo.InvariantCulture;

    /// <summary>First day of the week.</summary>
    [Parameter]
    public DayOfWeek FirstDayOfWeek { get; set; }

    /// <summary>Raised with the picked date.</summary>
    [Parameter]
    public EventCallback<DateOnly> OnPick { get; set; }

    /// <summary>Raised when the popup asks to close; <c>true</c> when the focus goes back to the field.</summary>
    [Parameter]
    public EventCallback<bool> OnClose { get; set; }

    private TrazosLocalization Texts => TrazosLocalization.Resolve(TrazosServices);

    private DateOnly Today => Normalize(DateOnly.FromDateTime(DateTime.Today));

    private DateOnly? Selected => Value is { } value ? Normalize(value) : null;

    // The grid is Gregorian, so a culture with another calendar lends only its language when it can.
    private DateTimeFormatInfo DateFormat =>
        Culture.DateTimeFormat.Calendar is GregorianCalendar ? Culture.DateTimeFormat : CultureInfo.InvariantCulture.DateTimeFormat;

    private string Title => MonthOnly
        ? _focused.Year.ToString(CultureInfo.InvariantCulture)
        : $"{Capitalize(DateFormat.GetMonthName(_focused.Month))} {_focused.Year}";

    private IEnumerable<DayOfWeek> WeekDays =>
        Enumerable.Range(0, DaysPerWeek).Select(i => (DayOfWeek)(((int)FirstDayOfWeek + i) % DaysPerWeek));

    private string CellId(DateOnly date) => $"{Id}-{date.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}";

    private string CellText(DateOnly date) => MonthOnly
        ? Capitalize(DateFormat.GetAbbreviatedMonthName(date.Month))
        : date.Day.ToString(CultureInfo.InvariantCulture);

    private string CellLabel(DateOnly date) => MonthOnly
        ? $"{DateFormat.GetMonthName(date.Month)} {date.Year}"
        : date.ToString("D", DateFormat);

    private string Capitalize(string text) =>
        text.Length == 0 ? text : string.Concat(char.ToUpper(text[0], Culture).ToString(), text.AsSpan(1));

    private DateOnly Normalize(DateOnly date) => MonthOnly ? new DateOnly(date.Year, date.Month, 1) : date;

    private bool IsAllowed(DateOnly date) =>
        (Min is not { } min || date >= Normalize(min)) && (Max is not { } max || date <= Normalize(max));

    /// <summary>The cells of the grid by row; the days of other months are empty.</summary>
    private IEnumerable<DateOnly?[]> Rows()
    {
        if (MonthOnly)
        {
            return Enumerable.Range(1, 12).Select(month => (DateOnly?)new DateOnly(_focused.Year, month, 1)).Chunk(MonthsPerRow);
        }

        var first = new DateOnly(_focused.Year, _focused.Month, 1);
        var blanks = ((int)first.DayOfWeek - (int)FirstDayOfWeek + DaysPerWeek) % DaysPerWeek;
        var days = DateTime.DaysInMonth(first.Year, first.Month);
        var cells = (blanks + days + DaysPerWeek - 1) / DaysPerWeek * DaysPerWeek;
        return Enumerable.Range(0, cells)
            .Select(i => i < blanks || i >= blanks + days ? (DateOnly?)null : first.AddDays(i - blanks))
            .Chunk(DaysPerWeek);
    }

    /// <inheritdoc />
    protected override void OnInitialized() => _focused = Clamp(Selected ?? Today);

    private DateOnly Clamp(DateOnly date)
    {
        if (Min is { } min && date < Normalize(min))
        {
            return Normalize(min);
        }

        return Max is { } max && date > Normalize(max) ? Normalize(max) : date;
    }

    /// <summary>Shows another month. The focus stays on the button.</summary>
    private void Shift(int months) => _focused = Clamp(Move(_focused, months, 0));

    private static DateOnly Move(DateOnly date, int months, int days)
    {
        try
        {
            return date.AddMonths(months).AddDays(days);
        }
        catch (ArgumentOutOfRangeException)
        {
            // The edge of the calendar: stay on the last valid date.
            return date;
        }
    }

    private async Task OnKeyDownAsync(KeyboardEventArgs e)
    {
        if (e.Key == "Escape")
        {
            await OnClose.InvokeAsync(true);
            return;
        }

        var weekday = ((int)_focused.DayOfWeek - (int)FirstDayOfWeek + DaysPerWeek) % DaysPerWeek;
        (int Months, int Days)? step = (e.Key, MonthOnly) switch
        {
            ("ArrowLeft", false) => (0, -1),
            ("ArrowRight", false) => (0, 1),
            ("ArrowUp", false) => (0, -DaysPerWeek),
            ("ArrowDown", false) => (0, DaysPerWeek),
            ("Home", false) => (0, -weekday),
            ("End", false) => (0, DaysPerWeek - 1 - weekday),
            ("PageUp", false) => (e.ShiftKey ? -12 : -1, 0),
            ("PageDown", false) => (e.ShiftKey ? 12 : 1, 0),
            ("ArrowLeft", true) => (-1, 0),
            ("ArrowRight", true) => (1, 0),
            ("ArrowUp", true) => (-MonthsPerRow, 0),
            ("ArrowDown", true) => (MonthsPerRow, 0),
            ("Home", true) => (1 - _focused.Month, 0),
            ("End", true) => (12 - _focused.Month, 0),
            ("PageUp", true) => (-12, 0),
            ("PageDown", true) => (12, 0),
            _ => null,
        };

        if (step is { } move)
        {
            _focused = Clamp(Move(_focused, move.Months, move.Days));
            _moveFocus = true;
        }
    }

    private Task PickAsync(DateOnly date) => IsAllowed(date) ? OnPick.InvokeAsync(date) : Task.CompletedTask;

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (TrazosServices.GetService<IJSRuntime>() is not { } js)
        {
            return;
        }

        try
        {
            if (firstRender)
            {
                _module = await TrazosModule.ImportAsync(js);
                _reference = DotNetObjectReference.Create(this);
                await _module.InvokeVoidAsync("watchCalendar", Trigger, _popup, _reference);
            }

            if (_moveFocus && _module is not null && !_disposed)
            {
                _moveFocus = false;
                await _module.InvokeVoidAsync("focusById", CellId(_focused));
            }
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            // The calendar still works, without the placement and the outside click.
        }
    }

    /// <summary>Called by the browser when the user leaves the calendar. Not meant for app code.</summary>
    [JSInvokable]
    public Task CloseMenu() => InvokeAsync(() => _disposed ? Task.CompletedTask : OnClose.InvokeAsync(false));

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Removes the listeners of the calendar.</summary>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (disposing && _module is { } module)
        {
            _ = CleanupAsync(module);
        }
    }

    private async Task CleanupAsync(IJSObjectReference module)
    {
        try
        {
            await module.InvokeVoidAsync("unwatchMenu", Trigger);
            await module.DisposeAsync();
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            // The circuit is gone, and the listeners with it.
        }
        finally
        {
            _reference?.Dispose();
        }
    }
}
