using System.IO.Compression;
using System.Text.Json;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>Always with a library made in a temporary folder.</summary>
[Collection("ViewModels")]
public sealed class BackupDialogTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "ecclesiacast-copias-" + Guid.NewGuid().ToString("N"));
    private readonly string _db;
    private readonly ScriptedNotices _notices = new();
    private readonly List<string> _done = [];

    public BackupDialogTests()
    {
        Directory.CreateDirectory(_root);
        _db = Path.Combine(_root, "ecclesiacast.db");
        using var db = new AppDbContext(_db);
        db.Database.Migrate();
    }

    public void Dispose()
    {
        _notices.Dispose();
        SqliteConnection.ClearAllPools();
        Directory.Delete(_root, recursive: true);
    }

    private sealed class Chooses(string? save = null, string? open = null) : IDialogs
    {
        public SaveFileRequest? Saved { get; private set; }

        public OpenFileRequest? Opened { get; private set; }

        public string? SaveFile(SaveFileRequest request)
        {
            Saved = request;
            return save;
        }

        public string? OpenFile(OpenFileRequest request)
        {
            Opened = request;
            return open;
        }

        public IReadOnlyList<string>? OpenFiles(OpenFileRequest request) => null;

        public string? PickFolder(string title) => null;
    }

    private BackupDialog Create(IDialogs dialogs, Action? relaunch = null) => new(
        _db, dialogs,
        relaunch ?? (() => _done.Add("relaunch")),
        () => _done.Add("quiet"),
        () => _done.Add("shutdown"));

    private string MadeCopy()
    {
        var copy = Path.Combine(_root, "copia.ecbackup");
        DatabaseBackup.Create(_db, copy);
        return copy;
    }

    [Fact]
    public void Saving_writes_the_copy_and_says_where()
    {
        var path = Path.Combine(_root, "guardada.ecbackup");
        var dialogs = new Chooses(save: path);

        Create(dialogs).SaveBackup();

        Assert.True(File.Exists(path));
        Assert.Equal("Guardar una copia de la biblioteca", dialogs.Saved!.Title);
        Assert.Equal(".ecbackup", dialogs.Saved.DefaultExtension);
        Assert.EndsWith(".ecbackup", dialogs.Saved.FileName);
        Assert.Equal(["Copia de EcclesiaCast (*.ecbackup)", "Todos los archivos"], dialogs.Saved.Filters.Select(f => f.Name));
        var notice = Assert.Single(_notices.Asked);
        Assert.Equal("Copia guardada", notice.Title);
        Assert.Contains(path, notice.Message);
    }

    [Fact]
    public void Cancelling_either_dialog_does_nothing()
    {
        var backup = Create(new Chooses());

        backup.SaveBackup();
        backup.RestoreBackup();

        Assert.Empty(_notices.Asked);
        Assert.Empty(_done);
    }

    [Fact]
    public void A_file_that_is_not_a_copy_is_refused()
    {
        var other = Path.Combine(_root, "otra.ecbackup");
        File.WriteAllText(other, "no es una copia");

        Create(new Chooses(open: other)).RestoreBackup();

        Assert.Equal("Ese archivo no es una copia de EcclesiaCast", Assert.Single(_notices.Asked).Title);
        Assert.Empty(_done);
    }

    [Fact]
    public void Saying_not_now_leaves_everything_as_it_was()
    {
        _notices.No();

        Create(new Chooses(open: MadeCopy())).RestoreBackup();

        var question = Assert.Single(_notices.Asked);
        Assert.Equal("Restaurar la copia", question.Title);
        Assert.Equal(["Ahora no", "Restaurar"], question.Buttons);
        Assert.Empty(_done);
        Assert.False(DatabaseBackup.ApplyPendingRestore(_db).WasStaged);
    }

    [Fact]
    public void Restoring_leaves_it_waiting_and_goes_around_again()
    {
        _notices.Yes();

        Create(new Chooses(open: MadeCopy())).RestoreBackup();

        Assert.Equal(["relaunch", "quiet", "shutdown"], _done);
        // The program swaps it in as it starts, when nothing holds the library open yet.
        SqliteConnection.ClearAllPools();
        Assert.True(DatabaseBackup.ApplyPendingRestore(_db).Restored);
    }

    [Fact]
    public void A_copy_made_by_a_newer_version_is_refused_before_asking()
    {
        // A copy whose library knows one change more than this program.
        var copy = MadeCopy();
        using (var connection = new SqliteConnection($"Data Source={copy}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText =
                "INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES ('99991231235959_Futura', '99.0')";
            command.ExecuteNonQuery();
        }

        SqliteConnection.ClearAllPools();
        _notices.Yes();

        Create(new Chooses(open: copy)).RestoreBackup();

        var notice = Assert.Single(_notices.Asked);
        Assert.StartsWith("Esa copia la hizo una versión de EcclesiaCast más nueva", notice.Message);
        Assert.Empty(_done);
        Assert.False(DatabaseBackup.ApplyPendingRestore(_db).WasStaged);
    }

    private const string FondoEnWindows = @"C:\Users\Iglesia\Pictures\Fondos\fondo.jpg";
    private const string PosterEnWindows = @"C:\Users\Iglesia\AppData\Roaming\EcclesiaCast\miniaturas\fondo-poster.png";
    private const string VideoEnWindows = @"\\SERVIDOR\Videos\anuncio.mp4";
    private const string QueNoViajo = @"D:\Música\entrada.mp4";

    /// <summary>
    /// A «.ecbackup» as Windows 1.6 writes it: a zip with the library, the
    /// files under «archivos/» and an index of where each one was. Made by
    /// hand so its paths are Windows ones on every system the tests run on
    /// (on a Mac a backslash is no separator).
    /// </summary>
    private string CopyMadeOnWindows()
    {
        var library = Path.Combine(_root, "de-windows.db");
        using (var db = new AppDbContext(library))
            db.Database.Migrate();

        var media = new MediaRepository(library);
        media.Add(new MediaItem { Name = "fondo", Path = FondoEnWindows, Type = MediaType.Image, Category = "Fondos", ThumbnailPath = PosterEnWindows });
        media.Add(new MediaItem { Name = "anuncio", Path = VideoEnWindows, Type = MediaType.Video, Category = "Anuncios" });
        // Left out when the copy was saved: it stays missing.
        media.Add(new MediaItem { Name = "entrada", Path = QueNoViajo, Type = MediaType.Video, Category = "Anuncios" });
        SqliteConnection.ClearAllPools();

        var package = Path.Combine(_root, "de-windows.ecbackup");
        using (var zip = ZipFile.Open(package, ZipArchiveMode.Create))
        {
            zip.CreateEntryFromFile(library, "biblioteca.db");
            var index = new[]
            {
                Carry(zip, FondoEnWindows, "archivos/0001-fondo.jpg", 100, poster: false),
                Carry(zip, PosterEnWindows, "archivos/0002-fondo-poster.png", 10, poster: true),
                Carry(zip, VideoEnWindows, "archivos/0003-anuncio.mp4", 300, poster: false),
            };
            using var stream = zip.CreateEntry("archivos.json").Open();
            JsonSerializer.Serialize(stream, new { Formato = 1, Archivos = index });
        }

        return package;
    }

    private static object Carry(ZipArchive zip, string original, string entry, int size, bool poster)
    {
        using (var stream = zip.CreateEntry(entry).Open())
            stream.Write(Bytes(size));
        return new { Original = original, Entrada = entry, Bytes = (long)size, Miniatura = poster };
    }

    private static byte[] Bytes(int size) => Enumerable.Range(0, size).Select(i => (byte)(i % 251)).ToArray();

    [Fact]
    public void A_copy_made_on_windows_comes_back_whole_with_its_files_beside_the_library()
    {
        _notices.Yes();

        Create(new Chooses(open: CopyMadeOnWindows())).RestoreBackup();

        var question = Assert.Single(_notices.Asked);
        Assert.Equal("Restaurar la copia", question.Title);
        Assert.Contains("3 medios", question.Message);
        Assert.Contains("2 archivos (imágenes, videos y música)", question.Message);
        Assert.Equal(["relaunch", "quiet", "shutdown"], _done);

        SqliteConnection.ClearAllPools();
        Assert.True(DatabaseBackup.ApplyPendingRestore(_db).Restored);

        var folder = LibraryPackage.RestoredFilesFolder(_db);
        Assert.Equal(Path.Combine(_root, "medios"), folder);
        var restored = new MediaRepository(_db).GetAll().ToDictionary(item => item.Name);
        Assert.Equal(Path.Combine(folder, "fondo.jpg"), restored["fondo"].Path);
        Assert.Equal(Path.Combine(folder, "fondo-poster.png"), restored["fondo"].ThumbnailPath);
        Assert.Equal(Path.Combine(folder, "anuncio.mp4"), restored["anuncio"].Path);
        Assert.Equal(Bytes(300), File.ReadAllBytes(restored["anuncio"].Path));
        // One folder, the files by their own name: no «C:\Users\…» as a name.
        Assert.Equal(["anuncio.mp4", "fondo-poster.png", "fondo.jpg"],
            Directory.GetFiles(folder).Select(Path.GetFileName).Order(StringComparer.Ordinal));

        // What did not travel is still pointed at where it was, and counts as missing.
        Assert.Equal(QueNoViajo, restored["entrada"].Path);
        Assert.Equal([QueNoViajo], LibraryPackage.MissingFiles(_db));
    }

    [Fact]
    public void A_zip_without_a_library_is_not_a_copy()
    {
        var other = Path.Combine(_root, "fotos.ecbackup");
        using (var zip = ZipFile.Open(other, ZipArchiveMode.Create))
            using (var stream = zip.CreateEntry("fondo.jpg").Open())
                stream.Write(Bytes(10));

        Create(new Chooses(open: other)).RestoreBackup();

        Assert.Equal("Ese archivo no es una copia de EcclesiaCast", Assert.Single(_notices.Asked).Title);
        Assert.Empty(_done);
    }

    [Fact]
    public void When_it_cannot_be_opened_again_it_says_so_and_closes_anyway()
    {
        _notices.Yes();

        Create(new Chooses(open: MadeCopy()), () => throw new InvalidOperationException("no")).RestoreBackup();

        Assert.Equal("La copia quedó lista, pero no pude volver a abrir EcclesiaCast solo", _notices.Asked[^1].Title);
        Assert.Equal(["quiet", "shutdown"], _done);
    }
}
