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
/// The calendar that <see cref="DateInput{TValue}"/> and <see cref="DateRangeInput{TValue}"/> open. It is
/// part of those fields; apps do not use it directly.
/// <para>
/// The title opens the months of the year, and then a block of years, to reach a far date quickly.
/// Keyboard: the arrows move by day and by week, Home and End go to the edges of the week, Page Up and
/// Page Down change the month (the year with Shift), Enter or Space picks the day and Escape closes.
/// In the months and the years the arrows move by cell and Page Up and Page Down by page.
/// </para>
/// <para>
/// With <see cref="Range"/> the first click picks the start of a range and the second its end; the days
/// between them are highlighted.
/// </para>
/// </summary>
public partial class DatePickerPopup : IDisposable
{
    private const int DaysPerWeek = 7;
    private const int CellsPerRow = 3;
    private const int MonthsPerYear = 12;
    private const int YearsPerPage = 12;

    private static readonly IReadOnlyDictionary<string, object> NoAttributes = new Dictionary<string, object>();

    private enum PickerView
    {
        Days,
        Months,
        Years,
    }

    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private ElementReference _popup;
    private IJSObjectReference? _module;
    private DotNetObjectReference<DatePickerPopup>? _reference;
    private TrazosLocalization _texts = TrazosLocalization.Default();
    private PickerView _view;
    private DateOnly _focused;
    private DateOnly _today = DateOnly.FromDateTime(DateTime.Today);
    private DateOnly? _anchor;
    private DateOnly? _hover;
    private bool _moveFocus = true;
    private bool _userMoved;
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

    /// <summary>Days that cannot be picked, besides the ones out of <see cref="Min"/> and <see cref="Max"/>. Not used with <see cref="MonthOnly"/>.</summary>
    [Parameter]
    public Func<DateOnly, bool>? IsDateDisabled { get; set; }

    /// <summary>Picks a month instead of a day.</summary>
    [Parameter]
    public bool MonthOnly { get; set; }

    /// <summary>Culture of the names of the days and months.</summary>
    [Parameter]
    public CultureInfo Culture { get; set; } = CultureInfo.InvariantCulture;

    /// <summary>First day of the week.</summary>
    [Parameter]
    public DayOfWeek FirstDayOfWeek { get; set; }

    /// <summary>Picks two dates, a start and an end, instead of one.</summary>
    [Parameter]
    public bool Range { get; set; }

    /// <summary>First date of the current range, highlighted with <see cref="RangeEnd"/>.</summary>
    [Parameter]
    public DateOnly? RangeStart { get; set; }

    /// <summary>Last date of the current range.</summary>
    [Parameter]
    public DateOnly? RangeEnd { get; set; }

    /// <summary>Shortcuts shown under the calendar in range mode.</summary>
    [Parameter]
    public IReadOnlyList<DateRangePreset>? Presets { get; set; }

    /// <summary>Raised with the picked date.</summary>
    [Parameter]
    public EventCallback<DateOnly> OnPick { get; set; }

    /// <summary>Raised with the two picked dates of a range, in order.</summary>
    [Parameter]
    public EventCallback<(DateOnly Start, DateOnly End)> OnPickRange { get; set; }

    /// <summary>Raised when the popup asks to close; <c>true</c> when the focus goes back to the field.</summary>
    [Parameter]
    public EventCallback<bool> OnClose { get; set; }

    private TrazosLocalization Texts => _texts;

    private PickerView BaseView => MonthOnly ? PickerView.Months : PickerView.Days;

    private bool InBaseView => _view == BaseView;

    private DateOnly? Selected => Value is { } value ? Normalize(value) : null;

    // The grid is Gregorian, so a culture with another calendar lends only its language when it can.
    private DateTimeFormatInfo DateFormat =>
        Culture.DateTimeFormat.Calendar is GregorianCalendar ? Culture.DateTimeFormat : CultureInfo.InvariantCulture.DateTimeFormat;

    private int FirstYearOfPage => Math.Max(1, _focused.Year / YearsPerPage * YearsPerPage);

    private string Title => _view switch
    {
        PickerView.Days => $"{Capitalize(DateFormat.GetMonthName(_focused.Month))} {_focused.Year}",
        PickerView.Months => _focused.Year.ToString(CultureInfo.InvariantCulture),
        _ => $"{FirstYearOfPage}–{Math.Min(DateOnly.MaxValue.Year, FirstYearOfPage + YearsPerPage - 1)}",
    };

    /// <summary>Months moved by the outer buttons of the header: a year, or a page of years.</summary>
    private int LongStep => _view == PickerView.Years ? YearsPerPage * MonthsPerYear : MonthsPerYear;

    private string PreviousLabel => _view == PickerView.Years ? Texts.DatePickerPreviousYearsLabel : Texts.DatePickerPreviousYearLabel;

    private string NextLabel => _view == PickerView.Years ? Texts.DatePickerNextYearsLabel : Texts.DatePickerNextYearLabel;

    private string ZoomOutLabel => _view == PickerView.Days ? Texts.DatePickerShowMonthsLabel : Texts.DatePickerShowYearsLabel;

