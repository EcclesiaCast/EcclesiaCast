using System.Globalization;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

public sealed class NumberFieldTextTests
{
    [Theory]
    [InlineData(0.55, 0, 10, 1, 0.6)]
    [InlineData(-1, 0, 10, 1, 0)]
    [InlineData(99, 0, 10, 1, 10)]
    [InlineData(92.4, 10, 400, 0, 92)]
    public void A_value_is_rounded_and_held_in_its_range(
        double value, double minimum, double maximum, int decimals, double expected) =>
        Assert.Equal(expected, NumberFieldText.Clamp(value, minimum, maximum, decimals), 6);

    [Theory]
    [InlineData("1.15", 1.15)]
    [InlineData("1,15", 1.15)]
    [InlineData("  3 ", 3)]
    public void Both_decimal_separators_are_read(string text, double expected)
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            Assert.True(NumberFieldText.TryParse(text, out var value));
            Assert.Equal(expected, value, 6);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [InlineData("-")]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-∞")]
    [InlineData("1e999")]
    public void Half_typed_text_is_not_a_number(string text) =>
        Assert.False(NumberFieldText.TryParse(text, out _));

    /// <summary>
    /// The seconds of the transitions of the stream (review of 28k): with two
    /// decimals the 0,45 of «Elegante» is kept (with one it became 0,4), and it
    /// is written with the separator of the computer, as every other field.
    /// </summary>
    [Theory]
    [InlineData("es-AR", "0,45")]
    [InlineData("en-US", "0.45")]
    public void Hundredths_of_a_second_are_kept_and_written_with_the_computers_separator(string culture, string expected)
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            var kept = NumberFieldText.Clamp(0.45, 0, 5, 2);
            Assert.Equal(0.45, kept, 6);
            Assert.Equal(expected, NumberFieldText.Format(kept, 2));
            Assert.True(NumberFieldText.TryParse(expected, out var read));
            Assert.Equal(0.45, read, 6);
            // A value saved before, with one decimal, is read the same.
            Assert.Equal(0.6, NumberFieldText.Clamp(0.6, 0, 5, 2), 6);
            Assert.Equal(0.4, NumberFieldText.Clamp(0.45, 0, 5, 1), 6);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void The_value_is_written_with_its_decimals() =>
        Assert.Equal(0.5.ToString("F1", CultureInfo.CurrentCulture), NumberFieldText.Format(0.5, 1));
}
