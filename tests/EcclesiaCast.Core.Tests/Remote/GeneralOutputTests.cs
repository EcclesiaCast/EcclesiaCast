using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Core.Tests.Updates;

namespace EcclesiaCast.Core.Tests.Remote;

/// <summary>
/// What goes out at each address of the stream (1.6.1): the sermons on a page
/// of their own, and the general one showing only what is ticked.
/// </summary>
public class GeneralOutputTests
{
    private static readonly OnAirSource[] Sources = Enum.GetValues<OnAirSource>();

    [Fact]
    public void A_sermon_goes_to_its_own_page_and_not_to_the_songs()
    {
        Assert.True(OutputChannels.Shows(OutputChannel.Sermons, OnAirSource.Song, sermon: true));
        Assert.False(OutputChannels.Shows(OutputChannel.Songs, OnAirSource.Song, sermon: true));
        Assert.True(OutputChannels.Shows(OutputChannel.Songs, OnAirSource.Song, sermon: false));
        Assert.False(OutputChannels.Shows(OutputChannel.Sermons, OnAirSource.Song, sermon: false));
        Assert.False(OutputChannels.Shows(OutputChannel.Sermons, OnAirSource.Bible));
        Assert.False(OutputChannels.Shows(OutputChannel.Sermons, OnAirSource.QuickText));
    }

    [Theory]
    [InlineData(OnAirSource.Bible, false, OutputChannel.Bible)]
    [InlineData(OnAirSource.Song, false, OutputChannel.Songs)]
    [InlineData(OnAirSource.Song, true, OutputChannel.Sermons)]
    [InlineData(OnAirSource.QuickText, false, OutputChannel.Announcements)]
    [InlineData(OnAirSource.Media, false, OutputChannel.Announcements)]
    [InlineData(OnAirSource.Presentation, false, OutputChannel.Announcements)]
    [InlineData(OnAirSource.Web, false, OutputChannel.Announcements)]
    public void What_is_on_air_belongs_to_one_layer(OnAirSource source, bool sermon, OutputChannel layer)
    {
        Assert.Equal(layer, OutputChannels.LayerOf(source, sermon));
    }

    [Fact]
    public void By_default_the_general_page_shows_what_it_always_did()
    {
        foreach (var source in Sources)
        {
            foreach (var sermon in new[] { false, true })
            {
                var parts = OutputChannels.Parts(OutputChannel.All, source, sermon, GeneralOutput.Everything);
                Assert.Equal(OutputChannels.Shows(OutputChannel.All, source), parts.Words);
                Assert.True(parts.Overlays);
                Assert.True(parts.Media);
                Assert.True(parts.DrawsPlate);
                Assert.False(parts.CoveredByPlate);
            }
        }
    }

    [Fact]
    public void The_separate_pages_do_not_look_at_what_is_ticked_for_the_general_one()
    {
        var nothing = new GeneralOutput(false, false, false, false, false);
        foreach (var channel in Enum.GetValues<OutputChannel>().Where(c => c != OutputChannel.All))
        {
            foreach (var source in Sources)
            {
                foreach (var sermon in new[] { false, true })
                {
                    Assert.Equal(
                        OutputChannels.Parts(channel, source, sermon, GeneralOutput.Everything),
                        OutputChannels.Parts(channel, source, sermon, nothing));
                }
            }
        }
    }

    [Theory]
    [InlineData(OutputChannel.Bible, OnAirSource.Bible, true)]
    [InlineData(OutputChannel.Songs, OnAirSource.Song, true)]
    [InlineData(OutputChannel.Sermons, OnAirSource.Song, true)]
    [InlineData(OutputChannel.Songs, OnAirSource.Song, false)]
    [InlineData(OutputChannel.Sermons, OnAirSource.Song, false)]
    [InlineData(OutputChannel.Announcements, OnAirSource.QuickText, false)]
    [InlineData(OutputChannel.Announcements, OnAirSource.Media, false)]
    public void Unticking_a_kind_takes_only_it_off_the_general_page(OutputChannel unticked, OnAirSource source, bool sermon)
    {
        var general = GeneralOutput.Everything.With(unticked, false);
        var onAirLayer = OutputChannels.LayerOf(source, sermon);

        var parts = OutputChannels.Parts(OutputChannel.All, source, sermon, general);

        // What is unticked does not go out; anything else still does.
        Assert.Equal(onAirLayer != unticked, parts.Words);
        foreach (var kind in GeneralOutput.Kinds.Where(k => k != unticked))
            Assert.True(general.Includes(kind));
    }

