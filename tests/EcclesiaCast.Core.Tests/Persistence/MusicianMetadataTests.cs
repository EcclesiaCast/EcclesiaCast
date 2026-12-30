using EcclesiaCast.Core.Playlists;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.Core.Tests.Persistence;

public class MusicianMetadataTests
{
    [Fact]
    public void Song_metadata_and_setlist_transpose_survive_reload()
    {
        using var db = new TempDatabase();
        var songs = new SongRepository(db.Path);
        var saved = songs.Save(new Song
        {
            Title = "Canto",
            Key = "Am",
            TimeSignature = "6/8",
            Bpm = 92,
            Mode = SongModes.Dorian,
            BeatsPerChord = 2,
            Sections = [new SongSection { Label = "Coro", Text = "[Am]Dios" }],
        });

        var playlists = new PlaylistRepository(db.Path);
        var playlist = playlists.Save(new Playlist
        {
            Name = "Domingo",
            Items =
            [
                new PlaylistItem
                {
                    Type = PlaylistItemType.Song,
                    Caption = saved.Title,
                    SongId = saved.Id,
                    TransposeSemitones = -3,
                },
            ],
        });

        var loadedSong = songs.Get(saved.Id)!;
        Assert.Equal("Am", loadedSong.Key);
        Assert.Equal("6/8", loadedSong.TimeSignature);
        Assert.Equal(92, loadedSong.Bpm);
        Assert.Equal(SongModes.Dorian, loadedSong.Mode);
        Assert.Equal(2, loadedSong.BeatsPerChord);

        var loadedItem = playlists.Get(playlist.Id)!.Items.Single();
        Assert.Equal(-3, loadedItem.TransposeSemitones);
    }
}