    private IEnumerable<DayOfWeek> WeekDays =>
        Enumerable.Range(0, DaysPerWeek).Select(i => (DayOfWeek)(((int)FirstDayOfWeek + i) % DaysPerWeek));

    // A month is named by its first day, so the focused date finds its month whatever its day.
    private string CellId(DateOnly date) => _view switch
    {
        PickerView.Years => $"{Id}-y{date.Year.ToString(CultureInfo.InvariantCulture)}",
        PickerView.Months => $"{Id}-{date.ToString("yyyyMM", CultureInfo.InvariantCulture)}01",
        _ => $"{Id}-{date.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}",
    };

    private string CellText(DateOnly date) => _view switch
    {
        PickerView.Days => date.Day.ToString(CultureInfo.InvariantCulture),
        PickerView.Months => Capitalize(DateFormat.GetAbbreviatedMonthName(date.Month)),
        _ => date.Year.ToString(CultureInfo.InvariantCulture),
    };

    private string CellLabel(DateOnly date) => _view switch
    {
        PickerView.Days => date.ToString("D", DateFormat),
        PickerView.Months => $"{DateFormat.GetMonthName(date.Month)} {date.Year}",
        _ => date.Year.ToString(CultureInfo.InvariantCulture),
    };

    private string Capitalize(string text) =>
        text.Length == 0 ? text : string.Concat(char.ToUpper(text[0], Culture).ToString(), text.AsSpan(1));

    private DateOnly Normalize(DateOnly date) => MonthOnly ? new DateOnly(date.Year, date.Month, 1) : date;

    /// <summary>Whether a value of the field (a day, or a month in month mode) can be picked.</summary>
    private bool IsAllowed(DateOnly date) =>
        (Min is not { } min || date >= Normalize(min))
        && (Max is not { } max || date <= Normalize(max))
        && (MonthOnly || IsDateDisabled is null || !IsDateDisabled(date));

    private bool IsRangeAllowed(DateOnly start, DateOnly end) => IsAllowed(Normalize(start)) && IsAllowed(Normalize(end));

    /// <summary>Whether a period from <paramref name="first"/> to <paramref name="last"/> has a day inside the limits.</summary>
    private bool Overlaps(DateOnly first, DateOnly last) =>
        (Min is not { } min || last >= min) && (Max is not { } max || first <= max);

    private bool IsCellAllowed(DateOnly date) => _view switch
    {
        _ when InBaseView => IsAllowed(date),
        PickerView.Months => Overlaps(date, date.AddMonths(1).AddDays(-1)),
        _ => Overlaps(date, new DateOnly(date.Year, 12, 31)),
    };

    private bool SameCell(DateOnly a, DateOnly b) => _view switch
    {
        PickerView.Days => a == b,
        PickerView.Months => a.Year == b.Year && a.Month == b.Month,
        _ => a.Year == b.Year,
    };

    private bool IsFocusedCell(DateOnly date) => SameCell(date, _focused);

    private bool IsToday(DateOnly date) => SameCell(date, _today);

    /// <summary>The highlighted range: the one being picked, or the current one of the field.</summary>
    private (DateOnly Low, DateOnly High)? Highlight
    {
        get
        {
            if (_anchor is { } anchor)
            {
                var other = _hover ?? anchor;
                return other < anchor ? (other, anchor) : (anchor, other);
            }

            if (RangeStart is { } start && RangeEnd is { } end && start <= end)
            {
                return (Normalize(start), Normalize(end));
            }

            return RangeStart is { } only ? (Normalize(only), Normalize(only)) : null;
        }
    }

    private bool IsSelected(DateOnly date)
    {
        if (!InBaseView)
        {
            var current = Value ?? RangeStart;
            return current is { } value && SameCell(date, value);
        }

        if (!Range)
        {
            return date == Selected;
        }

        return Highlight is { } range && date >= range.Low && date <= range.High;
    }

    private string CellClass(DateOnly date, bool selected)
    {
        var classes = new List<string> { "trazos-date-picker-cell" };
        if (Range && InBaseView && Highlight is { } range && date >= range.Low && date <= range.High)
        {
            classes.Add(date == range.Low ? "trazos-date-picker-range-start" : date == range.High ? "trazos-date-picker-range-end" : "trazos-date-picker-in-range");
            if (date == range.Low && date == range.High)
            {
                classes.Add("trazos-date-picker-range-end");
            }
        }
        else if (selected)
        {
            classes.Add("trazos-date-picker-selected");
        }

        if (IsToday(date))
        {
            classes.Add("trazos-date-picker-today");
        }

        return string.Join(' ', classes);
    }

    /// <summary>While the end of a range is being picked, the hovered day previews it.</summary>
    private IReadOnlyDictionary<string, object> HoverAttributes(DateOnly date) =>
        Range && InBaseView && _anchor is not null
            ? new Dictionary<string, object>
            {
                ["onmouseenter"] = EventCallback.Factory.Create<MouseEventArgs>(this, () => _hover = date),
            }
            : NoAttributes;