    [Fact]
    public void A_song_stays_on_the_general_page_when_only_the_sermons_are_unticked()
    {
        var general = GeneralOutput.Everything.With(OutputChannel.Sermons, false);

        Assert.True(OutputChannels.Parts(OutputChannel.All, OnAirSource.Song, false, general).Words);
        Assert.False(OutputChannels.Parts(OutputChannel.All, OnAirSource.Song, true, general).Words);
    }

    [Fact]
    public void Without_announcements_the_general_page_has_no_lower_third_countdown_or_pictures()
    {
        var general = GeneralOutput.Everything.With(OutputChannel.Announcements, false);

        var parts = OutputChannels.Parts(OutputChannel.All, OnAirSource.Media, false, general);

        Assert.False(parts.Words);
        Assert.False(parts.Overlays);
        Assert.False(parts.Media);
        // The verses still go.
        Assert.True(OutputChannels.Parts(OutputChannel.All, OnAirSource.Bible, false, general).Words);
    }

    [Fact]
    public void Without_plates_the_general_page_keeps_its_words_back_under_the_plates_layer()
    {
        var general = GeneralOutput.Everything.With(OutputChannel.Plates, false);

        var parts = OutputChannels.Parts(OutputChannel.All, OnAirSource.Bible, false, general);

        Assert.False(parts.DrawsPlate);
        Assert.True(parts.CoveredByPlate);
        Assert.True(parts.Words);
    }

    [Fact]
    public void Nothing_ticked_leaves_the_general_page_empty()
    {
        var nothing = new GeneralOutput(false, false, false, false, false);
        foreach (var source in Sources)
        {
            foreach (var sermon in new[] { false, true })
            {
                var parts = OutputChannels.Parts(OutputChannel.All, source, sermon, nothing);
                Assert.False(parts.Words || parts.Overlays || parts.Media || parts.DrawsPlate);
            }
        }
    }

    [Fact]
    public void The_sermons_page_draws_no_plate_and_no_announcements()
    {
        var parts = OutputChannels.Parts(OutputChannel.Sermons, OnAirSource.Song, true, GeneralOutput.Everything);

        Assert.True(parts.Words);
        Assert.False(parts.Overlays);
        Assert.False(parts.Media);
        Assert.False(parts.DrawsPlate);
        Assert.True(parts.CoveredByPlate);
    }

    [Fact]
    public void The_boxes_start_ticked_and_are_remembered()
    {
        var settings = new MemorySettings();
        Assert.Equal(GeneralOutput.Everything, GeneralOutput.Load(settings));

        var general = GeneralOutput.Everything
            .With(OutputChannel.Songs, false)
            .With(OutputChannel.Plates, false);
        general.Save(settings);

        Assert.Equal("0", settings.Get("broadcast.general.canciones"));
        Assert.Equal("1", settings.Get("broadcast.general.biblia"));
        Assert.Equal(general, GeneralOutput.Load(settings));
    }

    [Fact]
    public void Every_kind_can_be_ticked_and_unticked()
    {
        foreach (var kind in GeneralOutput.Kinds)
        {
            Assert.False(GeneralOutput.Everything.With(kind, false).Includes(kind));
            Assert.True(GeneralOutput.Everything.With(kind, false).With(kind, true).Includes(kind));
        }
    }

    [Fact]
    public void The_sermons_have_a_style_of_their_own()
    {
        var settings = new MemorySettings();
        var styles = BroadcastStyles.Load(settings);
        Assert.Equal(BroadcastStyle.Default(OutputChannel.Sermons), styles.Sermons);
        Assert.False(styles.For(OutputChannel.Sermons).Uppercase);

        var mine = new BroadcastStyle { Position = BroadcastPosition.Top, FontSize = 40 };
        settings.Set(BroadcastStyles.SettingKey(OutputChannel.Sermons), mine.ToSetting());
        var loaded = BroadcastStyles.Load(settings);

        Assert.Equal("broadcast.style.sermones", BroadcastStyles.SettingKey(OutputChannel.Sermons));
        Assert.Equal(mine.Clamp(), loaded.For(OutputChannel.Sermons));
        // The songs keep theirs.
        Assert.Equal(BroadcastStyle.Default(OutputChannel.Songs), loaded.For(OutputChannel.Songs));
        Assert.Equal(BroadcastPosition.Bottom, loaded.With(OutputChannel.Sermons, new BroadcastStyle()).Sermons.Position);
    }

    [Fact]
    public void The_sermons_move_as_the_songs()
    {
        var rise = BroadcastLayerTransitions.Same(BroadcastTextEffect.Rise, 0.6);
        var transitions = BroadcastTransitions.Default.With(OutputChannel.Sermons, rise);

        Assert.Equal(rise, transitions.For(OutputChannel.Songs));
        Assert.Equal(rise, transitions.For(OutputChannel.Sermons));
    }
}
