using EcclesiaCast.Core.Songs;
using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.Core.Tests.Persistence;

public class SongDesignShapeTests
{
    [Fact]
    public void Chosen_shape_is_kept_and_saving_the_song_does_not_lose_it()
    {
        using var temp = new TempDatabase();
        var songs = new SongRepository(temp.Path);
        var song = songs.Save(new Song { Title = "Santo", Sections = [new SongSection { Text = "Santo" }] });
        Assert.Null(songs.Get(song.Id)!.DesignOnScreenShape);

        songs.SetDesignShape(song.Id, false);
        var stale = new Song { Id = song.Id, Title = "Santo", Sections = [new SongSection { Text = "Santo" }] };
        songs.Save(stale);

        Assert.False(songs.Get(song.Id)!.DesignOnScreenShape);
    }
}
