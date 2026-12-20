using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Tests;

public sealed class PowerPointSongReaderTests
{
    [Fact]
    public void Where_nothing_converts_presentations_an_old_one_says_how_to_save_it()
    {
        Assert.Null(PlatformServices.Decks);

        var song = Assert.Single(PowerPointSongReader.Read([Path.Combine("himnos", "Santo.PPT")]));

        Assert.Null(song.Song);
        Assert.Equal(Textos.Canciones_PowerPoint_FormatoViejo, song.Problem);
    }
}
