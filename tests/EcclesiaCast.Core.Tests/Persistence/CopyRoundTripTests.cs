using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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
/// Revisión de la 28o: a library as a church has it (songs, sermons with their
/// design and verses, a Bible, themes with pictures, media of every kind,
/// logos, music, playlists, name plates, the countdown and other settings) goes
/// in a copy from Windows to a Mac and back, and comes back the same: every
/// row of every table, and every file with the same bytes. The Mac is played
/// here as another folder whose library writes its paths the Mac way
/// («/Users/…», accents apart). Always on throwaway folders.
/// </summary>
public sealed class CopyRoundTripTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"ecclesiacast-ida-y-vuelta-{Guid.NewGuid():N}");
    private readonly string _windowsDb;
    private readonly string _windowsFiles;

    /// <summary>Where the Mac keeps what a copy brings (as Composition puts it there).</summary>
    private const string MacFiles = "/Users/iglesia/Library/Application Support/EcclesiaCast/medios/";

    public CopyRoundTripTests()
    {
        _windowsDb = Library("windows");
        _windowsFiles = Path.Combine(_root, "windows-archivos");
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }

    private string Library(string name)
    {
        var folder = Path.Combine(_root, name);
        Directory.CreateDirectory(folder);
        var db = Path.Combine(folder, "ecclesiacast.db");
        using (var context = new AppDbContext(db))
            Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.Migrate(context.Database);
        return db;
    }

    private string File(string name, int size, byte seed)
    {
        Directory.CreateDirectory(_windowsFiles);
        var path = Path.Combine(_windowsFiles, name);
        System.IO.File.WriteAllBytes(path, Enumerable.Range(0, size).Select(i => (byte)((i * 7 + seed) % 251)).ToArray());
        return path;
    }

    /// <summary>A Windows library with a bit of everything.</summary>
    private void FillWindowsLibrary()
    {
        var db = _windowsDb;
        var fondo = new MediaRepository(db).Add(new MediaItem
        {
            Name = "Canción de fondo", Category = "Fondos", Type = MediaType.Image,
            Path = File("Canción de fondo.jpg", 3000, 1), ThumbnailPath = File("Canción de fondo-poster.png", 300, 2),
        });
        var video = new MediaRepository(db).Add(new MediaItem
        {
            Name = "Olas", Category = "Fondos", Type = MediaType.Video, Path = File("Olas.mp4", 9000, 3),
        });
        new MediaRepository(db).Add(new MediaItem
        {
            Name = "Anuncio de Año Nuevo", Category = "Anuncios", Type = MediaType.Image, Path = File("Año Nuevo.png", 2000, 4),
        });
        new MediaRepository(db).Add(new MediaItem
        {
            Name = "Prédica en YouTube", Category = "Anuncios", Type = MediaType.YouTube, Path = "https://www.youtube.com/watch?v=abc",
        });

        var song = new SongRepository(db).Save(new Song
        {
            Title = "Cuán grande es Él", Artist = "Tradicional", Copyright = "Dominio público",
            Sections =
            [
                new SongSection { Order = 0, Label = "Estrofa 1", Text = "Señor mi Dios\nal contemplar los cielos" },
                new SongSection { Order = 1, Label = "Coro", Text = "Mi corazón entona la canción" },
            ],
        });
        new SongRepository(db).SetBackground(song.Id, video.Id);
        var sermon = new SongRepository(db).Save(new Song
        {
            Title = "El buen pastor", IsSermon = true,
            Sections =
            [
                new SongSection
                {
                    Order = 0, Label = "Juan 10:11", Text = "Yo soy el buen pastor",
                    StyleJson = "{\"Boxes\":[{\"Text\":\"Juan 10:11\",\"X\":0.1,\"Y\":0.2}],\"Verses\":{\"Reference\":\"Juan 10:11\",\"SecondText\":\"I am the good shepherd\",\"Look\":1}}",
                },
                new SongSection { Order = 1, Label = "Punto 1", Text = "Él conoce a sus ovejas", StyleJson = "{\"Background\":\"#203040\"}" },
            ],
        });
        var own = new ThemeRepository(db).Save(new SlideTheme
        {
            Name = "Tema propio de «El buen pastor»", Kind = ThemeKind.Song, OwnerSongId = sermon.Id,
            TextColor = "#FFEEDD", BackgroundImagePath = File("Pastor.jpg", 1500, 5),
        });
        new SongRepository(db).SetTheme(sermon.Id, own.Id);
        new ThemeRepository(db).Save(new SlideTheme
        {
            Name = "Cielo de mañana", Kind = ThemeKind.Song, BackgroundImagePath = File("Cielo azul.jpg", 2500, 6),
        });
        new ThemeRepository(db).Save(new SlideTheme { Name = "Biblia clara", Kind = ThemeKind.Bible, TextColor = "#101010" });

        var bible = new BibleRepository(db).Import("Reina Valera", "RV", "es", new ParsedBible(
        [
            new ParsedBook(1, "Génesis", [new ParsedVerse(1, 1, "En el principio creó Dios"), new ParsedVerse(1, 2, "Y la tierra")]),
            new ParsedBook(43, "Juan", [new ParsedVerse(10, 11, "Yo soy el buen pastor")]),
        ]));

        new LogoRepository(db).Save(new Logo { Name = "Logo de la iglesia", Kind = LogoKind.Image, Path = File("Logo.png", 800, 7), FillMediaId = fondo.Id });
        new LogoRepository(db).Save(new Logo { Name = "Bienvenidos", Kind = LogoKind.Text, Text = "¡Bienvenidos!" });
        new AudioRepository(db).Add(new AudioTrack { Name = "Ofrenda", Path = File("Ofrenda instrumental.mp3", 4000, 8) });

        new PlaylistRepository(db).Save(new Playlist
        {
            Name = "Domingo",
            Items =
            [
                new PlaylistItem { Type = PlaylistItemType.Song, SongId = song.Id, Order = 0 },
                new PlaylistItem { Type = PlaylistItemType.Song, SongId = sermon.Id, Order = 1 },
                new PlaylistItem { Type = PlaylistItemType.BiblePassage, BibleVersionId = bible.Id, Order = 2 },
                new PlaylistItem { Type = PlaylistItemType.Media, MediaId = video.Id, Order = 3 },
            ],
        });

        var settings = new SqliteSettingsStore(db);
        settings.Set("nameplates.list", "[{\"Name\":\"Pastor Juan Pérez\",\"Role\":\"Pastor\"},{\"Name\":\"Ana Gómez\",\"Role\":\"Alabanza\"}]");
        settings.Set("nameplates.styles", "[{\"Name\":\"Barra\",\"Background\":\"#C02030\"}]");
        settings.Set("countdown.style", "{\"Look\":\"Clasico\",\"Color\":\"#FFFFFF\"}");
        settings.Set("countdown.endAction", "Background");
        settings.Set("countdown.endMedia", fondo.Id.ToString());
        settings.Set("ui.language", "es");
        SqliteConnection.ClearAllPools();
    }

    // ── Everything in a library, to compare ──────────────────────────────

    /// <summary>Tables and columns that hold a file's path (as LibraryPackage knows them).</summary>
    private static readonly HashSet<string> PathColumns =
        ["MediaItems.Path", "MediaItems.ThumbnailPath", "Logos.Path", "Logos.PosterPath", "AudioTracks.Path", "Themes.BackgroundImagePath"];

    /// <summary>
    /// Every row of every table as text. A file's path becomes its name (as
    /// people read it) and its bytes, or «falta»: the folder is the computer's.
    /// </summary>
    private static List<string> Everything(string db)
    {
        SqliteConnection.ClearAllPools();
        var lines = new List<string>();
        using var connection = new SqliteConnection($"Data Source={db};Mode=ReadOnly;Pooling=False");
        connection.Open();

        var tables = new List<string>();
        using (var list = connection.CreateCommand())
        {
            list.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' AND name <> '__EFMigrationsHistory' ORDER BY name";
            using var reader = list.ExecuteReader();
            while (reader.Read())
                tables.Add(reader.GetString(0));
        }

        foreach (var table in tables)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"SELECT * FROM \"{table}\" ORDER BY 1";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var cells = new List<string>();
                for (var i = 0; i < reader.FieldCount; i++)
                {
                    var column = reader.GetName(i);
                    var value = reader.IsDBNull(i) ? "∅" : Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture)!;
                    if (PathColumns.Contains($"{table}.{column}") && Core.IO.PortablePath.IsFullPath(value))
                        value = FileText(value);
                    cells.Add($"{column}={value}");
                }

                lines.Add($"{table}: {string.Join(" | ", cells)}");
            }
        }

        return lines;
    }

    private static string FileText(string path)
    {
        var name = Core.IO.PortablePath.Composed(LibraryPackage.RememberedName(path));
        if (!Path.IsPathFullyQualified(path) || !System.IO.File.Exists(path))
            return $"[archivo «{name}», falta]";
        var hash = Convert.ToHexString(SHA256.HashData(System.IO.File.ReadAllBytes(path)))[..16];
        return $"[archivo «{name}» {hash}]";
    }

    private static string Snapshot(string db)
    {
        var copy = db + ".antes";
        SqliteConnection.ClearAllPools();
        System.IO.File.Copy(db, copy, overwrite: true);
        return copy;
    }

    // ── The trip ─────────────────────────────────────────────────────────

    /// <summary>
    /// The copy as the Mac writes it after restoring the Windows one: its
    /// library says «/Users/…/medios/Canción de fondo.jpg» with the accent
    /// apart (the Mac's disk), and the zip carries the files. Made by hand:
    /// these tests run on Windows. <paramref name="leaveOut"/> are not carried.
    /// </summary>
    private string CopyMadeOnTheMac(string macDb, params string[] leaveOut)
    {
        SqliteConnection.ClearAllPools();
        var library = Path.Combine(_root, "mac-biblioteca.db");
        System.IO.File.Copy(macDb, library, overwrite: true);

        var carried = new List<(string Original, string Here)>();
        using (var connection = new SqliteConnection($"Data Source={library};Pooling=False"))
        {
            connection.Open();
            foreach (var column in PathColumns)
            {
                var (table, field) = (column.Split('.')[0], column.Split('.')[1]);
                var rows = new List<(long Id, string Path)>();
                using (var read = connection.CreateCommand())
                {
                    read.CommandText = $"SELECT Id, \"{field}\" FROM \"{table}\" WHERE \"{field}\" IS NOT NULL";
                    using var reader = read.ExecuteReader();
                    while (reader.Read())
                        rows.Add((reader.GetInt64(0), reader.GetString(1)));
                }

                foreach (var (id, path) in rows.Where(row => Core.IO.PortablePath.IsFullPath(row.Path)))
                {
                    var macPath = MacFiles + LibraryPackage.RememberedName(path).Normalize(NormalizationForm.FormD);
                    using var write = connection.CreateCommand();
                    write.CommandText = $"UPDATE \"{table}\" SET \"{field}\" = $p WHERE Id = $id";
                    write.Parameters.AddWithValue("$p", macPath);
                    write.Parameters.AddWithValue("$id", id);
                    write.ExecuteNonQuery();
                    if (!leaveOut.Contains(LibraryPackage.RememberedName(path)) && carried.All(file => file.Original != macPath))
                        carried.Add((macPath, path));
                }
            }
        }

        SqliteConnection.ClearAllPools();
        var package = Path.Combine(_root, $"de-la-mac-{leaveOut.Length}.ecbackup");
        using var zip = ZipFile.Open(package, ZipArchiveMode.Create);
        zip.CreateEntryFromFile(library, "biblioteca.db");
        var index = carried.Select((file, i) =>
        {
            var entry = $"archivos/{i + 1:0000}-{LibraryPackage.RememberedName(file.Original)}";
            zip.CreateEntryFromFile(file.Here, entry, CompressionLevel.NoCompression);
            return new
            {
                file.Original, Entrada = entry, Bytes = new FileInfo(file.Here).Length,
                Miniatura = file.Original.EndsWith("-poster.png", StringComparison.Ordinal),
            };
        }).ToList();
        using (var stream = zip.CreateEntry("archivos.json").Open())
            JsonSerializer.Serialize(stream, new { Formato = 1, Archivos = index });
        return package;
    }

    /// <summary>A whole restore, as the program does it: left waiting, swapped in on the next start.</summary>
    private static void RestoreWhole(string package, string db)
    {
        LibraryPackage.StageRestore(package, db, LibraryPackage.RestoredFilesFolder(db));
        SqliteConnection.ClearAllPools();
        Assert.True(DatabaseBackup.ApplyPendingRestore(db).Restored);
    }

    /// <summary>The Windows library, saved with all its files, restored on «the Mac» (another computer).</summary>
    private string OnTheMac()
    {
        FillWindowsLibrary();
        var package = Path.Combine(_root, "de-windows.ecbackup");
        LibraryPackage.Create(_windowsDb, package, LibraryPackage.ReferencedFiles(_windowsDb));

        // The other computer has none of Windows' files.
        var away = _windowsFiles + "-lejos";
        Directory.Move(_windowsFiles, away);
        var mac = Library("mac");
        RestoreWhole(package, mac);
        Directory.Move(away, _windowsFiles);
        return mac;
    }

    [Fact]
    public void A_whole_library_goes_to_a_mac_and_back_and_is_the_same()
    {
        var mac = OnTheMac();
        var windows = Everything(_windowsDb);
        // It is all there to compare: every kind, every file with its bytes.
        foreach (var table in new[] { "Songs", "SongSections", "Themes", "MediaItems", "Logos", "AudioTracks", "BibleVerses", "PlaylistItems", "Settings" })
            Assert.Contains(windows, line => line.StartsWith(table + ":", StringComparison.Ordinal));
        Assert.Contains(windows, line => line.Contains("I am the good shepherd", StringComparison.Ordinal));
        Assert.Contains(windows, line => line.Contains("Pastor Juan Pérez", StringComparison.Ordinal));
        Assert.Equal(8, windows.Sum(line => line.Split("[archivo «").Length - 1));
        Assert.DoesNotContain(windows, line => line.Contains(", falta]", StringComparison.Ordinal));
        Assert.Equal(windows, Everything(mac));
        Assert.Empty(LibraryPackage.MissingFiles(mac));

        var back = Library("de-vuelta");
        RestoreWhole(CopyMadeOnTheMac(mac), back);

        Assert.Equal(windows, Everything(back));
        Assert.Empty(LibraryPackage.MissingFiles(back));
        // All in one folder of its own: nothing points at the Mac any more.
        var medios = LibraryPackage.RestoredFilesFolder(back);
        Assert.All(new MediaRepository(back).GetAll().Where(item => item.Type is MediaType.Image or MediaType.Video),
            item => Assert.Equal(medios, Path.GetDirectoryName(item.Path)));
    }

    [Fact]
    public void A_copy_of_the_mac_added_to_the_windows_library_it_came_from_brings_nothing_again()
    {
        var mac = OnTheMac();
        var before = Everything(_windowsDb);
        var copy = CopyMadeOnTheMac(mac);

        // Everything but the playlists, which have no «ya está» (they come as «(copia)»).
        var source = Path.Combine(_root, "revisar.db");
        Assert.True(LibraryPackage.ExtractDatabase(copy, source));
        var selection = RestoreSelection.All(LibraryMerge.Describe(source));
        selection.Playlists = false;
        var conflicts = LibraryMerge.FindConflicts(_windowsDb, source, selection, LibraryPackage.Files(copy));
        Assert.All(conflicts, conflict => Assert.True(conflict.Identical, $"{conflict.KindName}: {conflict.Name}"));

        var result = LibraryMerge.StageMerge(copy, source, _windowsDb, LibraryPackage.RestoredFilesFolder(_windowsDb),
            selection, RestoreMode.Merge, conflicts);
        SqliteConnection.ClearAllPools();
        Assert.True(DatabaseBackup.ApplyPendingRestore(_windowsDb).Restored);

        Assert.Equal(0, result.Added);
        Assert.Equal(0, result.FilesPlaced);
        Assert.Equal(before, Everything(_windowsDb));
        Assert.False(Directory.Exists(LibraryPackage.RestoredFilesFolder(_windowsDb)));
    }

    [Fact]
    public void What_the_mac_left_out_is_missing_on_windows_and_found_by_its_name()
    {
        var mac = OnTheMac();
        var windows = Everything(_windowsDb);

        var back = Library("de-vuelta");
        RestoreWhole(CopyMadeOnTheMac(mac, "Olas.mp4", "Ofrenda instrumental.mp3"), back);

        // A Mac path is a file missing here, never «C:\Users\…» of this Windows.
        var missing = LibraryPackage.MissingFiles(back);
        Assert.Equal(2, missing.Count);
        Assert.All(missing, path => Assert.StartsWith(MacFiles, path));

        // «Buscar archivos que faltan…» in a pendrive where Windows wrote the names its own way.
        var pendrive = Path.Combine(_root, "pendrive", "música y videos");
        Directory.CreateDirectory(pendrive);
        System.IO.File.Copy(Path.Combine(_windowsFiles, "Olas.mp4"), Path.Combine(pendrive, "OLAS.mp4"));
        System.IO.File.Copy(Path.Combine(_windowsFiles, "Ofrenda instrumental.mp3"), Path.Combine(pendrive, "Ofrenda instrumental.mp3"));

        Assert.Equal(new RelinkResult(2, 0), LibraryPackage.Relink(back, Path.Combine(_root, "pendrive")));
        Assert.Empty(LibraryPackage.MissingFiles(back));
        Assert.Equal(windows.Select(Composed), Everything(back).Select(Composed));
    }

    /// <summary>«OLAS.mp4» found for «Olas.mp4»: the same file, by a name written in other letters.</summary>
    private static string Composed(string line) => line.ToUpperInvariant();
}
