using EcclesiaCast.Core.Audio;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Playlists;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.Core.Tests.Persistence;

/// <summary>
/// Restoring part of a copy, or adding it to what is here (tanda F de la
/// copia de seguridad, 9/12/2026). The rule a merge never breaks: nothing
/// that was here goes away, and what comes keeps pointing at the right rows.
/// Always on throwaway libraries.
/// </summary>
public class LibraryMergeTests : IDisposable
{
    private readonly TempDatabase _here = new();
    private readonly TempDatabase _copy = new();
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"ecclesiacast-merge-test-{Guid.NewGuid():N}");

    public LibraryMergeTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        _here.Dispose();
        _copy.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }

    // ── Building libraries ───────────────────────────────────────────────

    private static Song AddSong(string db, string title, string lyrics, bool sermon = false, string artist = "") =>
        new SongRepository(db).Save(new Song
        {
            Title = title,
            Artist = artist,
            IsSermon = sermon,
            Sections = [new SongSection { Order = 0, Label = "Estrofa 1", Text = lyrics }],
        });

    private static SlideTheme AddOwnTheme(string db, Song song, string color)
    {
        var theme = new ThemeRepository(db).Save(new SlideTheme
        {
            Name = $"Tema propio de «{song.Title}»",
            Kind = ThemeKind.Song,
            OwnerSongId = song.Id,
            TextColor = color,
        });
        new SongRepository(db).SetTheme(song.Id, theme.Id);
        return theme;
    }

    private static MediaItem AddMedia(string db, string name, string category, string path, MediaType type = MediaType.Image) =>
        new MediaRepository(db).Add(new MediaItem { Name = name, Category = category, Path = path, Type = type });

    private static int AddBible(string db, string name, params string[] verses) =>
        new BibleRepository(db).Import(name, name[..3].ToUpperInvariant(), "es", new ParsedBible(
        [
            new ParsedBook(1, "Génesis", verses.Select((text, i) => new ParsedVerse(1, i + 1, text)).ToList()),
        ])).Id;

    private static Playlist AddPlaylist(string db, string name, params PlaylistItem[] items) =>
        new PlaylistRepository(db).Save(new Playlist
        {
            Name = name,
            Items = items.Select((item, i) => { item.Order = i; return item; }).ToList(),
        });

    private static IReadOnlyList<Song> Songs(string db) => new SongRepository(db).Search();

    private static RestoreSelection Everything(string db) => RestoreSelection.All(LibraryMerge.Describe(db));

    private string MakeFile(string folder, string name, int size, byte seed = 0)
    {
        var dir = Path.Combine(_root, folder);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, name);
        File.WriteAllBytes(path, Enumerable.Range(0, size).Select(i => (byte)((i + seed) % 251)).ToArray());
        return path;
    }

    // ── What a copy holds ────────────────────────────────────────────────

    [Fact]
    public void The_summary_counts_sermons_apart_from_songs_and_media_by_tab()
    {
        AddSong(_copy.Path, "Cuán grande es Él", "Señor mi Dios");
        AddSong(_copy.Path, "Sublime gracia", "Sublime gracia del Señor");
        AddSong(_copy.Path, "El buen pastor", "Juan 10", sermon: true);
        AddMedia(_copy.Path, "fondo", "Fondos", @"C:\no-esta\fondo.jpg");
        AddMedia(_copy.Path, "aviso", "Anuncios", @"C:\no-esta\aviso.jpg");
        AddMedia(_copy.Path, "otro aviso", "Anuncios", @"C:\no-esta\otro.jpg");
        new AudioRepository(_copy.Path).Add(new AudioTrack { Name = "ofrenda", Path = @"C:\no-esta\ofrenda.mp3" });

        var contents = LibraryMerge.Describe(_copy.Path);

        Assert.Equal(2, contents.Songs);
        Assert.Equal(1, contents.Sermons);
        Assert.Equal(1, contents.MediaTabs.Single(t => t.Name == "Fondos").Count);
        Assert.Equal(2, contents.MediaTabs.Single(t => t.Name == "Anuncios").Count);
        Assert.Equal(1, contents.MediaTabs.Single(t => t.Name == LibraryPackage.MusicGroup).Count);
        Assert.Equal(4, contents.MediaItems);
    }

    // ── Merging ──────────────────────────────────────────────────────────

    [Fact]
    public void A_merge_adds_what_the_copy_has_and_keeps_everything_that_was_here()
    {
        var mine = AddSong(_here.Path, "Mi canción", "Sólo de acá");
        var myMedia = AddMedia(_here.Path, "mi fondo", "Fondos", @"C:\aca\fondo.jpg");
        var myList = AddPlaylist(_here.Path, "Domingo",
            new PlaylistItem { Type = PlaylistItemType.Song, SongId = mine.Id },
            new PlaylistItem { Type = PlaylistItemType.Media, MediaId = myMedia.Id });

        var theirs = AddSong(_copy.Path, "De la copia", "Letra de la otra iglesia");
        AddOwnTheme(_copy.Path, theirs, "#FFCC00");
        var sermon = AddSong(_copy.Path, "El buen pastor", "Juan 10", sermon: true);
        var aviso = AddMedia(_copy.Path, "aviso", "Anuncios", @"C:\alla\aviso.jpg");
        var bible = AddBible(_copy.Path, "Reina Valera", "En el principio", "Y la tierra");
        AddPlaylist(_copy.Path, "Domingo",
            new PlaylistItem { Type = PlaylistItemType.Song, SongId = theirs.Id },
            new PlaylistItem { Type = PlaylistItemType.Song, SongId = sermon.Id },
            new PlaylistItem { Type = PlaylistItemType.Media, MediaId = aviso.Id },
            new PlaylistItem { Type = PlaylistItemType.BiblePassage, BibleVersionId = bible, BookNumber = 1, Chapter = 1, VerseStart = 1 });

        LibraryMerge.Merge(_here.Path, _copy.Path, Everything(_copy.Path));

        // Everything that was here is still here, untouched.
        Assert.Equal("Sólo de acá", new SongRepository(_here.Path).Get(mine.Id)!.Sections.Single().Text);
        Assert.Contains(new MediaRepository(_here.Path).GetAll(), m => m.Id == myMedia.Id && m.Path == @"C:\aca\fondo.jpg");
        Assert.Equal(2, new PlaylistRepository(_here.Path).Get(myList.Id)!.Items.Count);

        // What came keeps its relations, pointed at the new rows.
        var songs = Songs(_here.Path);
        var came = songs.Single(s => s.Title == "De la copia");
        var own = new ThemeRepository(_here.Path).Get(came.ThemeId!.Value)!;
        Assert.Equal(came.Id, own.OwnerSongId);
        Assert.Equal("#FFCC00", own.TextColor);
        Assert.True(songs.Single(s => s.Title == "El buen pastor").IsSermon);

        var lists = new PlaylistRepository(_here.Path).GetAll();
        var brought = lists.Single(p => p.Name == "Domingo (copia)");
        Assert.Equal(4, brought.Items.Count);
        Assert.Equal(came.Id, brought.Items[0].SongId);
        Assert.Equal(songs.Single(s => s.Title == "El buen pastor").Id, brought.Items[1].SongId);
        var newAviso = new MediaRepository(_here.Path).GetAll().Single(m => m.Name == "aviso");
        Assert.Equal(newAviso.Id, brought.Items[2].MediaId);
        Assert.Equal("Anuncios", newAviso.Category);
        var version = new BibleRepository(_here.Path).GetVersions().Single();
        Assert.Equal(version.Id, brought.Items[3].BibleVersionId);
        Assert.Equal(2, version.VerseCount);
    }

    [Fact]
    public void A_song_and_a_sermon_come_with_their_own_colour_or_gradient()
    {
        // Tanda R: the background of colour of its own travels with the copy.
        var song = AddSong(_copy.Path, "De la copia", "Letra");
        var sermon = AddSong(_copy.Path, "El buen pastor", "Juan 10", sermon: true);
        new SongRepository(_copy.Path).SetBackgroundFill(song.Id, "#5B1A2B");
        new SongRepository(_copy.Path).SetBackgroundFill(sermon.Id, "#0B1A33;#1E3A8A;45");

        LibraryMerge.Merge(_here.Path, _copy.Path, Everything(_copy.Path));

        var songs = Songs(_here.Path);
        Assert.Equal("#5B1A2B", songs.Single(s => s.Title == "De la copia").BackgroundFill);
        Assert.Equal("#0B1A33;#1E3A8A;45", songs.Single(s => s.Title == "El buen pastor").BackgroundFill);
    }

    [Fact]
    public void Something_with_the_same_name_is_a_conflict_and_when_equal_the_suggestion_is_to_leave_it()
    {
        AddSong(_here.Path, "Sublime gracia", "Sublime gracia del Señor");
        AddSong(_here.Path, "Cuán grande es Él", "Señor mi Dios");
        AddSong(_copy.Path, "sublime gracia", "Sublime gracia del Señor");
        AddSong(_copy.Path, "Cuán grande es Él", "Señor mi Dios, al contemplar los cielos");
        AddSong(_copy.Path, "Nueva", "Sin conflicto");

        var conflicts = LibraryMerge.FindConflicts(_here.Path, _copy.Path, Everything(_copy.Path));

        Assert.Equal(2, conflicts.Count);
        var same = conflicts.Single(c => c.Name == "sublime gracia");
        Assert.True(same.Identical);
        Assert.Equal(ConflictAction.Skip, same.Action);
        var different = conflicts.Single(c => c.Name == "Cuán grande es Él");
        Assert.False(different.Identical);
        Assert.Equal(ConflictAction.Copy, different.Action);

        var result = LibraryMerge.Merge(_here.Path, _copy.Path, Everything(_copy.Path), RestoreMode.Merge, conflicts);

        var titles = Songs(_here.Path).Select(s => s.Title).Order().ToList();
        Assert.Equal(["Cuán grande es Él", "Cuán grande es Él (copia)", "Nueva", "Sublime gracia"], titles);
        Assert.Equal(1, result.Skipped);
        Assert.Equal(2, result.Added);
    }

    [Fact]
    public void Replacing_one_puts_the_copy_over_it_in_the_same_place_so_playlists_keep_pointing_at_it()
    {
        var mine = AddSong(_here.Path, "Cuán grande es Él", "Letra vieja");
        var list = AddPlaylist(_here.Path, "Domingo", new PlaylistItem { Type = PlaylistItemType.Song, SongId = mine.Id });
        var theirs = AddSong(_copy.Path, "Cuán grande es Él", "Letra corregida", artist: "Carl Boberg");
        AddOwnTheme(_copy.Path, theirs, "#00FF00");

        var conflicts = LibraryMerge.FindConflicts(_here.Path, _copy.Path, Everything(_copy.Path));
        conflicts.Single().Action = ConflictAction.Replace;
        var result = LibraryMerge.Merge(_here.Path, _copy.Path, Everything(_copy.Path), RestoreMode.Merge, conflicts);

        Assert.Equal(1, result.Replaced);
        var song = Songs(_here.Path).Single();
        Assert.Equal(mine.Id, song.Id);
        Assert.Equal("Carl Boberg", song.Artist);
        Assert.Equal("Letra corregida", new SongRepository(_here.Path).Get(song.Id)!.Sections.Single().Text);
        Assert.Equal(song.Id, new ThemeRepository(_here.Path).Get(song.ThemeId!.Value)!.OwnerSongId);
        Assert.Equal(mine.Id, new PlaylistRepository(_here.Path).Get(list.Id)!.Items.Single().SongId);
    }

    [Fact]
    public void Putting_a_song_over_one_with_its_own_look_leaves_no_orphan_theme()
    {
        var mine = AddSong(_here.Path, "Santo", "Santo, santo, santo");
        var ownTheme = AddOwnTheme(_here.Path, mine, "#FF0000");
        AddSong(_copy.Path, "Santo", "Santo es el Señor");

        var conflicts = LibraryMerge.FindConflicts(_here.Path, _copy.Path, Everything(_copy.Path));
        conflicts.Single().Action = ConflictAction.Replace;
        LibraryMerge.Merge(_here.Path, _copy.Path, Everything(_copy.Path), RestoreMode.Merge, conflicts);

        Assert.Null(Songs(_here.Path).Single().ThemeId);
        Assert.Null(new ThemeRepository(_here.Path).Get(ownTheme.Id));
    }

    [Fact]
    public void A_skipped_song_is_still_found_by_the_playlist_that_comes_with_the_copy()
    {
        var mine = AddSong(_here.Path, "Sublime gracia", "Sublime gracia del Señor");
        var theirs = AddSong(_copy.Path, "Sublime gracia", "Sublime gracia del Señor");
        AddPlaylist(_copy.Path, "Santa cena", new PlaylistItem { Type = PlaylistItemType.Song, SongId = theirs.Id });

        LibraryMerge.Merge(_here.Path, _copy.Path, Everything(_copy.Path));

        Assert.Single(Songs(_here.Path));
        Assert.Equal(mine.Id, new PlaylistRepository(_here.Path).GetAll().Single().Items.Single().SongId);
    }

    [Fact]
    public void A_slides_own_background_points_at_the_same_media_here()
    {
        // Here the ids are taken: the copy's media gets another one.
        AddMedia(_here.Path, "uno de acá", "Fondos", @"C:\aca\uno.jpg");
        AddMedia(_here.Path, "otro de acá", "Fondos", @"C:\aca\otro.jpg");
        var coro = AddMedia(_copy.Path, "fondo del coro", "Fondos", @"C:\alla\coro.jpg");
        var repo = new SongRepository(_copy.Path);
        var song = repo.Get(AddSong(_copy.Path, "Santo", "Santo, santo").Id)!;
        song.Sections[0].SetOverride(new EcclesiaCast.Core.Presentation.SlideOverride(BackgroundMediaId: coro.Id));
        repo.Save(song);

        LibraryMerge.Merge(_here.Path, _copy.Path, Everything(_copy.Path));

        var here = new MediaRepository(_here.Path).GetAll().Single(m => m.Name == "fondo del coro");
        Assert.NotEqual(coro.Id, here.Id);
        var section = Songs(_here.Path).Single(s => s.Title == "Santo").Sections.Single();
        Assert.Equal(here.Id, section.GetOverride()!.BackgroundMediaId);
    }

    [Fact]
    public void Only_the_chosen_kinds_come_and_a_playlist_drops_what_did_not()
    {
        var song = AddSong(_copy.Path, "Una canción", "letra");
        var sermon = AddSong(_copy.Path, "Un sermón", "punto 1", sermon: true);
        var fondo = AddMedia(_copy.Path, "fondo", "Fondos", @"C:\alla\fondo.jpg");
        AddMedia(_copy.Path, "aviso", "Anuncios", @"C:\alla\aviso.jpg");
        AddPlaylist(_copy.Path, "Domingo",
            new PlaylistItem { Type = PlaylistItemType.Song, SongId = song.Id },
            new PlaylistItem { Type = PlaylistItemType.Song, SongId = sermon.Id },
            new PlaylistItem { Type = PlaylistItemType.Media, MediaId = fondo.Id });

        var selection = new RestoreSelection { Sermons = true, Playlists = true };
        selection.MediaTabs.Add("Anuncios");
        LibraryMerge.Merge(_here.Path, _copy.Path, selection);

        Assert.Equal("Un sermón", Songs(_here.Path).Single().Title);
        Assert.Equal("aviso", new MediaRepository(_here.Path).GetAll().Single().Name);
        var items = new PlaylistRepository(_here.Path).GetAll().Single().Items;
        Assert.Equal(Songs(_here.Path).Single().Id, items.Single().SongId);
    }

    [Fact]
    public void A_bible_comes_with_all_its_verses_and_an_equal_one_is_left()
    {
        AddBible(_here.Path, "Reina Valera", "En el principio", "Y la tierra");
        AddBible(_copy.Path, "Reina Valera", "En el principio", "Y la tierra");
        AddBible(_copy.Path, "Nueva Versión", "Al principio", "La tierra", "Y dijo Dios");

        var conflicts = LibraryMerge.FindConflicts(_here.Path, _copy.Path, Everything(_copy.Path));
        Assert.True(conflicts.Single().Identical);

        LibraryMerge.Merge(_here.Path, _copy.Path, Everything(_copy.Path), RestoreMode.Merge, conflicts);

        var versions = new BibleRepository(_here.Path).GetVersions();
        Assert.Equal(2, versions.Count);
        Assert.Equal(3, versions.Single(v => v.Name == "Nueva Versión").VerseCount);
    }

    [Fact]
    public void A_different_bible_put_over_keeps_its_place_and_gets_the_copys_verses()
    {
        var mine = AddBible(_here.Path, "Reina Valera", "Texto viejo");
        AddBible(_copy.Path, "Reina Valera", "Texto nuevo", "Otro versículo");

        var conflicts = LibraryMerge.FindConflicts(_here.Path, _copy.Path, Everything(_copy.Path));
        Assert.False(conflicts.Single().Identical);
        conflicts.Single().Action = ConflictAction.Replace;
        LibraryMerge.Merge(_here.Path, _copy.Path, Everything(_copy.Path), RestoreMode.Merge, conflicts);

        var version = new BibleRepository(_here.Path).GetVersions().Single();
        Assert.Equal(mine, version.Id);
        Assert.Equal(2, version.VerseCount);
    }

    // ── Replacing part of the library ───────────────────────────────────

    [Fact]
    public void Replacing_only_the_songs_leaves_them_as_in_the_copy_and_does_not_touch_the_rest()
    {
        var kept = AddSong(_here.Path, "Está en las dos", "vieja");
        var gone = AddSong(_here.Path, "Sólo acá", "se va");
        var sermon = AddSong(_here.Path, "Mi sermón", "punto", sermon: true);
        var media = AddMedia(_here.Path, "mi fondo", "Fondos", @"C:\aca\fondo.jpg");
        var list = AddPlaylist(_here.Path, "Domingo",
            new PlaylistItem { Type = PlaylistItemType.Song, SongId = kept.Id },
            new PlaylistItem { Type = PlaylistItemType.Song, SongId = gone.Id },
            new PlaylistItem { Type = PlaylistItemType.Media, MediaId = media.Id });

        AddSong(_copy.Path, "Está en las dos", "nueva");
        AddSong(_copy.Path, "Sólo en la copia", "llega");
        AddMedia(_copy.Path, "otro fondo", "Fondos", @"C:\alla\otro.jpg");

        LibraryMerge.Merge(_here.Path, _copy.Path, new RestoreSelection { Songs = true }, RestoreMode.Replace);

        var songs = Songs(_here.Path);
        Assert.Equal(["Está en las dos", "Mi sermón", "Sólo en la copia"], songs.Select(s => s.Title).Order().ToList());
        Assert.Equal(kept.Id, songs.Single(s => s.Title == "Está en las dos").Id);
        Assert.Equal("nueva", new SongRepository(_here.Path).Get(kept.Id)!.Sections.Single().Text);
        Assert.Equal(sermon.Id, songs.Single(s => s.IsSermon).Id);
        Assert.Equal("mi fondo", new MediaRepository(_here.Path).GetAll().Single().Name);

        // The playlist keeps the song that is still there and the media, and
        // loses the one that went instead of pointing at nothing.
        var items = new PlaylistRepository(_here.Path).Get(list.Id)!.Items;
        Assert.Equal(2, items.Count);
        Assert.Equal(kept.Id, items[0].SongId);
        Assert.Equal(media.Id, items[1].MediaId);
    }

    [Fact]
    public void Replacing_the_themes_makes_the_copys_main_themes_the_main_ones()
    {
        new ThemeRepository(_here.Path).Save(new SlideTheme { Name = "Canciones", Kind = ThemeKind.Song });
        var theirs = new ThemeRepository(_copy.Path).Save(new SlideTheme { Name = "Azul", Kind = ThemeKind.Song, TextColor = "#0000FF" });
        new SqliteSettingsStore(_copy.Path).Set(ThemeSeeder.DefaultSongThemeKey, theirs.Id.ToString());

        LibraryMerge.Merge(_here.Path, _copy.Path, new RestoreSelection { Themes = true }, RestoreMode.Replace);

        var theme = new ThemeRepository(_here.Path).GetAll().Single();
        Assert.Equal("Azul", theme.Name);
        Assert.Equal(theme.Id.ToString(), new SqliteSettingsStore(_here.Path).Get(ThemeSeeder.DefaultSongThemeKey));
    }

    // ── Between a Mac and Windows (tanda 28o) ───────────────────────────

    /// <summary>«Canción» as a Mac may write it: the «o» and its accent apart (NFD).</summary>
    private static readonly string Apart = "Canción".Normalize(System.Text.NormalizationForm.FormD);

    [Fact]
    public void A_name_written_on_a_mac_is_the_same_name_written_on_windows()
    {
        AddSong(_here.Path, "Canción del alba", "letra de acá");
        AddSong(_copy.Path, Apart + " del alba", "letra de la copia");

        var conflicts = LibraryMerge.FindConflicts(_here.Path, _copy.Path, new RestoreSelection { Songs = true });

        var conflict = Assert.Single(conflicts);
        Assert.Equal(ConflictAction.Copy, conflict.Action);

        // Brought as a copy: the new name sees the one here, however its accent was written.
        LibraryMerge.Merge(_here.Path, _copy.Path, new RestoreSelection { Songs = true }, RestoreMode.Merge, conflicts);

        Assert.Equal([Apart + " del alba (copia)", "Canción del alba"],
            Songs(_here.Path).Select(s => s.Title).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Replacing_a_media_tab_put_over_the_one_with_the_same_name_from_a_mac()
    {
        var mine = AddMedia(_here.Path, "Canción", "Fondos", @"C:\aca\cancion.mp4", MediaType.Video);
        var list = AddPlaylist(_here.Path, "Domingo", new PlaylistItem { Type = PlaylistItemType.Media, MediaId = mine.Id });
        AddMedia(_copy.Path, Apart, "Fondos", "/Users/iglesia/Movies/cancion.mp4", MediaType.Video);

        LibraryMerge.Merge(_here.Path, _copy.Path, new RestoreSelection { MediaTabs = { "Fondos" } }, RestoreMode.Replace);

        // One media, the copy's, in the same place: the playlist still finds it.
        var media = Assert.Single(new MediaRepository(_here.Path).GetAll());
        Assert.Equal("/Users/iglesia/Movies/cancion.mp4", media.Path);
        Assert.Equal(media.Id, new PlaylistRepository(_here.Path).Get(list.Id)!.Items.Single().MediaId);
    }

    [Fact]
    public void A_theme_whose_background_has_the_same_name_on_the_other_system_is_the_same()
    {
        new ThemeRepository(_here.Path).Save(new SlideTheme
        {
            Name = "Cielo", Kind = ThemeKind.Song, BackgroundImagePath = @"C:\Users\Iglesia\Fondos\Cielo azul.jpg",
        });
        new ThemeRepository(_copy.Path).Save(new SlideTheme
        {
            Name = "Cielo", Kind = ThemeKind.Song, BackgroundImagePath = "/Users/iglesia/EcclesiaCast/medios/cielo AZUL.jpg",
        });

        var conflict = Assert.Single(LibraryMerge.FindConflicts(_here.Path, _copy.Path, new RestoreSelection { Themes = true }));

        Assert.True(conflict.Identical);
    }

    // ── With the files of a package ─────────────────────────────────────

    [Fact]
    public void A_merge_from_a_package_brings_only_the_files_it_needs_and_keeps_the_library_it_replaced()
    {
        // The copy, made on another computer.
        var other = new TempDatabase();
        try
        {
            var same = MakeFile("otra", "igual.jpg", 100);
            var different = MakeFile("otra", "cambiado.jpg", 300, seed: 7);
            var fresh = MakeFile("otra", "nuevo.mp4", 200);
            AddMedia(other.Path, "igual", "Fondos", same);
            AddMedia(other.Path, "cambiado", "Fondos", different);
            AddMedia(other.Path, "nuevo", "Anuncios", fresh, MediaType.Video);
            var package = Path.Combine(_root, "copia.ecbackup");
            LibraryPackage.Create(other.Path, package, LibraryPackage.ReferencedFiles(other.Path));
            File.Delete(same);
            File.Delete(different);
            File.Delete(fresh);

            // This computer has two of them by name: one equal, one not.
            var dbPath = Path.Combine(_root, "esta-pc", "ecclesiacast.db");
            Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
            using (var created = new AppDbContext(dbPath))
                Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.Migrate(created.Database);
            var mineSame = MakeFile("esta-pc-fotos", "igual.jpg", 100);
            var mineOld = MakeFile("esta-pc-fotos", "cambiado.jpg", 50);
            AddMedia(dbPath, "igual", "Fondos", mineSame);
            AddMedia(dbPath, "cambiado", "Fondos", mineOld);

            var source = Path.Combine(_root, "revisar.db");
            Assert.True(LibraryPackage.ExtractDatabase(package, source));
            LibraryMerge.BringUpToDate(source);

            var contents = LibraryMerge.Describe(source, LibraryPackage.FileCount(package));
            var selection = RestoreSelection.All(contents);
            var conflicts = LibraryMerge.FindConflicts(dbPath, source, selection, LibraryPackage.Files(package));

            Assert.Equal(2, conflicts.Count);
            var equal = conflicts.Single(c => c.Name == "igual");
            Assert.True(equal.Identical);
            Assert.NotNull(equal.CopyModified);
            Assert.NotNull(equal.CurrentModified);
            Assert.Equal(mineSame, equal.CurrentPreview);
            var changed = conflicts.Single(c => c.Name == "cambiado");
            Assert.False(changed.Identical);
            Assert.Equal(300, changed.CopySize);
            Assert.Equal(50, changed.CurrentSize);

            var previews = LibraryPackage.ExtractFiles(package, [changed.CopyPreviewOriginal!], Path.Combine(_root, "vistas"));
            Assert.True(File.Exists(previews[changed.CopyPreviewOriginal!]));

            var folder = Path.Combine(_root, "esta-pc", "medios");
            var result = LibraryMerge.StageMerge(package, source, dbPath, folder, selection, RestoreMode.Merge, conflicts);
            Assert.Equal(2, result.FilesPlaced);

            // The library itself is not touched until the next start.
            Assert.Equal(2, new MediaRepository(dbPath).GetAll().Count);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Assert.True(DatabaseBackup.ApplyPendingRestore(dbPath).Restored);
            Assert.True(File.Exists(DatabaseBackup.ReplacedLibraryPath(dbPath)));

            var media = new MediaRepository(dbPath).GetAll();
            Assert.Equal(["cambiado", "cambiado (copia)", "igual", "nuevo"], media.Select(m => m.Name).Order().ToList());
            Assert.Equal(mineOld, media.Single(m => m.Name == "cambiado").Path);
            Assert.Equal(Path.Combine(folder, "cambiado.jpg"), media.Single(m => m.Name == "cambiado (copia)").Path);
            Assert.Equal(Path.Combine(folder, "nuevo.mp4"), media.Single(m => m.Name == "nuevo").Path);
            Assert.All(media, m => Assert.True(File.Exists(m.Path)));
            Assert.False(File.Exists(Path.Combine(folder, "igual.jpg")));
        }
        finally
        {
            other.Dispose();
        }
    }
}
