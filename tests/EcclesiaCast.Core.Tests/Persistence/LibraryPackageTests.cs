using System.IO.Compression;
using System.Text.Json;
using EcclesiaCast.Core.Audio;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.Core.Tests.Persistence;

/// <summary>
/// The «.ecbackup» that carries the files along with the library, so a copy
/// restored on another computer shows its pictures and videos. Always on
/// throwaway folders, never the real library.
/// </summary>
public class LibraryPackageTests : IDisposable
{
    private readonly TempDatabase _database = new();
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"ecclesiacast-package-test-{Guid.NewGuid():N}");

    public LibraryPackageTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        _database.Dispose();
        foreach (var leftover in new[] { DatabaseBackup.PendingPath(TargetDb) })
            try { File.Delete(leftover); } catch (IOException) { }
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }

    [Theory]
    [InlineData("foto.jpg", "foto.jpg")]
    [InlineData("..", "archivo")]
    [InlineData(".", "archivo")]
    [InlineData("", "archivo")]
    [InlineData("a/b.png", "a_b.png")]
    [InlineData(@"a\b.mp4", "a_b.mp4")]
    public void A_file_name_from_a_copy_is_only_trusted_as_a_plain_name(string name, string expected) =>
        Assert.Equal(expected, LibraryPackage.SafeFileName(name));

    private string TargetDb => Path.Combine(_root, "otra-pc", "ecclesiacast.db");

    private string MakeFile(string folder, string name, int size)
    {
        var dir = Path.Combine(_root, folder);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, name);
        File.WriteAllBytes(path, Enumerable.Range(0, size).Select(i => (byte)(i % 251)).ToArray());
        return path;
    }

    private MediaItem AddMedia(string path, string category, MediaType type = MediaType.Image, string? thumbnail = null) =>
        new MediaRepository(_database.Path).Add(new MediaItem
        {
            Name = Path.GetFileNameWithoutExtension(LibraryPackage.RememberedName(path)),
            Path = path,
            Type = type,
            Category = category,
            ThumbnailPath = thumbnail,
        });

    private static IReadOnlyList<MediaItem> MediaIn(string dbPath) => new MediaRepository(dbPath).GetAll();

    [Fact]
    public void The_pictures_of_the_slides_travel_in_the_package_and_come_back()
    {
        var source = Path.Combine(_root, "esta-pc", "ecclesiacast.db");
        Directory.CreateDirectory(Path.GetDirectoryName(source)!);
        File.Copy(_database.Path, source);
        var name = new string('a', 32) + ".png";
        var picture = MakeFile("esta-pc/imagenes", name, 40);
        var package = Path.Combine(_root, "copia.ecbackup");

        LibraryPackage.Create(source, package, []);
        File.Delete(picture);
        Directory.CreateDirectory(Path.GetDirectoryName(TargetDb)!);
        LibraryPackage.StageRestore(package, TargetDb, Path.Combine(_root, "otra-pc", "medios"));

        var restored = Path.Combine(_root, "otra-pc", "imagenes", name);
        Assert.Equal(40, new FileInfo(restored).Length);
    }

    [Fact]
    public void The_files_of_the_library_are_listed_by_tab_with_their_size()
    {
        var fondo = MakeFile("imagenes", "fondo.jpg", 100);
        var anuncio = MakeFile("videos", "anuncio.mp4", 300);
        var cancion = MakeFile("musica", "ofrenda.mp3", 50);
        AddMedia(fondo, "Fondos");
        AddMedia(anuncio, "Anuncios", MediaType.Video);
        AddMedia("https://www.youtube.com/watch?v=abc", "Fondos", MediaType.YouTube);
        new AudioRepository(_database.Path).Add(new AudioTrack { Name = "ofrenda", Path = cancion });

        var files = LibraryPackage.ReferencedFiles(_database.Path);

        Assert.Equal(3, files.Count);
        Assert.Contains(files, f => f.Path == fondo && f.Group == "Fondos" && f.Size == 100);
        Assert.Contains(files, f => f.Path == anuncio && f.Group == "Anuncios" && f.Size == 300);
        Assert.Contains(files, f => f.Path == cancion && f.Group == LibraryPackage.MusicGroup);
    }

    [Fact]
    public void A_file_that_is_not_on_this_computer_is_not_offered_but_counted_as_missing()
    {
        AddMedia(Path.Combine(_root, "no-esta", "perdido.jpg"), "Fondos");

        Assert.Empty(LibraryPackage.ReferencedFiles(_database.Path));
        Assert.Single(LibraryPackage.MissingFiles(_database.Path));
    }

    [Fact]
    public void A_package_opens_on_another_computer_with_its_files_in_one_folder_of_ours()
    {
        var fondo = MakeFile("imagenes", "fondo.jpg", 100);
        var poster = MakeFile("miniaturas", "fondo-poster.png", 10);
        var video = MakeFile("videos", "anuncio.mp4", 300);
        AddMedia(fondo, "Fondos", thumbnail: poster);
        AddMedia(video, "Anuncios", MediaType.Video);

        var package = Path.Combine(_root, "copia.ecbackup");
        var result = LibraryPackage.Create(_database.Path, package, LibraryPackage.ReferencedFiles(_database.Path));

        Assert.Equal(2, result.FilesIncluded);
        Assert.True(LibraryPackage.IsPackage(package));
        Assert.Equal(2, LibraryPackage.FileCount(package));

        // The other computer has none of these files.
        File.Delete(fondo);
        File.Delete(poster);
        File.Delete(video);

        var folder = Path.Combine(_root, "otra-pc", "medios");
        Directory.CreateDirectory(Path.GetDirectoryName(TargetDb)!);
        var placed = LibraryPackage.StageRestore(package, TargetDb, folder);
        Assert.Equal(3, placed);

        DatabaseBackup.ApplyPendingRestore(TargetDb);
        var media = MediaIn(TargetDb);

        Assert.All(media, m => Assert.Equal(folder, Path.GetDirectoryName(m.Path)));
        Assert.All(media, m => Assert.True(File.Exists(m.Path)));
        Assert.Equal(Path.Combine(folder, "fondo-poster.png"), media.Single(m => m.Name == "fondo").ThumbnailPath);
        Assert.Empty(Directory.GetDirectories(folder));
    }

    [Fact]
    public void Only_the_chosen_tabs_travel_and_the_rest_keep_their_old_path()
    {
        var fondo = MakeFile("imagenes", "fondo.jpg", 100);
        var anuncio = MakeFile("videos", "anuncio.mp4", 300);
        AddMedia(fondo, "Fondos");
        AddMedia(anuncio, "Anuncios", MediaType.Video);

        var package = Path.Combine(_root, "copia.ecbackup");
        var chosen = LibraryPackage.ReferencedFiles(_database.Path).Where(f => f.Group == "Fondos").ToList();
        LibraryPackage.Create(_database.Path, package, chosen);

        Assert.Equal(1, LibraryPackage.FileCount(package));

        File.Delete(fondo);
        var folder = Path.Combine(_root, "otra-pc", "medios");
        Directory.CreateDirectory(Path.GetDirectoryName(TargetDb)!);
        LibraryPackage.StageRestore(package, TargetDb, folder);
        DatabaseBackup.ApplyPendingRestore(TargetDb);

        var media = MediaIn(TargetDb);
        Assert.Equal(Path.Combine(folder, "fondo.jpg"), media.Single(m => m.Name == "fondo").Path);
        Assert.Equal(anuncio, media.Single(m => m.Name == "anuncio").Path);
    }

    [Fact]
    public void Restoring_on_the_same_computer_leaves_the_files_where_they_are()
    {
        var fondo = MakeFile("imagenes", "fondo.jpg", 100);
        AddMedia(fondo, "Fondos");

        var package = Path.Combine(_root, "copia.ecbackup");
        LibraryPackage.Create(_database.Path, package, LibraryPackage.ReferencedFiles(_database.Path));

        var folder = Path.Combine(_root, "otra-pc", "medios");
        Directory.CreateDirectory(Path.GetDirectoryName(TargetDb)!);
        Assert.Equal(0, LibraryPackage.StageRestore(package, TargetDb, folder));
        DatabaseBackup.ApplyPendingRestore(TargetDb);

        Assert.Equal(fondo, MediaIn(TargetDb).Single().Path);
        Assert.False(Directory.Exists(folder));
    }

    [Fact]
    public void Two_files_with_the_same_name_do_not_overwrite_each_other()
    {
        var uno = MakeFile("iglesia", "fondo.jpg", 100);
        var otro = MakeFile("jovenes", "fondo.jpg", 200);
        AddMedia(uno, "Fondos");
        AddMedia(otro, "Jóvenes");

        var package = Path.Combine(_root, "copia.ecbackup");
        LibraryPackage.Create(_database.Path, package, LibraryPackage.ReferencedFiles(_database.Path));
        File.Delete(uno);
        File.Delete(otro);

        var folder = Path.Combine(_root, "otra-pc", "medios");
        Directory.CreateDirectory(Path.GetDirectoryName(TargetDb)!);
        LibraryPackage.StageRestore(package, TargetDb, folder);
        DatabaseBackup.ApplyPendingRestore(TargetDb);

        var media = MediaIn(TargetDb);
        Assert.Equal(100, new FileInfo(media.Single(m => m.Category == "Fondos").Path).Length);
        Assert.Equal(200, new FileInfo(media.Single(m => m.Category == "Jóvenes").Path).Length);
    }

    [Fact]
    public void A_cancelled_restore_leaves_nothing_behind()
    {
        AddMedia(MakeFile("videos", "grande.mp4", 3 * 1024 * 1024), "Fondos", MediaType.Video);
        var package = Path.Combine(_root, "copia.ecbackup");
        LibraryPackage.Create(_database.Path, package, LibraryPackage.ReferencedFiles(_database.Path));
        File.Delete(Path.Combine(_root, "videos", "grande.mp4"));

        var folder = Path.Combine(_root, "otra-pc", "medios");
        Directory.CreateDirectory(Path.GetDirectoryName(TargetDb)!);
        using var cancel = new CancellationTokenSource();
        var progress = new SyncProgress(_ => cancel.Cancel());

        Assert.ThrowsAny<OperationCanceledException>(() =>
            LibraryPackage.StageRestore(package, TargetDb, folder, progress, cancel.Token));

        Assert.False(File.Exists(DatabaseBackup.PendingPath(TargetDb)));
        Assert.Empty(Directory.GetFiles(folder));
    }

    [Fact]
    public void An_old_copy_is_still_a_bare_database_and_not_a_package()
    {
        var old = Path.Combine(_root, "vieja.ecbackup");
        DatabaseBackup.Create(_database.Path, old);

        Assert.False(LibraryPackage.IsPackage(old));
        Assert.NotNull(DatabaseBackup.Inspect(old));
    }

    [Fact]
    public void Missing_files_are_found_by_name_in_a_folder_and_its_subfolders()
    {
        AddMedia(@"C:\Users\Otra\Imágenes\fondo.jpg", "Fondos");
        AddMedia(@"C:\Users\Otra\Videos\nada.mp4", "Fondos", MediaType.Video);
        var moved = MakeFile(Path.Combine("pendrive", "fotos"), "fondo.jpg", 100);

        var result = LibraryPackage.Relink(_database.Path, Path.Combine(_root, "pendrive"));

        Assert.Equal(new RelinkResult(1, 1), result);
        Assert.Equal(moved, MediaIn(_database.Path).Single(m => m.Name == "fondo").Path);
        Assert.Single(LibraryPackage.MissingFiles(_database.Path));
    }

    [Theory]
    [InlineData(@"C:\Users\Iglesia\Pictures\fondo.jpg")]
    [InlineData(@"C:/Users/Iglesia/Pictures/fondo.jpg")]
    [InlineData(@"\\SERVIDOR\Fotos\fondo.jpg")]
    [InlineData("/Users/iglesia/Pictures/fondo.jpg")]
    [InlineData("C:fondo.jpg")]
    [InlineData("fondo.jpg")]
    public void The_name_of_a_remembered_file_is_read_the_same_on_every_system(string path)
    {
        Assert.Equal("fondo.jpg", LibraryPackage.RememberedName(path));
        // On Windows, exactly what it always was.
        if (OperatingSystem.IsWindows())
            Assert.Equal(Path.GetFileName(path), LibraryPackage.RememberedName(path));
    }

    [Fact]
    public void Missing_files_with_windows_paths_are_found_by_their_own_name()
    {
        AddMedia(@"C:\Users\Iglesia\Pictures\Fondos\fondo.jpg", "Fondos");
        var moved = MakeFile("pendrive", "fondo.jpg", 100);

        Assert.Single(LibraryPackage.MissingFiles(_database.Path));
        var result = LibraryPackage.Relink(_database.Path, Path.Combine(_root, "pendrive"));

        Assert.Equal(new RelinkResult(1, 0), result);
        Assert.Equal(moved, MediaIn(_database.Path).Single().Path);
    }

    /// <summary>Progress that reports on the spot, not through the thread pool.</summary>
    private sealed class SyncProgress(Action<double> report) : IProgress<double>
    {
        public void Report(double value) => report(value);
    }

    /// <summary>
    /// Tanda 28o: a Mac's «/Users/…» restored on Windows is a file that is
    /// missing here, even when the same folders exist on this drive (Windows
    /// would read it as «C:\Users\…»). Only Windows can tell the two apart.
    /// </summary>
    [Fact]
    public void A_path_of_a_mac_is_never_taken_for_a_file_of_this_windows()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var real = MakeFile("imagenes", "fondo.jpg", 100);
        var likeAMac = real[2..].Replace('\\', '/');
        Assert.StartsWith("/", likeAMac);
        Assert.True(File.Exists(likeAMac));
        AddMedia(likeAMac, "Fondos");

        Assert.Equal([likeAMac], LibraryPackage.MissingFiles(_database.Path));
        Assert.Empty(LibraryPackage.ReferencedFiles(_database.Path));
    }

    // ── Revisión de la 28o: names a copy brings that cannot be files here ──

    /// <summary>
    /// A «.ecbackup» made by hand, as another system (or someone on purpose)
    /// could write it: the library points at <paramref name="originals"/> and
    /// the zip carries a file for each.
    /// </summary>
    private string HandMadePackage(params string[] originals)
    {
        foreach (var original in originals)
            AddMedia(original, "Fondos");
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

        var package = Path.Combine(_root, "hecha-a-mano.ecbackup");
        using var zip = ZipFile.Open(package, ZipArchiveMode.Create);
        zip.CreateEntryFromFile(_database.Path, "biblioteca.db");
        var index = originals.Select((original, i) =>
        {
            var entry = $"archivos/{i + 1:0000}-x";
            using (var stream = zip.CreateEntry(entry).Open())
                stream.Write(new byte[10 + i]);
            return new { Original = original, Entrada = entry, Bytes = (long)(10 + i), Miniatura = false };
        }).ToList();
        using (var indexStream = zip.CreateEntry("archivos.json").Open())
            JsonSerializer.Serialize(indexStream, new { Formato = 1, Archivos = index });
        return package;
    }

    /// <summary>Names a Mac allows and Windows does not, and names that point out of a folder.</summary>
    private static readonly string[] StrangeNames =
    [
        "/Users/iglesia/Fotos/¿Quién es Él?.jpg",
        "/Users/iglesia/Fotos/Culto 10:30.jpg",
        "/Users/iglesia/Fotos/C:fuera.jpg",
        "/Users/iglesia/Fotos/D:\u2215fuera.jpg",
        "/Users/iglesia/Fotos/con punto al final.",
        "/Users/iglesia/Fotos/..",
        "/Users/iglesia/Fotos/.",
        "/Users/iglesia/Fotos/CON.jpg",
        "/Users/iglesia/Fotos/<flecha> | \"comillas\" *.png",
        @"C:\Fotos\..",
        "C:..",
    ];

    [Fact]
    public void A_name_a_copy_brings_never_leaves_the_folder_nor_stops_the_restore()
    {
        var package = HandMadePackage(StrangeNames);
        var folder = Path.Combine(_root, "otra-pc", "medios");
        var outside = Path.Combine(_root, "otra-pc");
        var written = new List<string>();

        var map = LibraryPackage.PlaceFiles(package, folder, null, written);

        // Every one came, each to its own file inside the folder, whole.
        Assert.Equal(StrangeNames.Length, map.Count);
        Assert.Equal(StrangeNames.Length, map.Values.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        for (var i = 0; i < StrangeNames.Length; i++)
        {
            var placed = map[StrangeNames[i]];
            Assert.Equal(folder, Path.GetDirectoryName(Path.GetFullPath(placed)));
            Assert.Equal(10 + i, new FileInfo(placed).Length);
        }

        Assert.Equal(StrangeNames.Length, Directory.GetFiles(folder).Length);
        Assert.Empty(Directory.GetFiles(outside));
        Assert.False(File.Exists(Path.Combine(Environment.CurrentDirectory, "fuera.jpg")));

        // Taken out to look at them before restoring: the same.
        var previews = Path.Combine(_root, "vistas");
        var looked = LibraryPackage.ExtractFiles(package, StrangeNames, previews);
        Assert.Equal(StrangeNames.Length, looked.Count);
        Assert.All(looked.Values, path => Assert.Equal(previews, Path.GetDirectoryName(Path.GetFullPath(path))));
        Assert.Equal(StrangeNames.Length, Directory.GetFiles(previews).Length);
    }

    [Fact]
    public void A_whole_restore_of_a_copy_with_such_names_points_the_library_at_its_files()
    {
        var package = HandMadePackage(StrangeNames);
        var folder = Path.Combine(_root, "otra-pc", "medios");
        Directory.CreateDirectory(Path.GetDirectoryName(TargetDb)!);

        Assert.Equal(StrangeNames.Length, LibraryPackage.StageRestore(package, TargetDb, folder));

        DatabaseBackup.ApplyPendingRestore(TargetDb);
        var media = MediaIn(TargetDb);
        Assert.Equal(StrangeNames.Length, media.Count);
        Assert.All(media, item => Assert.Equal(folder, Path.GetDirectoryName(item.Path)));
        Assert.All(media, item => Assert.True(File.Exists(item.Path)));
        Assert.Empty(LibraryPackage.MissingFiles(TargetDb));
    }

    [Theory]
    [InlineData("fondo.jpg")]
    [InlineData("Canción del alba.mp4")]
    [InlineData("Culto (2).mov")]
    [InlineData(".oculto")]
    [InlineData("a..b.png")]
    [InlineData("consola.jpg")]
    [InlineData("CONSTANCIA.jpg")]
    [InlineData("Ñandú & Cía. #3, versión 'final'.mp3")]
    public void A_name_windows_can_hold_is_left_exactly_as_it_is(string name)
    {
        Assert.Equal(name, LibraryPackage.SafeFileName(name));
    }

    [Theory]
    [InlineData("", "archivo")]
    [InlineData("..", "archivo")]
    [InlineData("a<b.png", "a_b.png")]
    [InlineData("a|b.mp4", "a_b.mp4")]
    [InlineData("C:fuera.jpg", "C_fuera.jpg")]
    [InlineData("¿Qué?.jpg", "¿Qué_.jpg")]
    [InlineData("CON.jpg", "_CON.jpg")]
    [InlineData("final. ", "final")]
    public void A_name_windows_cannot_hold_becomes_one_it_can(string name, string windows)
    {
        if (!OperatingSystem.IsWindows())
            return;

        Assert.Equal(windows, LibraryPackage.SafeFileName(name));
    }
}
