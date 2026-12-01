using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Tests.Presentation;

public class QuickTextOverMediaTests
{
    private static MediaItem Media(MediaType type, MediaBehavior behavior) =>
        new() { Id = 7, Name = "Anuncio", Type = type, Behavior = behavior };

    [Fact]
    public void Nothing_on_screen_or_a_background_lets_the_quick_text_through()
    {
        Assert.False(QuickTextOverMedia.Hides(null));
        Assert.False(QuickTextOverMedia.Hides(Media(MediaType.Image, MediaBehavior.Background)));
        Assert.False(QuickTextOverMedia.ComesBack(Media(MediaType.Video, MediaBehavior.Background)));
    }

    [Theory]
    [InlineData(MediaType.Image)]
    [InlineData(MediaType.Video)]
    public void A_picture_or_video_in_the_foreground_steps_aside_and_comes_back(MediaType type)
    {
        var media = Media(type, MediaBehavior.Foreground);

        Assert.True(QuickTextOverMedia.Hides(media));
        Assert.True(QuickTextOverMedia.ComesBack(media));
    }

    [Theory]
    [InlineData(MediaType.YouTube)]
    [InlineData(MediaType.Web)]
    [InlineData(MediaType.Window)]
    public void A_live_feed_steps_aside_but_does_not_come_back(MediaType type)
    {
        var media = Media(type, MediaBehavior.Foreground);

        Assert.True(QuickTextOverMedia.Hides(media));
        Assert.False(QuickTextOverMedia.ComesBack(media));
    }
}
