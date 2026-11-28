using System.Globalization;
using Microsoft.AspNetCore.Components;
using Trazos.UI.Components;
using Trazos.UI.Extensions;

namespace Trazos.UI.Tests.Forms;

public class NumberInputCultureTests : BunitContext
{
    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");
    private static readonly CultureInfo UnitedStates = CultureInfo.GetCultureInfo("en-US");

    /// <summary>Registers the localization with a culture, the way an app does.</summary>
    private void UseCulture(CultureInfo culture)
    {
        var localization = TrazosLocalization.Default();
        localization.Culture = culture;
        Services.AddTrazosUI(o => o.Localization = localization);
    }

    [Fact]
    public async Task The_culture_of_the_localization_reads_the_comma_decimal()
    {
        UseCulture(Colombia);

        decimal value = 0;
        var cut = Render<NumberInput<decimal>>(p => p.Add(x => x.ValueChanged, (decimal v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "7,5" });

        Assert.Equal(7.5m, value);
    }

    [Fact]
    public async Task The_culture_parameter_wins_over_the_culture_of_the_localization()
    {
        UseCulture(Colombia);

        decimal value = 0;
        var cut = Render<NumberInput<decimal>>(p => p
            .Add(x => x.Culture, UnitedStates)
            .Add(x => x.ValueChanged, (decimal v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "7.5" });

        Assert.Equal(7.5m, value);
    }

    [Fact]
    public void Without_a_culture_the_field_keeps_the_current_culture()
    {
        var cut = Render<NumberInput<decimal>>(p => p.Add(x => x.Value, 7.5m));

        var expected = 7.5m.ToString("#,0.############", CultureInfo.CurrentCulture);
        Assert.Equal(expected, cut.Find("input").GetAttribute("value"));
    }

    [Fact]
    public async Task Without_a_culture_the_field_reads_the_number_with_the_current_culture()
    {
        decimal value = 0;
        var cut = Render<NumberInput<decimal>>(p => p.Add(x => x.ValueChanged, (decimal v) => value = v));

        await cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = "7.5" });

        Assert.True(decimal.TryParse("7.5", NumberStyles.Number, CultureInfo.CurrentCulture, out var expected));
        Assert.Equal(expected, value);
    }
}
