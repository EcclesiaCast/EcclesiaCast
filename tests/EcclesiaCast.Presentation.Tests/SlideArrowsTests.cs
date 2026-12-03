using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

public sealed class SlideArrowsTests
{
    [Theory]
    // Focus on the window, a list or a button: the arrows move the slides.
    [InlineData(false, false, false, false, false, true)]
    [InlineData(false, false, false, true, false, true)]
    // In a box they belong to the text.
    [InlineData(true, false, false, false, false, false)]
    [InlineData(true, false, true, false, false, false)]
    // The Bible search right after Enter projected a verse: they go on to the next one…
    [InlineData(true, true, true, false, false, true)]
    // …but not once a key was typed, nor with Ctrl, Shift or Alt.
    [InlineData(true, true, false, false, false, false)]
    [InlineData(true, true, true, true, false, false)]
    // The web page keeps them, wherever the rest is.
    [InlineData(false, false, false, false, true, false)]
    [InlineData(true, true, true, false, true, false)]
    public void The_arrows_move_the_slides_only_when_nobody_is_typing(
        bool inTextBox, bool inBibleSearch, bool searchDrives, bool modifiers, bool web, bool expected)
    {
        Assert.Equal(expected, SlideArrows.MoveSlides(inTextBox, inBibleSearch, searchDrives, modifiers, web));
    }

    [Fact]
    public void Right_goes_forward_and_left_back()
    {
        Assert.Equal(1, SlideArrows.Step(right: true));
        Assert.Equal(-1, SlideArrows.Step(right: false));
    }
}
