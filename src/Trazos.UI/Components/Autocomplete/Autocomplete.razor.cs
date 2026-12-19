using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Trazos.UI.Components;

/// <summary>
/// Campo de búsqueda con sugerencias. Consulta <see cref="SearchFunc"/> mientras el usuario
/// escribe (con espera breve para no saturar el servidor) y permite elegir con mouse o teclado.
/// </summary>
public partial class Autocomplete<TItem> : IDisposable
{

    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private bool _trazosLocalized;

    /// <summary>
    /// Loads the default texts from the registered <see cref="TrazosLocalization"/> before the first
    /// parameters are applied, so an explicit parameter always wins.
    /// </summary>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_trazosLocalized)
        {
            _trazosLocalized = true;
            var localization = TrazosLocalization.Resolve(TrazosServices);
                NoResultsText = localization.AutocompleteNoResultsText;
                SearchingText = localization.AutocompleteSearchingText;
                ClearText = localization.AutocompleteClearText;
                CreateTextFormat = localization.AutocompleteSelectCreateTextFormat;
                CreatingTextFormat = localization.AutocompleteSelectCreatingTextFormat;
        }

        return base.SetParametersAsync(parameters);
    }
    private CancellationTokenSource? _searchCts;
    private List<TItem> _results = [];
    private string _query = string.Empty;
    private bool _isSearching;
    private bool _hasFocus;
    private bool _hasSearched;
    private int _activeIndex = -1;

    [Parameter]
    public string Id { get; set; } = $"trazos-autocomplete-{Guid.NewGuid():N}";

    [Parameter]
    public string? Label { get; set; }

    [Parameter]
    public string? Placeholder { get; set; }

    [Parameter]
    public string? HelperText { get; set; }

    [Parameter]
    public string? Error { get; set; }

    [Parameter]
    public bool Required { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Función de búsqueda. Recibe el texto escrito y un token de cancelación.
    /// Opcional cuando se pasa <see cref="Items"/>.
    /// </summary>
    [Parameter]
    public Func<string, CancellationToken, Task<IEnumerable<TItem>>>? SearchFunc { get; set; }

    /// <summary>
    /// Preloaded list filtered in memory by <see cref="ItemText"/> (case-insensitive
    /// "contains"). Used when <see cref="SearchFunc"/> is not set. With
    /// <see cref="MinChars"/> at 0, focusing the field lists the items.
    /// </summary>
    [Parameter]
    public IEnumerable<TItem>? Items { get; set; }

    /// <summary>Most results shown from a preloaded list.</summary>
    [Parameter]
    public int MaxResults { get; set; } = 50;

    /// <summary>Texto que representa a un elemento (se usa si no hay <see cref="ItemTemplate"/>).</summary>
    [Parameter, EditorRequired]
    public Func<TItem, string> ItemText { get; set; } = null!;

    /// <summary>Plantilla para pintar cada sugerencia y el elemento seleccionado.</summary>
    [Parameter]
    public RenderFragment<TItem>? ItemTemplate { get; set; }

    [Parameter]
    public TItem? SelectedItem { get; set; }

    [Parameter]
    public EventCallback<TItem?> SelectedItemChanged { get; set; }

    /// <summary>
    /// Si es true, el campo se limpia tras elegir (útil para agregar varios elementos seguidos).
    /// Si es false, el elemento elegido queda visible con un botón para quitarlo.
    /// </summary>
    [Parameter]
    public bool ClearOnSelect { get; set; }

    /// <summary>Caracteres mínimos antes de buscar.</summary>
    [Parameter]
    public int MinChars { get; set; } = 2;

    /// <summary>Espera en milisegundos tras la última tecla antes de buscar.</summary>
    [Parameter]
    public int DebounceMs { get; set; } = 300;

    [Parameter]
    public string NoResultsText { get; set; } = "Sin resultados";

    [Parameter]
    public string SearchingText { get; set; } = "Buscando…";

    [Parameter]
    public string ClearText { get; set; } = "Quitar selección";

    /// <summary>
    /// Called with the trimmed query when the user chooses the "create new" row.
    /// Until its task ends the list stays open with the row disabled, so it cannot run twice;
    /// if it fails, the typed text is kept.
    /// When set, the row appears as the last option whenever the query is non-empty
    /// and does not exactly match any result.
    /// </summary>
    [Parameter]
    public EventCallback<string> OnCreate { get; set; }

    /// <summary>Format string for the create row. <c>{0}</c> is replaced by the trimmed query.</summary>
    [Parameter]
    public string CreateTextFormat { get; set; } = "Create «{0}»";

    /// <summary>Format string for the create row while <see cref="OnCreate"/> runs. <c>{0}</c> is replaced by the trimmed query.</summary>
    [Parameter]
    public string CreatingTextFormat { get; set; } = "Creating «{0}»…";

    [Parameter]
    public string? Class { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private bool HasError => !string.IsNullOrEmpty(Error);

    private bool HasHelperText => !HasError && !string.IsNullOrEmpty(HelperText);

    private string ListId => $"{Id}-list";

    private string HelperId => $"{Id}-hint";

    private string ErrorId => $"{Id}-error";

    private string? DescribedBy => HasError ? ErrorId : HasHelperText ? HelperId : null;

    private string? AriaInvalid => HasError ? "true" : null;

    // True while OnCreate runs: the list stays open and every action waits.
    private bool _isCreating;

    private bool IsOpen => _isCreating || _hasFocus && _query.Trim().Length >= MinChars && (_hasSearched || _isSearching);

    private bool CanCreateFor(string term, IReadOnlyList<TItem> results) =>
        OnCreate.HasDelegate
        && term.Length > 0
        && !results.Any(item => string.Equals(ItemText(item).Trim(), term, StringComparison.CurrentCultureIgnoreCase));

    private bool ShowCreate => _isCreating || !_isSearching && _hasSearched && CanCreateFor(_query.Trim(), _results);

    private string GetOptionId(int index) => $"{Id}-option-{index}";

    private Task OnInputAsync(ChangeEventArgs e)
    {
        if (_isCreating)
        {
            return Task.CompletedTask;
        }

        _query = e.Value?.ToString() ?? string.Empty;
        _hasFocus = true;
        return SearchAsync(DebounceMs);
    }

    private async Task SearchAsync(int delay)
    {
        _activeIndex = -1;

        _searchCts?.Cancel();
        _searchCts?.Dispose();
        _searchCts = null;

        var term = _query.Trim();
        if (term.Length < MinChars)
        {
            _results = [];
            _hasSearched = false;
            _isSearching = false;
            return;
        }

        var cts = new CancellationTokenSource();
        _searchCts = cts;
        _isSearching = true;

        try
        {
            if (delay > 0)
            {
                await Task.Delay(delay, cts.Token);
            }

            var results = await RunSearchAsync(term, cts.Token);

            if (cts.IsCancellationRequested)
            {
                return;
            }

            _results = results.ToList();
            _activeIndex = _results.Count > 0 || CanCreateFor(term, _results) ? 0 : -1;
            _hasSearched = true;
        }
        catch (OperationCanceledException)
        {
            // Una búsqueda más reciente reemplazó a esta.
        }
        catch (Exception)
        {
            _results = [];
            _hasSearched = true;
        }
        finally
        {
            if (_searchCts == cts)
            {
                _isSearching = false;
            }
        }
    }

    private Task<IEnumerable<TItem>> RunSearchAsync(string term, CancellationToken token)
    {
        if (SearchFunc is not null)
        {
            return SearchFunc(term, token);
        }

        if (Items is null)
        {
            throw new InvalidOperationException("Autocomplete needs SearchFunc or Items.");
        }

        var matches = term.Length == 0
            ? Items
            : Items.Where(item => ItemText(item).Contains(term, StringComparison.CurrentCultureIgnoreCase));
        return Task.FromResult(matches.Take(Math.Max(1, MaxResults)));
    }

    private async Task OnKeyDownAsync(KeyboardEventArgs e)
    {
        if (_isCreating)
        {
            return;
        }

        var totalOptions = _results.Count + (ShowCreate ? 1 : 0);
        if (!IsOpen || totalOptions == 0)
        {
            if (e.Key == "Escape")
            {
                ResetQuery();
            }
            return;
        }

        switch (e.Key)
        {
            case "ArrowDown":
                _activeIndex = (_activeIndex + 1) % totalOptions;
                break;
            case "ArrowUp":
                _activeIndex = _activeIndex <= 0 ? totalOptions - 1 : _activeIndex - 1;
                break;
            case "Enter":
                if (_activeIndex >= 0 && _activeIndex < _results.Count)
                {
                    await SelectAsync(_results[_activeIndex]);
                }
                else if (ShowCreate && _activeIndex == _results.Count)
                {
                    await CreateAsync();
                }
                break;
            case "Escape":
                ResetQuery();
                break;
        }
    }

    private async Task OnFocus()
    {
        _hasFocus = true;
        // With MinChars at 0 the list opens on focus, like a select.
        if (MinChars <= 0 && !_hasSearched && !_isSearching)
        {
            await SearchAsync(0);
        }
    }

    private void Highlight(int index)
    {
        if (!_isCreating)
        {
            _activeIndex = index;
        }
    }

    private void OnBlur() => _hasFocus = false;

    private async Task SelectAsync(TItem item)
    {
        if (_isCreating)
        {
            return;
        }

        ResetQuery();

        if (!ClearOnSelect)
        {
            SelectedItem = item;
        }

        await SelectedItemChanged.InvokeAsync(item);
    }

    private async Task CreateAsync()
    {
        if (_isCreating)
        {
            return;
        }

        _isCreating = true;
        _activeIndex = _results.Count;
        try
        {
            await OnCreate.InvokeAsync(_query.Trim());
            ResetQuery();
        }
        finally
        {
            _isCreating = false;
            // Blazor does not render again after a failed handler, and the row must stop looking busy.
            StateHasChanged();
        }
    }

    private async Task ClearSelectionAsync()
    {
        SelectedItem = default;
        await SelectedItemChanged.InvokeAsync(default);
    }

    private void ResetQuery()
    {
        _searchCts?.Cancel();
        _query = string.Empty;
        _results = [];
        _hasSearched = false;
        _isSearching = false;
        _activeIndex = -1;
    }

    public void Dispose()
    {
        _searchCts?.Cancel();
        _searchCts?.Dispose();
    }
}
