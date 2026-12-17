using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Core.Tests.Media;

/// <summary>Tanda Q de la 1.6.1: a YouTube video added to play over the internet sounds.</summary>
public class YouTubeEntriesTests
{
    [Fact]
    public void A_video_added_to_play_over_the_internet_comes_in_with_its_sound()
    {
        var item = YouTubeEntries.Online("DctG4SabK9k", "YouTube");

        Assert.False(item.Muted);
        Assert.Equal(MediaType.YouTube, item.Type);
        Assert.Equal("DctG4SabK9k", item.YouTubeId);
        Assert.Equal("YouTube", item.Category);
        Assert.Equal(MediaBehavior.Foreground, item.Behavior);
        Assert.Equal(VideoEndBehavior.Logo, item.EndBehavior);
        Assert.Equal(YouTubeUrl.WatchUrl("DctG4SabK9k"), item.Path);
    }

    [Fact]
    public void A_tab_silenced_on_purpose_still_silences_it()
    {
        var item = YouTubeEntries.Online("DctG4SabK9k", "YouTube");
        var rule = new MediaTabRule(MediaTabMode.PerItem, LogoAtEnd: false, Muted: true);

        Assert.True(rule.Resolve(item).Muted);
        Assert.False(item.Muted);
    }

    [Fact]
    public void A_tab_that_is_not_silenced_lets_it_sound()
    {
        var item = YouTubeEntries.Online("DctG4SabK9k", "YouTube");

        Assert.False(MediaTabRule.Default.Resolve(item).Muted);
    }

    [Fact]
    public void Its_downloaded_copy_sounds_too()
    {
        var online = YouTubeEntries.Online("DctG4SabK9k", "YouTube");

        var copy = YouTubeDownloadFiles.LocalCopyOf(online, @"C:\datos\Rescate [DctG4SabK9k].mp4", "Anuncios");

        Assert.False(copy.Muted);
    }
}
