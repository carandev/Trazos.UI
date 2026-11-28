using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Trazos.UI.Components;
using Trazos.UI.Extensions;

namespace Trazos.UI.Tests.Structure;

public class LocalizationTests : BunitContext
{
    private void UseSpanish() => Services.AddTrazosUI(o => o.Localization = TrazosLocalization.Spanish());

    private IRenderedComponent<Pagination> RenderPagination(Action<ComponentParameterCollectionBuilder<Pagination>>? extra = null) =>
        Render<Pagination>(p =>
        {
            p.Add(x => x.Page, 1).Add(x => x.PageSize, 10).Add(x => x.TotalCount, 6);
            extra?.Invoke(p);
        });

    [Fact]
    public void Without_configuration_components_keep_their_shipped_texts()
    {
        var cut = RenderPagination();

        Assert.Contains("1–6 of 6", cut.Find(".trazos-pagination-summary").TextContent);
        Assert.Equal("Pagination", cut.Find("nav").GetAttribute("aria-label"));
        Assert.Equal("Search", Render<SearchInput>().Find("input").GetAttribute("aria-label"));
    }

    [Fact]
    public void AddTrazosUI_without_a_localization_keeps_the_shipped_texts()
    {
        Services.AddTrazosUI();

        Assert.Contains("1–6 of 6", RenderPagination().Find(".trazos-pagination-summary").TextContent);
    }

    [Fact]
    public void The_spanish_preset_translates_every_component_default()
    {
        UseSpanish();

        var cut = RenderPagination();
        Assert.Contains("1–6 de 6", cut.Find(".trazos-pagination-summary").TextContent);
        Assert.Equal("Paginación", cut.Find("nav").GetAttribute("aria-label"));
        Assert.Equal("Buscar", Render<SearchInput>().Find("input").GetAttribute("aria-label"));
        Assert.Equal("Sin resultados", Render<AutocompleteSelect<string, string>>().Instance.NoResultsText);
        Assert.Equal("Ingresa un número válido.", Render<NumberInput<decimal>>().Instance.ParseErrorMessage);
        Assert.Equal("Ingresa una fecha válida.", Render<DateInput<DateOnly>>().Instance.ParseErrorMessage);
    }

    [Fact]
    public void An_explicit_parameter_wins_over_the_preset_and_survives_rerenders()
    {
        UseSpanish();

        var cut = RenderPagination(p => p.Add(x => x.SummaryFormat, "{0} a {1} ({2})"));
        Assert.Contains("1 a 6 (6)", cut.Find(".trazos-pagination-summary").TextContent);

        cut.Render(p => p.Add(x => x.Page, 1));
        Assert.Contains("1 a 6 (6)", cut.Find(".trazos-pagination-summary").TextContent);
        Assert.Equal("Paginación", cut.Find("nav").GetAttribute("aria-label"));
    }

    public static TheoryData<string> Presets => ["English", "Spanish"];

    [Theory]
    [MemberData(nameof(Presets))]
    public void Every_text_of_a_preset_is_filled_in(string preset)
    {
        var localization = (TrazosLocalization)typeof(TrazosLocalization).GetMethod(preset)!.Invoke(null, null)!;

        var empty = typeof(TrazosLocalization)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(string))
            // Currency is an optional setting (null = the culture's currency), not a text.
            .Where(p => p.Name != nameof(TrazosLocalization.Currency))
            .Where(p => string.IsNullOrWhiteSpace((string?)p.GetValue(localization)))
            .Select(p => p.Name);

        Assert.Empty(empty);
    }

    [Fact]
    public void The_registered_localization_is_available_from_DI()
    {
        UseSpanish();

        Assert.Equal("{0}–{1} de {2}", Services.GetRequiredService<TrazosLocalization>().PaginationSummaryFormat);
    }
}