    /// <summary>The cells of the grid by row; the days of other months are empty.</summary>
    private IEnumerable<DateOnly?[]> Rows()
    {
        if (_view == PickerView.Months)
        {
            return Enumerable.Range(1, MonthsPerYear).Select(month => (DateOnly?)new DateOnly(_focused.Year, month, 1)).Chunk(CellsPerRow);
        }

        if (_view == PickerView.Years)
        {
            return Enumerable.Range(FirstYearOfPage, YearsPerPage)
                .Select(year => year <= DateOnly.MaxValue.Year ? (DateOnly?)new DateOnly(year, 1, 1) : null)
                .Chunk(CellsPerRow);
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
    protected override void OnInitialized()
    {
        _texts = TrazosLocalization.Resolve(TrazosServices);
        _view = BaseView;
        _focused = Clamp(Normalize(Value ?? RangeStart ?? _today));
    }

    private DateOnly Clamp(DateOnly date)
    {
        if (Min is { } min && date < Normalize(min))
        {
            return Normalize(min);
        }

        return Max is { } max && date > Normalize(max) ? Normalize(max) : date;
    }

    /// <summary>Shows another page. The focus stays on the button.</summary>
    private void Shift(int months)
    {
        _userMoved = true;
        _focused = Clamp(Move(_focused, months, 0));
    }

    private void ZoomOut()
    {
        _userMoved = true;
        _view = _view == PickerView.Days ? PickerView.Months : PickerView.Years;
        _moveFocus = true;
    }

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

        if (KeyStep(e.Key, e.ShiftKey) is { } move)
        {
            _userMoved = true;
            _focused = Clamp(Move(_focused, move.Months, move.Days));
            _moveFocus = true;
            if (_anchor is not null && InBaseView)
            {
                _hover = _focused;
            }
        }
    }

    private (int Months, int Days)? KeyStep(string key, bool shift)
    {
        if (_view == PickerView.Days)
        {
            var weekday = ((int)_focused.DayOfWeek - (int)FirstDayOfWeek + DaysPerWeek) % DaysPerWeek;
            return key switch
            {
                "ArrowLeft" => (0, -1),
                "ArrowRight" => (0, 1),
                "ArrowUp" => (0, -DaysPerWeek),
                "ArrowDown" => (0, DaysPerWeek),
                "Home" => (0, -weekday),
                "End" => (0, DaysPerWeek - 1 - weekday),
                "PageUp" => (shift ? -MonthsPerYear : -1, 0),
                "PageDown" => (shift ? MonthsPerYear : 1, 0),
                _ => null,
            };
        }

        // A cell is a month or a year.
        var unit = _view == PickerView.Months ? 1 : MonthsPerYear;
        var index = _view == PickerView.Months ? _focused.Month - 1 : _focused.Year - FirstYearOfPage;
        return key switch
        {
            "ArrowLeft" => (-unit, 0),
            "ArrowRight" => (unit, 0),
            "ArrowUp" => (-CellsPerRow * unit, 0),
            "ArrowDown" => (CellsPerRow * unit, 0),
            "Home" => (-index * unit, 0),
            "End" => ((YearsPerPage - 1 - index) * unit, 0),
            "PageUp" => (-YearsPerPage * unit, 0),
            "PageDown" => (YearsPerPage * unit, 0),
            _ => null,
        };
    }

    private Task PickCellAsync(DateOnly date)
    {
        if (!IsCellAllowed(date))
        {
            return Task.CompletedTask;
        }

        if (!InBaseView)
        {
            // A month or a year opens the next level, keeping the rest of the focused date.
            var month = _view == PickerView.Months ? date.Month : _focused.Month;
            var day = Math.Min(_focused.Day, DateTime.DaysInMonth(date.Year, month));
            _focused = Clamp(new DateOnly(date.Year, month, day));
            _view = _view == PickerView.Years ? PickerView.Months : PickerView.Days;
            _moveFocus = true;
            return Task.CompletedTask;
        }

        if (!Range)
        {
            return PickAsync(date);
        }

        if (_anchor is not { } anchor)
        {
            _anchor = date;
            _hover = date;
            return Task.CompletedTask;
        }

        return PickRangeAsync(anchor, date);
    }

    private Task PickAsync(DateOnly date) => IsAllowed(date) ? OnPick.InvokeAsync(date) : Task.CompletedTask;

    private Task PickRangeAsync(DateOnly first, DateOnly second)
    {
        var (start, end) = second < first ? (second, first) : (first, second);
        return OnPickRange.InvokeAsync((Normalize(start), Normalize(end)));
    }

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
                await UseBrowserTodayAsync(_module);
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

    /// <summary>
    /// On a server the clock of the machine can be in another day than the user, so today is the one
    /// of the browser.
    /// </summary>
    private async Task UseBrowserTodayAsync(IJSObjectReference module)
    {
        var text = await module.InvokeAsync<string?>("localToday");
        if (!DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var today) || today == _today)
        {
            return;
        }

        _today = today;
        if (Value is null && RangeStart is null && !_userMoved)
        {
            _focused = Clamp(Normalize(today));
            _moveFocus = true;
        }

        StateHasChanged();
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
