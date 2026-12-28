using System.Text;
using EcclesiaCast.Core.Audio;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Logos;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Playlists;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Data.Persistence;
using Microsoft.Data.Sqlite;

namespace EcclesiaCast.Core.Tests.Persistence;

/// <summary>
/// Revisión de la 28o. The 28o changed how adding a copy compares names, so
/// that «Canción» written on a Mac (the «o» and its accent apart) is the
/// «Canción» written on Windows. A library written on Windows (its accents
/// always together) has to come out exactly as before: every case here runs
/// against the rules as they were before the 28o, written in this file —
/// SQLite's NOCASE for the names looked up in SQL, and «Trim().ToUpperInvariant()»
/// for what is asked about as «ya está». Always on throwaway libraries.
/// </summary>
public sealed class NamesAsBeforeTests : IDisposable
{
    private readonly TempDatabase _here = new();
    private readonly TempDatabase _copy = new();
    private readonly SqliteConnection _sqlite = new("Data Source=:memory:");

    public NamesAsBeforeTests() => _sqlite.Open();

    public void Dispose()
    {
        _sqlite.Dispose();
        _here.Dispose();
        _copy.Dispose();
    }

    // ── The rules before the 28o ─────────────────────────────────────────

    /// <summary>How SQL compared two names before: NOCASE (only A–Z fold). Its sign, for the order too.</summary>
    private int SqlBefore(string a, string b)
    {
        using var command = _sqlite.CreateCommand();
        command.CommandText = "SELECT CASE WHEN $a = $b COLLATE NOCASE THEN 0 WHEN $a < $b COLLATE NOCASE THEN -1 ELSE 1 END";
        command.Parameters.AddWithValue("$a", a);
        command.Parameters.AddWithValue("$b", b);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    /// <summary>What was a «ya está» before (LibraryMerge.Key until 06a75d4).</summary>
    private static string KeyBefore(string name) => name.Trim().ToUpperInvariant();

    /// <summary>Names as Windows writes them, two by two: equal, by case, by accents, by spaces, different.</summary>
    public static TheoryData<string, string> WindowsPairs => new()
    {
        { "Cuán grande es Él", "Cuán grande es Él" },
        { "Cuán grande es Él", "cuán grande es él" },
        { "Cuán grande es Él", "CUÁN GRANDE ES ÉL" },
        { "Cuán grande es Él", "Cuan grande es El" },
        { "Canción", "Cancion" },
        { "Señor", "SEÑOR" },
        { "Señor", "Senor" },
        { "Ñandú", "ñandú" },
        { "Pingüino", "Pinguino" },
        { "Sublime gracia", " Sublime gracia " },
        { "Sublime gracia", "Sublime  gracia" },
        { "Sublime gracia", "Sublime\tgracia" },
        { "Sublime gracia", "sublime GRACIA" },
        { "Straße", "STRASSE" },
        { "ﬁn", "fin" },
        { "Aleluya 1", "Aleluya 2" },
        { "Fondos", "fondos" },
        { "Anuncios", "Anuncios " },
    };

    [Theory]
    [MemberData(nameof(WindowsPairs))]
    public void A_name_written_on_windows_compares_as_before(string a, string b)
    {
        Assert.Equal(SqlBefore(a, b) == 0, LibraryMerge.CompareNames(a, b) == 0);
        Assert.Equal(KeyBefore(a) == KeyBefore(b), LibraryMerge.Key(a) == LibraryMerge.Key(b));
        Assert.Equal(KeyBefore(a), LibraryMerge.Key(a));
    }

    /// <summary>
    /// Thousands of names a Windows keyboard writes (upper and lower case,
    /// accents, «ñ», «ü», spaces, numbers, signs and even a lone accent),
    /// always with their accents together: the new comparison says the same as
    /// NOCASE, equal or not and in which order, and the «ya está» key is the old one.
    /// </summary>
    [Fact]
    public void Thousands_of_names_written_on_windows_compare_as_before()
    {
        const string letters = "aAbBcCeEnNoOsSzZáÁéÉíÍóÓúÚñÑüÜçÇ  -.,¿?¡!'0123456789\u0301\u0308ßæ";
        var random = new Random(28);

        string Name()
        {
            var text = new string(Enumerable.Range(0, random.Next(0, 9)).Select(_ => letters[random.Next(letters.Length)]).ToArray());
            return text.Normalize(NormalizationForm.FormC);
        }

        for (var i = 0; i < 20_000; i++)
        {
            var a = Name();
            // Half the time a near twin: the same name with one letter in another case.
            var b = random.Next(2) == 0 ? Name() : Twin(a, random);
            Assert.True(a.IsNormalized(NormalizationForm.FormC));
            Assert.True(b.IsNormalized(NormalizationForm.FormC));

            Assert.Equal(SqlBefore(a, b), Math.Sign(LibraryMerge.CompareNames(a, b)));
            Assert.Equal(KeyBefore(a), LibraryMerge.Key(a));
        }
    }

    private static string Twin(string name, Random random)
    {
        if (name.Length == 0)
            return name;
        var chars = name.ToCharArray();
        var at = random.Next(chars.Length);
        chars[at] = char.IsUpper(chars[at]) ? char.ToLowerInvariant(chars[at]) : char.ToUpperInvariant(chars[at]);
        return new string(chars).Normalize(NormalizationForm.FormC);
    }

    // ── The same, through a whole merge ──────────────────────────────────

    private static Song AddSong(string db, string title, string lyrics) =>
        new SongRepository(db).Save(new Song
        {
            Title = title,
            Sections = [new SongSection { Order = 0, Label = "Estrofa 1", Text = lyrics }],
        });

    private static IReadOnlyList<Song> Songs(string db) => new SongRepository(db).Search();

    private static string Lyrics(string db, int id) => new SongRepository(db).Get(id)!.Sections.Single().Text;

    /// <summary>
    /// A song here and one in the copy, named a and b: what is asked about,
    /// what each ends up called and the lyrics of each are what they were
    /// before the 28o. Nothing here is ever stepped on.
    /// </summary>
    [Theory]
    [MemberData(nameof(WindowsPairs))]
    public void Adding_a_copy_with_windows_names_ends_as_before_and_steps_on_nothing(string a, string b)
    {
        var mine = AddSong(_here.Path, a, "letra de acá");
        AddSong(_copy.Path, b, "letra de la copia");
        var songs = new RestoreSelection { Songs = true };

        var conflicts = LibraryMerge.FindConflicts(_here.Path, _copy.Path, songs);
        var askedBefore = KeyBefore(a) == KeyBefore(b);
        Assert.Equal(askedBefore ? 1 : 0, conflicts.Count);

        // As the window suggests: different lyrics come as a copy.
        LibraryMerge.Merge(_here.Path, _copy.Path, songs, RestoreMode.Merge, conflicts);

        var after = Songs(_here.Path);
        Assert.Equal(2, after.Count);
        Assert.Equal("letra de acá", Lyrics(_here.Path, mine.Id));
        Assert.Equal(a, after.Single(song => song.Id == mine.Id).Title);
        var theirs = after.Single(song => song.Id != mine.Id);
        Assert.Equal("letra de la copia", Lyrics(_here.Path, theirs.Id));
        // «(copia)» when asked about, and then the copy's taken name looked up with NOCASE.
        var expected = askedBefore
            ? LibraryMerge.UniqueName(b, candidate => SqlBefore(a, candidate) == 0)
            : b;
        Assert.Equal(expected, theirs.Title);
    }

    /// <summary>
    /// Songs not chosen: the copy's playlist finds the song here by its name
    /// (NOCASE before), and the playlist itself gets «(copia)» when its name
    /// is taken.
    /// </summary>
    [Theory]
    [MemberData(nameof(WindowsPairs))]
    public void A_playlist_of_the_copy_finds_by_name_what_it_found_before(string a, string b)
    {
        var mine = AddSong(_here.Path, a, "letra de acá");
        var myList = new PlaylistRepository(_here.Path).Save(new Playlist { Name = a });
        var theirs = AddSong(_copy.Path, b, "letra de la copia");
        new PlaylistRepository(_copy.Path).Save(new Playlist
        {
            Name = b,
            Items = [new PlaylistItem { Type = PlaylistItemType.Song, SongId = theirs.Id, Order = 0 }],
        });

        LibraryMerge.Merge(_here.Path, _copy.Path, new RestoreSelection { Playlists = true });

        var sameBefore = SqlBefore(a, b) == 0;
        var lists = new PlaylistRepository(_here.Path).GetAll();
        Assert.Equal(2, lists.Count);
        Assert.Equal(a, lists.Single(list => list.Id == myList.Id).Name);
        var brought = new PlaylistRepository(_here.Path).Get(lists.Single(list => list.Id != myList.Id).Id)!;
        Assert.Equal(sameBefore ? LibraryMerge.UniqueName(b, candidate => SqlBefore(a, candidate) == 0) : b, brought.Name);
        if (sameBefore)
            Assert.Equal(mine.Id, Assert.Single(brought.Items).SongId);
        else
            Assert.Empty(brought.Items);
        // The songs were not chosen: only the one here.
        Assert.Equal([mine.Id], Songs(_here.Path).Select(song => song.Id));
    }

    // ── Names that are the same only because of how the accents were written ──

    private static readonly string CancionMac = "Canción".Normalize(NormalizationForm.FormD);

    /// <summary>
    /// The one case the 28o joins on purpose: the same letters, the accent
    /// written apart. It is asked about (as «Canción» and «CANCIÓN» always
    /// were), the suggestion keeps both, and even «Reemplazar» puts over
    /// only the one the operator chose.
    /// </summary>
    [Fact]
    public void Two_songs_whose_names_differ_only_in_how_the_accent_is_written_both_stay()
    {
        var mine = AddSong(_here.Path, "Canción", "letra de acá");
        AddSong(_copy.Path, CancionMac, "letra de la Mac");
        var songs = new RestoreSelection { Songs = true };

        var conflict = Assert.Single(LibraryMerge.FindConflicts(_here.Path, _copy.Path, songs));
        Assert.Equal(ConflictAction.Copy, conflict.Action);
        LibraryMerge.Merge(_here.Path, _copy.Path, songs, RestoreMode.Merge, [conflict]);

        Assert.Equal(2, Songs(_here.Path).Count);
        Assert.Equal("letra de acá", Lyrics(_here.Path, mine.Id));
        Assert.Contains(Songs(_here.Path), song => Lyrics(_here.Path, song.Id) == "letra de la Mac");
    }

    [Fact]
    public void Two_songs_of_the_copy_with_the_same_name_written_two_ways_never_step_on_each_other()
    {
        var mine = AddSong(_here.Path, "Canción", "letra de acá");
        AddSong(_copy.Path, "Canción", "la de Windows");
        AddSong(_copy.Path, CancionMac, "la de la Mac");
        var songs = new RestoreSelection { Songs = true };

        var conflicts = LibraryMerge.FindConflicts(_here.Path, _copy.Path, songs);
        Assert.Equal(2, conflicts.Count);
        foreach (var conflict in conflicts)
            conflict.Action = ConflictAction.Replace;
        LibraryMerge.Merge(_here.Path, _copy.Path, songs, RestoreMode.Merge, conflicts);

        // One puts the one here over; the other cannot put the same one over and comes as a copy.
        var after = Songs(_here.Path).Select(song => Lyrics(_here.Path, song.Id)).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(["la de Windows", "la de la Mac"], after);
        Assert.Equal("la de Windows", Lyrics(_here.Path, mine.Id));
    }

    // ── The same copy added twice ────────────────────────────────────────

    /// <summary>
    /// A copy of the other system with every kind (and Mac names) added twice: the second
    /// time everything is «igual» and nothing comes again. Playlists have no
    /// «ya está» in WPF either: they come again as «(copia)».
    /// </summary>
    [Fact]
    public void Adding_the_same_copy_twice_brings_nothing_again_but_its_playlists()
    {
        // The files are on the other computer: here they are nobody's.
        string There(string path) => OperatingSystem.IsWindows() ? path : @"C:" + path.Replace('/', '\\');
        var song = AddSong(_copy.Path, CancionMac + " del alba", "letra");
        AddSong(_copy.Path, "Cuán grande es Él", "Señor mi Dios");
        new SongRepository(_copy.Path).Save(new Song
        {
            Title = "El buen pastor", IsSermon = true,
            Sections = [new SongSection { Order = 0, Label = "Juan 10", Text = "Yo soy el buen pastor" }],
        });
        new BibleRepository(_copy.Path).Import("Reina Valera", "RV", "es", new ParsedBible(
            [new ParsedBook(1, "Génesis", [new ParsedVerse(1, 1, "En el principio")])]));
        new ThemeRepository(_copy.Path).Save(new SlideTheme
        {
            Name = "Cielo " + CancionMac, Kind = ThemeKind.Song, BackgroundImagePath = There("/Users/iglesia/Pictures/cielo.jpg"),
        });
        new MediaRepository(_copy.Path).Add(new MediaItem
        {
            Name = CancionMac, Category = "Fondos", Path = There("/Users/iglesia/Movies/" + CancionMac + ".mp4"), Type = MediaType.Video,
        });
        new LogoRepository(_copy.Path).Save(new Logo { Name = "Logo " + CancionMac, Kind = LogoKind.Image, Path = There("/Users/iglesia/logo.png") });
        new AudioRepository(_copy.Path).Add(new AudioTrack { Name = "Ofrenda " + CancionMac, Path = There("/Volumes/Pendrive/ofrenda.mp3") });
        new PlaylistRepository(_copy.Path).Save(new Playlist
        {
            Name = "Domingo",
            Items = [new PlaylistItem { Type = PlaylistItemType.Song, SongId = song.Id, Order = 0 }],
        });

        var everything = RestoreSelection.All(LibraryMerge.Describe(_copy.Path));
        LibraryMerge.Merge(_here.Path, _copy.Path, everything);
        var once = LibraryMerge.Describe(_here.Path);

        var second = LibraryMerge.FindConflicts(_here.Path, _copy.Path, everything);
        Assert.Equal(8, second.Count);
        Assert.All(second, conflict => Assert.True(conflict.Identical, conflict.Name));
        LibraryMerge.Merge(_here.Path, _copy.Path, everything, RestoreMode.Merge, second);
        var twice = LibraryMerge.Describe(_here.Path);

        Assert.Equal(once.Songs, twice.Songs);
        Assert.Equal(once.Sermons, twice.Sermons);
        Assert.Equal(once.Bibles, twice.Bibles);
        Assert.Equal(once.Themes, twice.Themes);
        Assert.Equal(once.MediaItems, twice.MediaItems);
        Assert.Equal(once.MediaTabs, twice.MediaTabs);
        Assert.Equal(once.Playlists + 1, twice.Playlists);
        Assert.Contains(new PlaylistRepository(_here.Path).GetAll(), list => list.Name == "Domingo (copia)");
    }
}
