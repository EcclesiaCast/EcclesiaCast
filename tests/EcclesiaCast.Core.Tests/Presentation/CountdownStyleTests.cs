using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Tests.Presentation;

public class CountdownStyleTests
{
    [Fact]
    public void Nothing_saved_gives_the_classic_style()
    {
        Assert.Same(CountdownStyle.Classic, CountdownStyle.Parse(null));
        Assert.Same(CountdownStyle.Classic, CountdownStyle.Parse("no es json"));
    }

    [Fact]
    public void A_saved_style_comes_back_as_it_was()
    {
        var style = CountdownStyle.Presets[2] with { ClockColor = "#ff0000", HeadingFont = "Arial" };

        var back = CountdownStyle.Parse(style.ToSetting());

        Assert.Equal(style.Normalized(), back);
        Assert.Equal("#FF0000", back.ClockColor);
    }

    [Fact]
    public void Odd_values_are_brought_inside_what_can_be_drawn()
    {
        var style = new CountdownStyle { ClockColor = "rojo", ClockScale = 9, HeadingFont = " " }.Normalized();

        Assert.Equal("#FFFFFF", style.ClockColor);
        Assert.Equal(1.4, style.ClockScale);
        Assert.Equal("Segoe UI", style.HeadingFont);
    }

    [Fact]
    public void The_ready_styles_have_different_names()
    {
        Assert.Equal(CountdownStyle.Presets.Count, CountdownStyle.Presets.Select(p => p.Name).Distinct().Count());
        Assert.All(CountdownStyle.Presets, p => Assert.Equal(p, p.Normalized()));
    }

    [Theory]
    [InlineData(true, true, CountdownPlace.Both)]
    [InlineData(true, false, CountdownPlace.Screen)]
    [InlineData(false, true, CountdownPlace.Stream)]
    [InlineData(false, false, CountdownPlace.Screen)]
    public void The_place_follows_the_two_switches(bool screen, bool stream, CountdownPlace expected)
    {
        var place = CountdownPlaces.From(screen, stream);

        Assert.Equal(expected, place);
        Assert.Equal(expected != CountdownPlace.Stream, place.OnScreen());
        Assert.Equal(expected != CountdownPlace.Screen, place.OnStream());
    }

    [Fact]
    public void The_number_is_the_size_of_the_style_and_the_closing_words_a_fixed_one()
    {
        var big = CountdownStyle.Presets.Single(s => s.Name == "Grande");

        Assert.Equal(260, CountdownLook.ClockFontSize(CountdownStyle.Classic, finished: false));
        Assert.Equal(260 * 1.35, CountdownLook.ClockFontSize(big, finished: false), 6);
        Assert.Equal(150, CountdownLook.ClockFontSize(big, finished: true));
        // A scale out of range is brought back first, as the screens do.
        Assert.Equal(260 * 1.4, CountdownLook.ClockFontSize(CountdownStyle.Classic with { ClockScale = 5 }, false), 6);
    }

    [Fact]
    public void The_line_on_top_is_written_in_capitals_only_when_the_style_says_so()
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        var big = CountdownStyle.Presets.Single(s => s.Name == "Grande");

        Assert.Equal("Empezamos en", CountdownLook.HeadingText(CountdownStyle.Classic, "Empezamos en", culture));
        Assert.Equal("EMPEZAMOS EN", CountdownLook.HeadingText(big, "Empezamos en", culture));
        Assert.Equal(string.Empty, CountdownLook.HeadingText(big, null, culture));
    }
}
