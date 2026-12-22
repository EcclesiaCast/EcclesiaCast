using System.IO.Compression;
using System.Text;
using System.Text.Json;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// The shared backup dialog (the Mac's since tanda 28o), step by step as
/// WPF's BackupDialogService. Always with libraries made in a temporary
/// folder of each test: never the program's own data folder.
/// </summary>
[Collection("ViewModels")]
public sealed class BackupDialogTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "ecclesiacast-copias-" + Guid.NewGuid().ToString("N"));
    private readonly string _db;
    private readonly ScriptedNotices _notices = new();
    private readonly ScriptedWindows _windows = new();
    private readonly List<string> _done = [];

    public BackupDialogTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "aca"));
        _db = Path.Combine(_root, "aca", "ecclesiacast.db");
        Migrate(_db);
    }

    public void Dispose()
    {
        _notices.Dispose();
        SqliteConnection.ClearAllPools();
        Directory.Delete(_root, recursive: true);
    }

    private static void Migrate(string db)
    {
        using var context = new AppDbContext(db);
        context.Database.Migrate();
    }

    private sealed class Chooses(string? save = null, string? open = null, string? folder = null) : IDialogs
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

        public string? PickFolder(string title) => folder;
    }

    /// <summary>
    /// The windows, answered by the test. The work of the progress window runs
    /// on the calling thread; <see cref="CancelAt"/> presses «Cancelar» once
    /// the bar passes that point.
    /// </summary>
    private sealed class ScriptedWindows : IBackupWindows
    {
        public Func<BackupExportViewModel, bool> Files { get; set; } = _ => true;

        public Func<BackupRestoreViewModel, bool> Restore { get; set; } = _ => true;

        public Func<BackupConflictsViewModel, bool> Conflicts { get; set; } = _ => true;

        public double? CancelAt { get; set; }

        public BackupExportViewModel? Export { get; private set; }

        public BackupRestoreViewModel? Restored { get; private set; }

        public BackupConflictsViewModel? Decided { get; private set; }

        /// <summary>Title and heading of each progress window, in order.</summary>
        public List<(string Title, string Heading)> Progress { get; } = [];

        public List<double> Steps { get; } = [];

        public bool ChooseFiles(BackupExportViewModel choice)
        {
            Export = choice;
            return Files(choice);
        }

        public bool ChooseWhatToRestore(BackupRestoreViewModel choice)
        {
            Restored = choice;
            return Restore(choice);
        }

        public bool DecideConflicts(BackupConflictsViewModel decide)
        {
            Decided = decide;
            return Conflicts(decide);
        }

        public bool RunWithProgress(string title, string heading, Action<IProgress<double>, CancellationToken> work,
            out Exception? error)
        {
            Progress.Add((title, heading));
            using var cancellation = new CancellationTokenSource();
            var bar = new Bar(fraction =>
            {
                Steps.Add(fraction);
                if (fraction >= CancelAt)
                    cancellation.Cancel();
            });
            try
            {
                work(bar, cancellation.Token);
                error = null;
                return true;
            }
            catch (OperationCanceledException)
            {
                error = null;
                return false;
            }
            catch (Exception ex)
            {
                error = ex;
                return false;
            }
        }

        private sealed class Bar(Action<double> report) : IProgress<double>
        {
            public void Report(double value) => report(value);
        }
    }

    private BackupDialog Create(IDialogs dialogs, Action? relaunch = null) => new(
        _db, dialogs, _windows,
        relaunch ?? (() => _done.Add("relaunch")),
        () => _done.Add("quiet"),
        () => _done.Add("shutdown"));

    // ── Libraries and files ─────────────────────────────────────────────

    private string MakeFile(string folder, string name, int size, byte seed = 0)
    {
        var dir = Path.Combine(_root, folder);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, name);
        File.WriteAllBytes(path, Bytes(size, seed));
        return path;
    }

    private static byte[] Bytes(int size, byte seed = 0) =>
        Enumerable.Range(0, size).Select(i => (byte)((i + seed) % 251)).ToArray();

    private static Song AddSong(string db, string title, string lyrics, bool sermon = false) =>
        new SongRepository(db).Save(new Song
        {
            Title = title,
            IsSermon = sermon,
            Sections = [new SongSection { Order = 0, Label = "Estrofa 1", Text = lyrics }],
        });

    private static MediaItem AddMedia(string db, string name, string category, string path, MediaType type = MediaType.Image) =>
        new MediaRepository(db).Add(new MediaItem { Name = name, Category = category, Path = path, Type = type });

    private static List<string> Titles(string db) =>
        new SongRepository(db).Search().Select(song => song.Title).Order(StringComparer.Ordinal).ToList();

    /// <summary>A whole copy of the library as it is now, without files (the database alone).</summary>
    private string MadeCopy()
    {
        var copy = Path.Combine(_root, "copia.ecbackup");
        DatabaseBackup.Create(_db, copy);
        return copy;
    }

    /// <summary>
    /// A copy made from another library on another computer, saved as a
    /// package with all its files: they are not where it remembers them here
    /// (else a restore uses them where they are and copies nothing).
    /// </summary>
    private string PackageOf(string otherDb, string name = "otra.ecbackup")
    {
        SqliteConnection.ClearAllPools();
        var copy = Path.Combine(_root, name);
        var files = LibraryPackage.ReferencedFiles(otherDb);
        LibraryPackage.Create(otherDb, copy, files);
        foreach (var file in files)
            File.Delete(file.Path);
        SqliteConnection.ClearAllPools();
        return copy;
    }

    private string OtherLibrary(string name = "otra")
    {
        Directory.CreateDirectory(Path.Combine(_root, name));
        var db = Path.Combine(_root, name, "ecclesiacast.db");
        Migrate(db);
        return db;
    }

    /// <summary>The library the program would open on its next start.</summary>
    private bool SwapIn()
    {
        SqliteConnection.ClearAllPools();
        return DatabaseBackup.ApplyPendingRestore(_db).Restored;
    }

    private bool Staged => File.Exists(DatabaseBackup.PendingPath(_db));

    // ── Saving ───────────────────────────────────────────────────────────

    [Fact]
    public void Saving_writes_the_copy_and_says_where()
    {
        var path = Path.Combine(_root, "guardada.ecbackup");
        var dialogs = new Chooses(save: path);

        Create(dialogs).SaveBackup();

        Assert.True(File.Exists(path));
        Assert.True(LibraryPackage.IsPackage(path));
        Assert.Equal("Guardar una copia de la biblioteca", dialogs.Saved!.Title);
        Assert.Equal(".ecbackup", dialogs.Saved.DefaultExtension);
        Assert.EndsWith(".ecbackup", dialogs.Saved.FileName);
        Assert.Equal(["Copia de EcclesiaCast (*.ecbackup)", "Todos los archivos"], dialogs.Saved.Filters.Select(f => f.Name));
        Assert.Equal([("Guardar una copia", "Guardando la biblioteca…")], _windows.Progress);
        var notice = Assert.Single(_notices.Asked);
        Assert.Equal("Copia guardada", notice.Title);
        Assert.StartsWith($"La copia quedó en:\n\n{path}\n\n(", notice.Message.Replace("\r\n", "\n"));
        Assert.EndsWith("Guardala fuera de esta computadora — en un pendrive o en la nube —, "
                        + "porque si se rompe el disco se va con él.", notice.Message);
    }

    [Fact]
    public void The_copy_carries_the_ticked_groups_of_files_and_leaves_the_others_out()
    {
        var fondo = MakeFile("fotos", "fondo.jpg", 2000);
        var anuncio = MakeFile("videos", "anuncio.mp4", 3000);
        AddMedia(_db, "fondo", "Fondos", fondo);
        AddMedia(_db, "anuncio", "Anuncios", anuncio, MediaType.Video);
        AddMedia(_db, "perdido", "Anuncios", Path.Combine(_root, "no-esta", "perdido.mp4"), MediaType.Video);
        var path = Path.Combine(_root, "guardada.ecbackup");
        _windows.Files = choice =>
        {
            choice.Rows.Single(row => row.Group == "Anuncios").IsChecked = false;
            return true;
        };

        Create(new Chooses(save: path)).SaveBackup();

        var choice = _windows.Export!;
        Assert.Equal(["Fondos", "Anuncios"], choice.Rows.Select(row => row.Title));
        // 2000 bytes are «1 KB», as WPF says them.
        Assert.Equal("1 archivo · 1 KB", choice.Rows[0].Detail);
        Assert.Equal("1 archivo de la biblioteca no está en esta computadora, así que no puede ir en la copia.", choice.Warning);
        Assert.Equal("Los archivos elegidos suman 1 KB, más la biblioteca. Fijate que entre donde la vas a guardar.", choice.Total);
        Assert.Equal([("Guardar una copia", "Guardando la biblioteca y sus archivos…")], _windows.Progress);
        Assert.Contains(1d, _windows.Steps);

        var carried = LibraryPackage.Files(path);
        Assert.Equal([fondo], carried.Select(file => file.Original));
        Assert.Equal(1, LibraryPackage.FileCount(path));
    }

    [Fact]
    public void Cancelling_the_window_of_the_files_asks_nothing_more()
    {
        _windows.Files = _ => false;
        var dialogs = new Chooses(save: Path.Combine(_root, "x.ecbackup"));

        Create(dialogs).SaveBackup();

        Assert.Null(dialogs.Saved);
        Assert.Empty(_windows.Progress);
        Assert.Empty(_notices.Asked);
    }

    [Fact]
    public void Cancelling_a_save_halfway_leaves_no_copy_behind()
    {
        AddMedia(_db, "anuncio", "Anuncios", MakeFile("videos", "anuncio.mp4", 3 * 1024 * 1024), MediaType.Video);
        var path = Path.Combine(_root, "guardada.ecbackup");
        _windows.CancelAt = 0.01;

        Create(new Chooses(save: path)).SaveBackup();

        Assert.False(File.Exists(path));
        Assert.False(File.Exists(path + ".part"));
        Assert.Empty(_notices.Asked);
    }

    [Fact]
    public void Cancelling_either_dialog_does_nothing()
    {
        var backup = Create(new Chooses());

        backup.SaveBackup();
        backup.RestoreBackup();

        Assert.Empty(_notices.Asked);
        Assert.Null(_windows.Restored);
        Assert.Empty(_done);
    }

    // ── What a copy is ──────────────────────────────────────────────────

    [Fact]
    public void A_file_that_is_not_a_copy_is_refused()
    {
        var other = Path.Combine(_root, "otra.ecbackup");
        File.WriteAllText(other, "no es una copia");

        Create(new Chooses(open: other)).RestoreBackup();

        Assert.Equal("Ese archivo no es una copia de EcclesiaCast", Assert.Single(_notices.Asked).Title);
        Assert.Null(_windows.Restored);
        Assert.Empty(_done);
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

        Create(new Chooses(open: copy)).RestoreBackup();

        var notice = Assert.Single(_notices.Asked);
        Assert.StartsWith("Esa copia la hizo una versión de EcclesiaCast más nueva", notice.Message);
        Assert.Null(_windows.Restored);
        Assert.False(Staged);
    }

    // ── Choosing what comes back ────────────────────────────────────────

    [Fact]
    public void The_window_says_what_the_copy_has_and_starts_adding_it()
    {
        var other = OtherLibrary();
        AddSong(other, "Cuán grande es Él", "Señor mi Dios");
        AddSong(other, "Sublime gracia", "Sublime gracia del Señor");
        AddSong(other, "La fe", "Efesios 2:8", sermon: true);
        AddMedia(other, "fondo", "Fondos", MakeFile("fotos", "fondo.jpg", 100));
        _windows.Restore = _ => false;

        Create(new Chooses(open: PackageOf(other))).RestoreBackup();

        var choice = _windows.Restored!;
        Assert.Equal("La copia tiene 2 canciones, 1 sermón, 0 versiones de la Biblia, 0 temas, 1 medio, 0 playlists "
                     + "y 1 archivo de imágenes, videos y música.", choice.SummaryText);
        Assert.Equal(["Canciones", "Sermones", "Biblias", "Temas", "Playlists", "Medios · Fondos"], choice.Parts.Select(p => p.Title));
        Assert.Equal(["2 canciones", "1 sermón", "(la copia no tiene)", "(la copia no tiene)", "(la copia no tiene)", "1 medio"],
            choice.Parts.Select(p => p.Detail));
        Assert.Equal([true, true, false, false, false, true], choice.Parts.Select(p => p.IsChecked));
        Assert.True(choice.IsMerge);
        Assert.Equal(RestoreMode.Merge, choice.Mode);
        Assert.True(choice.CanAccept);
        Assert.False(choice.HasWarning);
        Assert.Equal("Toda tu biblioteca pasa a ser la de la copia, como antes. Lo que tenés ahora queda guardado aparte.",
            choice.ReplaceDetail);

        choice.Parts[0].IsChecked = false;
        Assert.Equal("Sólo lo marcado: lo que tengas de eso pasa a ser lo de la copia, y lo demás queda como está.",
            choice.ReplaceDetail);
        choice.CheckNone();
        Assert.False(choice.CanAccept);

        // Cancelled: nothing waits for the next start.
        Assert.False(Staged);
        Assert.Empty(_done);
    }

    [Fact]
    public void A_copy_without_its_files_warns_that_they_may_be_missing()
    {
        AddMedia(_db, "fondo", "Fondos", @"C:\Users\Iglesia\Pictures\fondo.jpg");
        _windows.Restore = _ => false;

        Create(new Chooses(open: MadeCopy())).RestoreBackup();

        Assert.Equal("La copia no trae los archivos de imágenes, videos ni música: si no están en esta computadora, "
                     + "después del reinicio podés buscarlos en una carpeta.", _windows.Restored!.Warning);
    }

    [Fact]
    public void Replacing_everything_asks_first_and_saying_not_now_leaves_it_as_it_was()
    {
        _notices.No();
        _windows.Restore = choice => choice.IsReplace = true;

        Create(new Chooses(open: MadeCopy())).RestoreBackup();

        var question = Assert.Single(_notices.Asked);
        Assert.Equal("Restaurar la copia", question.Title);
        Assert.Equal(["Ahora no", "Reemplazar todo"], question.Buttons);
        Assert.StartsWith("TODO lo que tenés ahora (canciones, sermones, Biblias, temas, medios y playlists)", question.Message);
        Assert.Empty(_done);
        Assert.False(Staged);
    }

    [Fact]
    public void Replacing_everything_leaves_it_waiting_and_goes_around_again()
    {
        AddSong(_db, "Que se va", "ya no");
        var copy = MadeCopy();
        AddSong(_db, "Nueva de después", "no está en la copia");
        _notices.Yes();
        _windows.Restore = choice => choice.IsReplace = true;

        Create(new Chooses(open: copy)).RestoreBackup();

        Assert.Equal(["relaunch", "quiet", "shutdown"], _done);
        // The program swaps it in as it starts, when nothing holds the library open yet.
        Assert.True(SwapIn());
        Assert.Equal(["Que se va"], Titles(_db));
    }

    [Fact]
    public void Replacing_some_kinds_says_which_and_leaves_the_rest_as_it_is()
    {
        var other = OtherLibrary();
        AddSong(other, "De la copia", "letra de la copia");
        AddSong(other, "Sermón de la copia", "Juan 3:16", sermon: true);
        AddSong(_db, "De acá", "letra de acá");
        AddSong(_db, "Sermón de acá", "Salmo 23", sermon: true);
        _notices.Yes();
        _windows.Restore = choice =>
        {
            choice.Parts.Single(p => p.Title == "Sermones").IsChecked = false;
            choice.IsReplace = true;
            return true;
        };

        Create(new Chooses(open: PackageOf(other))).RestoreBackup();

        var question = Assert.Single(_notices.Asked);
        Assert.Equal("Restaurar parte de la copia", question.Title);
        Assert.Equal(["Ahora no", "Reemplazar"], question.Buttons);
        Assert.Contains("\n\n    • Canciones\n\n", question.Message.Replace("\r\n", "\n"));
        Assert.Equal([("Restaurar la copia", "Preparando la biblioteca…")], _windows.Progress);
        Assert.Equal(["relaunch", "quiet", "shutdown"], _done);

        Assert.True(SwapIn());
        Assert.Equal(["De la copia", "Sermón de acá"], Titles(_db));
    }

    // ── Adding a copy to what is here ───────────────────────────────────

    [Fact]
    public void Adding_a_copy_with_nothing_in_common_asks_nothing_and_keeps_everything()
    {
        var other = OtherLibrary();
        AddSong(other, "De la copia", "letra");
        AddMedia(other, "fondo", "Fondos", MakeFile("fotos", "fondo.jpg", 500));
        AddSong(_db, "De acá", "otra letra");

        Create(new Chooses(open: PackageOf(other))).RestoreBackup();

        Assert.Null(_windows.Decided);
        Assert.Empty(_notices.Asked);
        Assert.Equal([("Restaurar la copia", "Sumando la copia a la biblioteca…")], _windows.Progress);
        Assert.Equal(["relaunch", "quiet", "shutdown"], _done);

        Assert.True(SwapIn());
        Assert.Equal(["De acá", "De la copia"], Titles(_db));
        var fondo = Assert.Single(new MediaRepository(_db).GetAll());
        Assert.Equal(Path.Combine(_root, "aca", "medios", "fondo.jpg"), fondo.Path);
        Assert.Equal(Bytes(500), File.ReadAllBytes(fondo.Path));
    }

    [Fact]
    public void What_is_here_by_the_same_name_is_asked_about_and_the_answer_is_followed()
    {
        var other = OtherLibrary();
        AddSong(other, "Igual", "la misma letra");
        AddSong(other, "Distinta", "letra nueva");
        AddSong(other, "Otra distinta", "otra letra nueva");
        AddSong(_db, "Igual", "la misma letra");
        AddSong(_db, "Distinta", "letra vieja");
        AddSong(_db, "Otra distinta", "otra letra vieja");
        _windows.Conflicts = decide =>
        {
            decide.Rows.Single(row => row.Name == "Distinta").ActionIndex = (int)ConflictAction.Replace;
            return true;
        };

        Create(new Chooses(open: PackageOf(other))).RestoreBackup();

        var decide = _windows.Decided!;
        Assert.Equal("3 cosas de la copia ya están en tu biblioteca con el mismo nombre (1 es igual).", decide.Heading);
        // The different ones first: they are the ones to decide.
        Assert.Equal(["Distinta", "Otra distinta"], decide.Shown.Select(row => row.Name));
        Assert.Equal("De las 3: 1 viene como copia, 1 reemplaza lo tuyo, 1 no se trae. Lo demás de la copia se suma.", decide.Tally);
        Assert.Equal(["relaunch", "quiet", "shutdown"], _done);

        Assert.True(SwapIn());
        var songs = new SongRepository(_db).Search();
        Assert.Equal(["Distinta", "Igual", "Otra distinta", "Otra distinta (copia)"], songs.Select(s => s.Title).Order(StringComparer.Ordinal));
        Assert.Equal("letra nueva", songs.Single(s => s.Title == "Distinta").Sections.Single().Text);
        Assert.Equal("otra letra vieja", songs.Single(s => s.Title == "Otra distinta").Sections.Single().Text);
    }

    [Fact]
    public void Cancelling_the_conflicts_leaves_the_library_as_it_was()
    {
        var other = OtherLibrary();
        AddSong(other, "Distinta", "letra nueva");
        AddSong(_db, "Distinta", "letra vieja");
        _windows.Conflicts = _ => false;

        Create(new Chooses(open: PackageOf(other))).RestoreBackup();

        Assert.NotNull(_windows.Decided);
        Assert.Empty(_windows.Progress);
        Assert.Empty(_done);
        Assert.False(Staged);
    }

    // ── Nothing half done ───────────────────────────────────────────────

    [Fact]
    public void Cancelling_while_the_files_come_leaves_no_file_and_nothing_waiting()
    {
        var other = OtherLibrary();
        AddSong(other, "De la copia", "letra");
        AddMedia(other, "uno", "Fondos", MakeFile("fotos", "uno.jpg", 2 * 1024 * 1024, 1));
        AddMedia(other, "dos", "Fondos", MakeFile("fotos", "dos.jpg", 2 * 1024 * 1024, 2));
        var copy = PackageOf(other);
        // The bar passes the middle while the first file is copied.
        _windows.CancelAt = 0.3;

        Create(new Chooses(open: copy)).RestoreBackup();

        Assert.Empty(_done);
        Assert.Empty(_notices.Asked);
        Assert.False(Staged);
        Assert.False(File.Exists(DatabaseBackup.PendingPath(_db) + ".part"));
        var folder = LibraryPackage.RestoredFilesFolder(_db);
        Assert.True(!Directory.Exists(folder) || Directory.GetFiles(folder).Length == 0);
        Assert.Empty(new SongRepository(_db).Search());
    }

    [Fact]
    public void Cancelling_a_whole_replace_while_the_files_come_leaves_nothing_waiting()
    {
        var other = OtherLibrary();
        AddMedia(other, "uno", "Fondos", MakeFile("fotos", "uno.jpg", 2 * 1024 * 1024, 1));
        AddMedia(other, "dos", "Fondos", MakeFile("fotos", "dos.jpg", 2 * 1024 * 1024, 2));
        _notices.Yes();
        _windows.Restore = choice => choice.IsReplace = true;
        _windows.CancelAt = 0.3;

        Create(new Chooses(open: PackageOf(other))).RestoreBackup();

        Assert.Equal([("Restaurar la copia", "Copiando las imágenes, los videos y la música…")], _windows.Progress);
        Assert.Empty(_done);
        Assert.False(Staged);
        var folder = LibraryPackage.RestoredFilesFolder(_db);
        Assert.True(!Directory.Exists(folder) || Directory.GetFiles(folder).Length == 0);
    }

    [Fact]
    public void A_restore_that_fails_says_so_and_leaves_nothing_waiting()
    {
        var other = OtherLibrary();
        AddSong(other, "De la copia", "letra");
        AddMedia(other, "fondo", "Fondos", MakeFile("fotos", "fondo.jpg", 100));
        var copy = PackageOf(other);
        // The folder of the files cannot be made: a file is in its place.
        File.WriteAllText(LibraryPackage.RestoredFilesFolder(_db), "estorbo");

        Create(new Chooses(open: copy)).RestoreBackup();

        Assert.Equal("No se pudo restaurar la copia", Assert.Single(_notices.Asked).Title);
        Assert.Empty(_done);
        Assert.False(Staged);
    }

    /// <summary>
    /// Revisión de la 28o: a copy whose last file is broken inside (a pendrive
    /// pulled out while it was copied): the files before it are already out
    /// when it fails. Adding it or putting it in place of everything, the
    /// library stays as it was, nothing is left waiting and no file stays.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_copy_broken_inside_leaves_the_library_and_its_folder_as_they_were(bool replaceEverything)
    {
        AddSong(_db, "Mi canción", "de acá");
        var other = OtherLibrary("rota");
        AddSong(other, "De la copia", "letra");
        AddMedia(other, "sano", "Fondos", @"C:\Fotos\sano.jpg");
        AddMedia(other, "roto", "Fondos", @"C:\Fotos\roto.mp4", MediaType.Video);
        SqliteConnection.ClearAllPools();
        var copy = HandMadePackage(other, "rota.ecbackup",
            (@"C:\Fotos\sano.jpg", "archivos/0001-sano.jpg", 5000, false),
            (@"C:\Fotos\roto.mp4", "archivos/0002-roto.mp4", 60000, false));
        Break(copy, "archivos/0002-roto.mp4");
        var before = File.ReadAllBytes(_db);
        _notices.Yes();
        if (replaceEverything)
            _windows.Restore = choice => choice.IsReplace = true;

        Create(new Chooses(open: copy)).RestoreBackup();

        Assert.Equal(replaceEverything ? "No se pudo leer la copia" : "No se pudo restaurar la copia", _notices.Asked[^1].Title);
        Assert.Empty(_done);
        Assert.False(Staged);
        var folder = LibraryPackage.RestoredFilesFolder(_db);
        Assert.True(!Directory.Exists(folder) || Directory.GetFiles(folder).Length == 0);
        SqliteConnection.ClearAllPools();
        Assert.Equal(before, File.ReadAllBytes(_db));
        Assert.Equal(["Mi canción"], Titles(_db));
    }

    /// <summary>Spoils the packed bytes of one entry of a zip, past its start.</summary>
    private static void Break(string zip, string entry)
    {
        var bytes = File.ReadAllBytes(zip);
        var name = Encoding.UTF8.GetBytes(entry);
        var at = bytes.AsSpan().IndexOf(name);
        Assert.True(at >= 30);
        var header = at - 30;
        var extra = BitConverter.ToUInt16(bytes, header + 28);
        var data = header + 30 + name.Length + extra;
        for (var i = data + 200; i < data + 600; i++)
            bytes[i] = 0xFF;
        File.WriteAllBytes(zip, bytes);
    }

    [Fact]
    public void When_it_cannot_be_opened_again_it_says_so_and_closes_anyway()
    {
        _notices.Yes();
        _windows.Restore = choice => choice.IsReplace = true;

        Create(new Chooses(open: MadeCopy()), () => throw new InvalidOperationException("no")).RestoreBackup();

        Assert.Equal("La copia quedó lista, pero no pude volver a abrir EcclesiaCast solo", _notices.Asked[^1].Title);
        Assert.Equal(["quiet", "shutdown"], _done);
    }

    // ── From one computer to another ────────────────────────────────────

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
        var library = OtherLibrary("windows");
        var media = new MediaRepository(library);
        media.Add(new MediaItem { Name = "fondo", Path = FondoEnWindows, Type = MediaType.Image, Category = "Fondos", ThumbnailPath = PosterEnWindows });
        media.Add(new MediaItem { Name = "anuncio", Path = VideoEnWindows, Type = MediaType.Video, Category = "Anuncios" });
        // Left out when the copy was saved: it stays missing.
        media.Add(new MediaItem { Name = "entrada", Path = QueNoViajo, Type = MediaType.Video, Category = "Anuncios" });
        SqliteConnection.ClearAllPools();

        return HandMadePackage(library, "de-windows.ecbackup",
            (FondoEnWindows, "archivos/0001-fondo.jpg", 100, false),
            (PosterEnWindows, "archivos/0002-fondo-poster.png", 10, true),
            (VideoEnWindows, "archivos/0003-anuncio.mp4", 300, false));
    }

    private string HandMadePackage(string library, string name, params (string Original, string Entry, int Size, bool Poster)[] files)
    {
        var package = Path.Combine(_root, name);
        using var zip = ZipFile.Open(package, ZipArchiveMode.Create);
        zip.CreateEntryFromFile(library, "biblioteca.db");
        var index = files.Select(file =>
        {
            using (var stream = zip.CreateEntry(file.Entry).Open())
                stream.Write(Bytes(file.Size));
            return new { file.Original, Entrada = file.Entry, Bytes = (long)file.Size, Miniatura = file.Poster };
        }).ToList();
        using var indexStream = zip.CreateEntry("archivos.json").Open();
        JsonSerializer.Serialize(indexStream, new { Formato = 1, Archivos = index });
        return package;
    }

    [Fact]
    public void A_copy_made_on_windows_comes_back_whole_with_its_files_beside_the_library()
    {
        _notices.Yes();
        _windows.Restore = choice => choice.IsReplace = true;

        Create(new Chooses(open: CopyMadeOnWindows())).RestoreBackup();

        Assert.Equal("La copia tiene 0 canciones, 0 sermones, 0 versiones de la Biblia, 0 temas, 3 medios, 0 playlists "
                     + "y 2 archivos de imágenes, videos y música.", _windows.Restored!.SummaryText);
        Assert.Equal("Restaurar la copia", Assert.Single(_notices.Asked).Title);
        Assert.Equal(["relaunch", "quiet", "shutdown"], _done);

        Assert.True(SwapIn());
        var folder = LibraryPackage.RestoredFilesFolder(_db);
        Assert.Equal(Path.Combine(_root, "aca", "medios"), folder);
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
    public void A_copy_made_on_windows_is_added_with_its_files_and_its_names_without_accents_trouble()
    {
        _notices.Yes();

        Create(new Chooses(open: CopyMadeOnWindows())).RestoreBackup();

        Assert.True(SwapIn());
        var restored = new MediaRepository(_db).GetAll().ToDictionary(item => item.Name);
        Assert.Equal(Path.Combine(_root, "aca", "medios", "fondo.jpg"), restored["fondo"].Path);
        Assert.Equal(Path.Combine(_root, "aca", "medios", "anuncio.mp4"), restored["anuncio"].Path);
        Assert.Equal(QueNoViajo, restored["entrada"].Path);
    }

    /// <summary>The «Canción» a Mac writes in a file's name: «o» and the accent apart (NFD).</summary>
    private static readonly string CancionMac = "Canción".Normalize(NormalizationForm.FormD);

    [Fact]
    public void A_copy_made_on_a_mac_comes_here_with_its_files_whatever_the_accents()
    {
        var library = OtherLibrary("mac");
        var fondo = $"/Users/iglesia/Pictures/{CancionMac} de fondo.jpg";
        var musica = $"/Volumes/Pendrive/{CancionMac}.mp3";
        new MediaRepository(library).Add(new MediaItem { Name = $"{CancionMac} de fondo", Path = fondo, Type = MediaType.Image, Category = "Fondos" });
        new MediaRepository(library).Add(new MediaItem { Name = "Lejos", Path = "/Users/iglesia/Movies/lejos.mp4", Type = MediaType.Video, Category = "Fondos" });
        SqliteConnection.ClearAllPools();
        var copy = HandMadePackage(library, "de-mac.ecbackup",
            (fondo, $"archivos/0001-{CancionMac} de fondo.jpg", 120, false),
            (musica, $"archivos/0002-{CancionMac}.mp3", 80, false));
        // Here a picture was already called «Canción de fondo», written the Windows way (NFC).
        AddMedia(_db, "Canción de fondo", "Fondos", MakeFile("fotos", "Canción de fondo.jpg", 120));

        Create(new Chooses(open: copy)).RestoreBackup();

        // The same name, written two ways, is one name.
        var row = Assert.Single(_windows.Decided!.Rows);
        Assert.Equal("Medio · Fondos", row.KindName);
        Assert.True(row.IsIdentical);

        Assert.True(SwapIn());
        var media = new MediaRepository(_db).GetAll();
        Assert.Equal(2, media.Count);
        var lejos = media.Single(item => item.Name == "Lejos");
        // Not here, and said so: a Mac path is a file that is missing here too.
        Assert.Equal("/Users/iglesia/Movies/lejos.mp4", lejos.Path);
        Assert.Contains("/Users/iglesia/Movies/lejos.mp4", LibraryPackage.MissingFiles(_db));
    }

    [Fact]
    public void A_copy_saved_here_comes_back_whole_on_another_computer()
    {
        var fondo = MakeFile("fotos", "fondo.jpg", 700, 3);
        var canción = MakeFile("música", $"{CancionMac}.mp3", 900, 4);
        AddMedia(_db, "fondo", "Fondos", fondo);
        AddMedia(_db, "Canción", "Música de fondo", canción, MediaType.Video);
        AddSong(_db, "Cuán grande es Él", "Señor mi Dios");
        var path = Path.Combine(_root, "guardada.ecbackup");
        Create(new Chooses(save: path)).SaveBackup();
        SqliteConnection.ClearAllPools();

        // The other computer: another folder of data, the files nowhere.
        var other = OtherLibrary("otra-compu");
        File.Delete(fondo);
        File.Delete(canción);
        _notices.Yes();
        _windows.Restore = choice => choice.IsReplace = true;
        new BackupDialog(other, new Chooses(open: path), _windows, () => { }, () => { }, () => { }).RestoreBackup();

        SqliteConnection.ClearAllPools();
        Assert.True(DatabaseBackup.ApplyPendingRestore(other).Restored);
        var folder = Path.Combine(_root, "otra-compu", "medios");
        var media = new MediaRepository(other).GetAll().ToDictionary(item => item.Name);
        Assert.Equal(Bytes(700, 3), File.ReadAllBytes(media["fondo"].Path));
        Assert.Equal(Bytes(900, 4), File.ReadAllBytes(media["Canción"].Path));
        Assert.StartsWith(folder, media["Canción"].Path);
        Assert.Equal(["Cuán grande es Él"], Titles(other));
        Assert.Empty(LibraryPackage.MissingFiles(other));
    }

    // ── The files that are missing ──────────────────────────────────────

    [Fact]
    public void Right_after_a_restore_nothing_is_said_when_nothing_is_missing()
    {
        Assert.False(Create(new Chooses()).FindMissingFiles(afterRestore: true));
        Assert.Empty(_notices.Asked);
    }

    [Fact]
    public void Right_after_a_restore_the_missing_files_are_offered_and_found_in_a_folder()
    {
        AddMedia(_db, "fondo", "Fondos", FondoEnWindows);
        var found = MakeFile(Path.Combine("pendrive", "adentro"), "fondo.jpg", 10);
        _notices.Yes();

        Assert.True(Create(new Chooses(folder: Path.Combine(_root, "pendrive"))).FindMissingFiles(afterRestore: true));

        var question = _notices.Asked[0];
        Assert.Equal("Faltan archivos de la copia", question.Title);
        Assert.Equal(["Ahora no", "Buscar en una carpeta…"], question.Buttons);
        Assert.Contains("    • fondo.jpg", question.Message);
        Assert.Equal([("Buscar archivos que faltan", $"Buscando en «{Path.Combine(_root, "pendrive")}»…")], _windows.Progress);
        Assert.Equal("Listo", _notices.Asked[^1].Title);
        Assert.Equal(found, Assert.Single(new MediaRepository(_db).GetAll()).Path);
    }

    [Fact]
    public void The_missing_files_are_found_by_name_whatever_way_the_accents_were_written()
    {
        AddMedia(_db, "Canción", "Fondos", @"C:\Users\Iglesia\Música\Canción.mp4", MediaType.Video);
        // On the Mac's disk the name comes back with the accent apart.
        var found = MakeFile("pendrive", $"{CancionMac}.mp4", 10);
        _notices.Yes();

        Assert.True(Create(new Chooses(folder: Path.Combine(_root, "pendrive"))).FindMissingFiles());

        Assert.Equal(found, Assert.Single(new MediaRepository(_db).GetAll()).Path);
    }
}
