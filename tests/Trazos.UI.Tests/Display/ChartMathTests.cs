using System.Globalization;
using Trazos.UI.Components;

namespace Trazos.UI.Tests.Display;

/// <summary>The same cases as chartMath.test.ts of the React package, so both stacks agree.</summary>
public class ChartMathTests
{
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo EsCo = CultureInfo.GetCultureInfo("es-CO");

    private static ChartSeries[] Series(params string[] keys) =>
        keys.Select(key => new ChartSeries(key, key, [])).ToArray();

    [Theory]
    [InlineData(0.7, 1)]
    [InlineData(1.6, 2)]
    [InlineData(2.2, 2.5)]
    [InlineData(37, 50)]
    [InlineData(7_300_000, 10_000_000)]
    public void The_step_of_the_axis_is_1_2_2_5_or_5_times_a_power_of_ten(double rough, double expected) =>
        Assert.Equal(expected, ChartMath.NiceStep(rough), 9);

    [Fact]
    public void The_ticks_cover_the_domain_with_round_numbers()
    {
        Assert.Equal([0, 10, 20, 30, 40, 50], ChartMath.NiceTicks(0, 47, 5));
        Assert.Equal([-20, 0, 20, 40], ChartMath.NiceTicks(-12, 30, 4));
        Assert.Equal([0, 0.1, 0.2, 0.3], ChartMath.NiceTicks(0, 0.3, 3));
        Assert.Equal([0, 0.25, 0.5, 0.75, 1], ChartMath.NiceTicks(0, 0, 4));
    }

    [Fact]
    public void Compact_numbers_use_the_texts_of_the_localization()
    {
        var english = TrazosLocalization.Default();
        var spanish = TrazosLocalization.Spanish();
        Assert.Equal("12M", ChartMath.Compact(12_000_000m, EnUs, english));
        Assert.Equal("12 M", ChartMath.Compact(12_000_000m, EsCo, spanish));
        Assert.Equal("2,5 mil", ChartMath.Compact(2_500m, EsCo, spanish));
        Assert.Equal("1,25 mil M", ChartMath.Compact(1_250_000_000m, EsCo, spanish));
        Assert.Equal("-400K", ChartMath.Compact(-400_000m, EnUs, english));
        Assert.Equal("750", ChartMath.Compact(750m, EnUs, english));
    }

    [Fact]
    public void Percents_follow_the_culture_and_drop_trailing_zeros()
    {
        Assert.Equal("40%", ChartMath.Percent(40m, EnUs).Replace(" ", string.Empty, StringComparison.Ordinal));
        Assert.Equal("61.5%", ChartMath.Percent(61.538m, EnUs, 1).Replace(" ", string.Empty, StringComparison.Ordinal));
        Assert.Equal("60%", ChartMath.Percent(60m, EnUs, 1).Replace(" ", string.Empty, StringComparison.Ordinal));
    }

    [Fact]
    public void Each_series_gets_the_color_of_its_position_and_gray_past_the_fifth()
    {
        var slots = ChartMath.ColorSlots(Series("a", "b", "c", "d", "e", "f"), null);
        Assert.Equal([0, 1, 2, 3, 4, null], slots);
        Assert.Equal("var(--trazos-chart-1)", ChartMath.SlotColor(slots[0]));
        Assert.Equal("var(--trazos-chart-muted)", ChartMath.SlotColor(null));
    }

    [Fact]
    public void Only_the_emphasized_series_get_colors_in_their_order()
    {
        Assert.Equal([null, 0, null, 1], ChartMath.ColorSlots(Series("2021", "2022", "2023", "2024"), ["2024", "2022"]));
        Assert.Equal([0, 1], ChartMath.ColorSlots(Series("a", "b"), ["zzz"]));
    }

    [Fact]
    public void Category_labels_that_would_overlap_are_skipped_and_long_texts_shortened()
    {
        Assert.Equal(1, ChartMath.LabelStep(["Jan", "Feb", "Mar"], 80));
        Assert.Equal(2, ChartMath.LabelStep(["Jan", "Feb", "Mar"], 14));
        Assert.Equal("Short", ChartMath.FitText("Short", 100));
        Assert.Equal("A ver…", ChartMath.FitText("A very long employee name", 40));
    }

    [Fact]
    public void Svg_coordinates_always_use_a_point()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = EsCo;
            Assert.Equal("12.5", ChartMath.Px(12.5));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
