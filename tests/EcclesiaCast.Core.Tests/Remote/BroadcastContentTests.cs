using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.Core.Tests.Remote;

public class BroadcastContentTests
{
    [Fact]
    public void Every_announcement_starts_off_the_stream()
    {
        var content = new BroadcastContent();

        Assert.False(content.QuickText);
        Assert.False(content.Overlay);
        Assert.False(content.Countdown);
        Assert.False(content.Lets(OnAirSource.QuickText, mediaTabIncluded: true));
        Assert.False(content.Lets(OnAirSource.Media, mediaTabIncluded: false));
        Assert.False(content.Lets(OnAirSource.Presentation, mediaTabIncluded: false));
    }

    [Theory]
    [InlineData(OnAirSource.Song)]
    [InlineData(OnAirSource.Bible)]
    public void Verses_and_songs_always_go_out(OnAirSource source)
    {
        Assert.True(new BroadcastContent().Lets(source, mediaTabIncluded: false));
    }

    [Fact]
    public void Each_box_lets_out_only_its_own()
    {
        Assert.True(new BroadcastContent(QuickText: true).Lets(OnAirSource.QuickText, mediaTabIncluded: false));
        Assert.False(new BroadcastContent(Overlay: true, Countdown: true).Lets(OnAirSource.QuickText, mediaTabIncluded: true));
        Assert.True(new BroadcastContent().Lets(OnAirSource.Media, mediaTabIncluded: true));
        Assert.True(new BroadcastContent().Lets(OnAirSource.Presentation, mediaTabIncluded: true));
    }

    [Fact]
    public void The_box_of_a_folder_does_not_depend_on_the_capitals_of_its_name()
    {
        Assert.Equal(BroadcastContent.MediaTabKey("Avisos"), BroadcastContent.MediaTabKey("AVISOS"));
    }
}
