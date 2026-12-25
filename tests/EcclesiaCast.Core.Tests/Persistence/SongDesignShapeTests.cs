using EcclesiaCast.Core.Presentation;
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

    [Fact]
    public void A_picture_is_in_use_while_any_song_or_sermon_has_it_also_in_the_trash()
    {
        using var temp = new TempDatabase();
        var songs = new SongRepository(temp.Path);
        var name = new string('a', 32) + ".png";
        var slide = new SongSection { Text = string.Empty };
        slide.SetOverride(new SlideOverride(Elements: [SlideElement.Picture(name, 100, 100)]));
        var sermon = songs.Save(new Song { Title = "Anuncio", IsSermon = true, Sections = [slide] });

        Assert.True(songs.UsesPicture(name));
        Assert.False(songs.UsesPicture(new string('b', 32) + ".png"));
        songs.Delete(sermon.Id);
        Assert.True(songs.UsesPicture(name));
    }
}
