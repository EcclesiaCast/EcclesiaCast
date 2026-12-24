using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Data;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>The programs songs can be brought over from.</summary>
public enum SongImportSource { ProPresenter, EasyWorship, Holyrics, PowerPoint }

/// <summary>One song to bring over; <paramref name="Path"/> is its file, when it has one.</summary>
public sealed record SongImportItem(string Label, string? Path, Func<Song> Load);

/// <summary>
/// A library with its tick box, bound to the list. With <paramref name="single"/>
/// the row is one song (Holyrics), and its name is just the title.
/// </summary>
public sealed partial class SongLibraryRow(
    string title, string detail, int songCount, int cloudOnlyCount, Func<List<SongImportItem>> items,
    bool single = false)
    : ObservableObject
{
    /// <summary>The song as it came out, for the eye button; null when the row has none to show.</summary>
    public Song? Preview { get; init; }

    public bool HasPreview => Preview is not null;

    /// <summary>A row with no song (a presentation without text) says why, but cannot be ticked.</summary>
    public bool CanSelect => songCount > 0;

    public string Name => single ? title : cloudOnlyCount > 0
        ? $"{title}  ·  {songCount} canción(es)  ·  ☁ {cloudOnlyCount} sin descargar"
        : $"{title}  ·  {songCount} canción(es)";

    public string Detail => detail;

    public int SongCount => songCount;

    public int CloudOnlyCount => cloudOnlyCount;

    /// <summary>Folder the library lives in, also what tells two libraries apart.</summary>
    public string Folder => detail;

    internal Func<List<SongImportItem>> Items => items;

    [ObservableProperty]
    private bool _selected = songCount > 0;
}

/// <summary>
/// Backs the window that brings songs over from another program (ProPresenter,
/// EasyWorship or Holyrics) without asking the operator to hunt for files: the
/// operator picks the program, this looks where that one keeps its libraries,
/// lists what it found with the song count, and imports the ticked ones in one
/// go. The folders it looks in come from <see cref="IPlatformPaths"/>.
/// Holyrics encrypts its library, so its songs come from the .json or .txt
/// files that Holyrics itself saves (Canción → Exportar), which work on its
/// free plan.
/// </summary>
public sealed partial class SongImportViewModel : ObservableObject
{
    private readonly SongSaver _songSaver;
    private readonly IPlatformPaths _paths;
    private readonly Dictionary<SongImportSource, List<SongLibraryRow>> _rows = new()
    {
        [SongImportSource.ProPresenter] = [],
        [SongImportSource.EasyWorship] = [],
        [SongImportSource.Holyrics] = [],
        [SongImportSource.PowerPoint] = [],
    };
    private readonly Dictionary<SongImportSource, string> _roots = new()
    {
        [SongImportSource.ProPresenter] = string.Empty,
        [SongImportSource.EasyWorship] = string.Empty,
        [SongImportSource.Holyrics] = string.Empty,
        [SongImportSource.PowerPoint] = string.Empty,
    };

    /// <summary>Why the last Holyrics file could not be read; empty when it could.</summary>
    private string _holyricsError = string.Empty;

    private readonly PlatformSystem _system;

    public SongImportViewModel(SongSaver songSaver, IPlatformPaths paths, PlatformSystem system = PlatformSystem.Windows)
    {
        _songSaver = songSaver;
        _paths = paths;
        _system = system;
    }

    /// <summary>What the system calls the window of a folder.</summary>
    private string FileBrowser => _system == PlatformSystem.Mac ? "el Finder" : "el Explorador";

    /// <summary>The button under the OneDrive warning.</summary>
    public string OpenFolderText => $"Abrir la carpeta en {FileBrowser}";

    /// <summary>The program chosen.</summary>
    public SongImportSource Source { get; private set; } = SongImportSource.ProPresenter;

    /// <summary>True once both programs were looked for: before that, choosing one does nothing.</summary>
    public bool Discovered { get; private set; }

    /// <summary>How many songs were actually added (0 if cancelled).</summary>
    public int Imported { get; private set; }

    /// <summary>Line for the operator's status bar.</summary>
    public string Summary { get; private set; } = string.Empty;

    /// <summary>The libraries found for the program chosen.</summary>
    public List<SongLibraryRow> Rows => _rows[Source];

    public string SourceName => NameOf(Source);

    private static string NameOf(SongImportSource source) => source switch
    {
        SongImportSource.ProPresenter => "ProPresenter",
        SongImportSource.EasyWorship => "EasyWorship",
        SongImportSource.Holyrics => "Holyrics",
        _ => "PowerPoint",
    };

    /// <summary>The heading above the list.</summary>
    public string ListTitle =>
        IsFromFiles ? "CANCIONES ENCONTRADAS" : "BIBLIOTECAS ENCONTRADAS";

    /// <summary>The PowerPoint choice has its own panel, to open presentations, and no «Elegir carpeta…».</summary>
    public bool IsPowerPoint => Source == SongImportSource.PowerPoint;

    /// <summary>Holyrics and PowerPoint list songs from files the operator picks, one row each.</summary>
    public bool IsFromFiles => IsHolyrics || IsPowerPoint;

    [ObservableProperty]
    private string _headerText = "Buscando…";

    [ObservableProperty]
    private string _rootText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ImportEnabled))]
    private bool _canImport;

    /// <summary>The «Importar» button: there is something to bring over and it is not being brought.</summary>
    public bool ImportEnabled => CanImport && !IsImporting;

    /// <summary>False while songs are being brought over: closing then would leave it half done unseen.</summary>
    public bool CanClose => !IsImporting || _finished;

    /// <summary>The import ran to its end; <see cref="IsImporting"/> stays on until the window goes.</summary>
    private bool _finished;

    /// <summary>The Holyrics choice has its own panel, to open files, and no «Elegir carpeta…».</summary>
    public bool IsHolyrics => Source == SongImportSource.Holyrics;

    [ObservableProperty]
    private string _browseTip = string.Empty;

    [ObservableProperty]
    private bool _cloudWarningVisible;

    [ObservableProperty]
    private string _cloudWarningText = string.Empty;

    /// <summary>True from the moment the import starts: nothing else can be changed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ImportEnabled), nameof(CanClose))]
    private bool _isImporting;

    [ObservableProperty]
    private string _progressText = string.Empty;

    [ObservableProperty]
    private bool _progressIndeterminate;

    [ObservableProperty]
    private double _progressMaximum = 1;

    [ObservableProperty]
    private double _progressValue;

    // ── Discovery ────────────────────────────────────────────────

    /// <summary>
    /// Looks for both programs, so each choice says how much it found. Returns
    /// the one to open first: the one that has songs, and with several,
    /// ProPresenter as always.
    /// </summary>
    public SongImportSource DiscoverAll()
    {
        DiscoverProPresenter();
        DiscoverEasyWorship();
        Discovered = true;

        return Total(SongImportSource.ProPresenter) == 0 && Total(SongImportSource.EasyWorship) > 0
            ? SongImportSource.EasyWorship
            : SongImportSource.ProPresenter;
    }

    private int Total(SongImportSource source) => _rows[source].Sum(r => r.SongCount);

    /// <summary>«ProPresenter  ·  12»: the name of the program with how many songs it has, if any.</summary>
    public string ChoiceLabel(SongImportSource source)
    {
        var name = NameOf(source);
        return Total(source) > 0 ? $"{name}  ·  {Total(source)}" : name;
    }

    private void DiscoverProPresenter()
    {
        var roots = ProPresenterLocator.FindRoots(_paths.DocumentFolders);
        foreach (var root in roots)
        {
            foreach (var library in ProPresenterLocator.ReadLibraries(root))
                _rows[SongImportSource.ProPresenter].Add(ProPresenterRow(library));
        }

        _roots[SongImportSource.ProPresenter] = string.Join("\n", roots);
    }

    private void DiscoverEasyWorship()
    {
        var libraries = EasyWorshipDatabase.FindLibraries(_paths.SoftouchFolder);
        foreach (var folder in libraries)
            AddEasyWorship(folder);

        _roots[SongImportSource.EasyWorship] = string.Join("\n", libraries);
    }

    private static SongLibraryRow ProPresenterRow(ProPresenterLibrary library) => new(
        library.Name, library.Path, library.SongCount, library.CloudOnlyCount,
        () => library.SongFiles
            .Select(path => new SongImportItem(
                Path.GetFileNameWithoutExtension(path), path,
                () => ProPresenterImporter.FromFile(Path.GetFileName(path), File.ReadAllBytes(path))))
            .ToList());

    private void AddEasyWorship(string folder)
    {
        if (_rows[SongImportSource.EasyWorship].Any(r => string.Equals(r.Folder, folder, StringComparison.OrdinalIgnoreCase)))
            return;

        if (EasyWorshipDatabase.FindFiles(folder) is not { } files)
            return;

        // «Easyworship · Default»: the folder above the version one is the profile. The version
        // folder (v6.1) names the format of the data, not the program: EasyWorship 8 keeps its
        // songs in a folder called v6.1, so it is left out of the name.
        var profile = Directory.GetParent(folder)?.Parent?.Parent;
        var title = profile?.Parent is { } product ? $"{product.Name} · {profile.Name}" : Path.GetFileName(folder);

        _rows[SongImportSource.EasyWorship].Add(new SongLibraryRow(
            title, folder, EasyWorshipDatabase.CountSongs(files.Songs), 0,
            () =>
            {
                // The words are read here, when importing, not while listing.
                var songs = EasyWorshipDatabase.ReadSongs(files.Songs, files.Words, out var bad);
                var items = songs
                    .Select(song => new SongImportItem(song.Title, null, () => song))
                    .ToList();
                for (var i = 0; i < bad; i++)
                    items.Add(new SongImportItem("(canción ilegible)", null, () => throw new InvalidDataException("Fila ilegible de EasyWorship")));
                return items;
            }));
    }

    // ── What the window shows for the program chosen ─────────────

    /// <summary>The operator chose a program (ignored until both were looked for).</summary>
    public void SelectSource(SongImportSource source)
    {
        if (!Discovered)
            return;

        Source = source;
        ShowSource();
    }

    /// <summary>Fills the texts for the chosen program with what was found.</summary>
    private void ShowSource()
    {
        var total = Total(Source);
        if (Source == SongImportSource.Holyrics)
        {
            ShowHolyrics(total);
        }
        else if (Source == SongImportSource.PowerPoint)
        {
            ShowPowerPoint(total);
        }
        else if (Rows.Count == 0)
        {
            HeaderText = $"No encontré {SourceName} en esta computadora.";
            RootText = Source == SongImportSource.ProPresenter
                ? "Si tus canciones están en otra carpeta (un disco externo, una copia de otra máquina), "
                  + "buscala con «Elegir carpeta…». Sirve tanto la carpeta ProPresenter entera como una "
                  + "biblioteca suelta llena de archivos .pro."
                : "Si tus canciones están en otra carpeta (una copia, otra computadora), buscala con "
                  + "«Elegir carpeta…»: la que tiene los archivos Songs.db y SongWords.db "
                  + "(en EasyWorship es «Databases\\Data»).";
            CanImport = false;
        }
        else
        {
            HeaderText = total > 0
                ? $"Encontré {total} canción(es) en {Rows.Count} biblioteca(s) de {SourceName}. ¿Las importo todas?"
                : $"Encontré {SourceName}, pero sus bibliotecas están vacías.";
            RootText = _roots[Source];
            CanImport = total > 0;
        }

        BrowseTip = Source == SongImportSource.ProPresenter
            ? "Si tus canciones están en otro lado (un disco externo, una copia), elegí la carpeta a mano"
            : "Si tus canciones están en otro lado (una copia, otra computadora), elegí la carpeta que tiene Songs.db y SongWords.db";
        ShowCloudWarning();
    }

    /// <summary>What the window says for PowerPoint: the songs read, or how to pick the presentations.</summary>
    private void ShowPowerPoint(int total)
    {
        if (Rows.Count == 0)
        {
            HeaderText = Textos.Canciones_Importar_PowerPoint_Elegi;
            RootText = Textos.Canciones_Importar_PowerPoint_Como;
        }
        else
        {
            HeaderText = total > 0
                ? string.Format(Textos.Canciones_Importar_PowerPoint_Encontre, total)
                : Textos.Canciones_Importar_PowerPoint_SinLetra;
            RootText = _roots[SongImportSource.PowerPoint];
        }

        CanImport = total > 0;
    }

    /// <summary>The dialog that asks for the presentations with the songs (several at once).</summary>
    public static OpenFileRequest PowerPointFilesRequest() => new(
        Textos.Canciones_Importar_PowerPoint_Dialogo,
        [
            new FileFilter(
                Textos.Canciones_Importar_PowerPoint_Filtro,
                [.. PowerPointSongImporter.OpenXmlExtensions.Concat(PowerPointSongImporter.OldExtensions).Select(e => "*" + e)]),
        ]);

    /// <summary>
    /// Reads the chosen presentations and lists one song for each, so the
    /// operator can look at them before importing. The ones that gave no song
    /// stay in the list too, saying why, so none goes missing in silence.
    /// </summary>
    public async Task ReadPowerPointFilesAsync(IReadOnlyList<string> chosen)
    {
        if (IsImporting || chosen.Count == 0)
            return;

        var paths = chosen.Order(StringComparer.CurrentCultureIgnoreCase).ToList();
        IsImporting = true;
        ProgressText = paths.Count == 1
            ? Textos.Canciones_Importar_PowerPoint_Leyendo
            : string.Format(Textos.Canciones_Importar_PowerPoint_LeyendoVarias, paths.Count);
        ProgressIndeterminate = true;

        // Only the old format goes through PowerPoint, and only that can be slow.
        using var cancel = new CancellationTokenSource();
        _deckReading = cancel;
        CanCancelDecks = PlatformServices.Decks is not null && paths.Any(p =>
            PowerPointSongImporter.OldExtensions.Contains(Path.GetExtension(p).ToLowerInvariant()));

        try
        {
            // Off the screen's thread: PowerPoint, needed for the old .ppt, is slow to answer.
            // Cancelled, the window is given back at once; the reader deletes its copies when PowerPoint ends.
            var found = await Task.Run(() => PowerPointSongReader.Read(paths, cancel.Token))
                .WaitAsync(cancel.Token);

            _rows[SongImportSource.PowerPoint].Clear();
            _rows[SongImportSource.PowerPoint].AddRange(found.Select(PowerPointRow));
            _roots[SongImportSource.PowerPoint] = paths.Count == 1
                ? paths[0]
                : string.Format(Textos.Canciones_Importar_PowerPoint_Varias, paths.Count);
            Log.Information("PowerPoint: {Count} presentaciones, {Songs} con letra",
                found.Count, Total(SongImportSource.PowerPoint));
        }
        catch (OperationCanceledException)
        {
            Log.Information("PowerPoint: se canceló la lectura de las presentaciones");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "No se pudieron leer las presentaciones");
            Notice.Show(Textos.Canciones_Importar_PowerPoint_ErrorTexto,
                Textos.Canciones_Importar_PowerPoint_ErrorTitulo, NoticeKind.Warning);
        }
        finally
        {
            _deckReading = null;
            CanCancelDecks = false;
            IsImporting = false;
        }

        ShowSource();
    }

    private CancellationTokenSource? _deckReading;

    /// <summary>True while PowerPoint is reading old presentations, which can be cancelled.</summary>
    [ObservableProperty]
    private bool _canCancelDecks;

    public void CancelDecks() => _deckReading?.Cancel();

    private static SongLibraryRow PowerPointRow(PowerPointSong found)
    {
        var file = Path.GetFileName(found.Path);
        if (found.Song is not { Sections.Count: > 0 } song)
            return new SongLibraryRow(file, found.Problem ?? Textos.Canciones_Importar_PowerPoint_SinTexto, 0, 0, () => [], single: true);

        var title = song.Artist.Length > 0 ? $"{song.Title}  ·  {song.Artist}" : song.Title;
        return new SongLibraryRow(
            title, string.Format(Textos.Canciones_Importar_PowerPoint_Detalle, file, song.Sections.Count), 1, 0,
            () => [new SongImportItem(song.Title, found.Path, () => song)],
            single: true)
        {
            Preview = song,
        };
    }

    /// <summary>What the window says for Holyrics: the songs read, or how to get them.</summary>
    private void ShowHolyrics(int total)
    {
        if (Rows.Count > 0)
        {
            HeaderText = total > 0
                ? $"Encontré {total} canción(es) en Holyrics. Marcá las que querés importar."
                : "Ese archivo no tiene canciones.";
            RootText = _roots[SongImportSource.Holyrics];
            CanImport = total > 0;
            return;
        }

        HeaderText = _holyricsError.Length > 0
            ? _holyricsError
            : "Elegí los archivos que guardaste desde Holyrics.";
        RootText =
            "Holyrics guarda sus canciones cifradas, así que se traen desde un archivo que Holyrics mismo guarda:\n"
            + "1. En Holyrics, entrá en Canción → Exportar → «Exportación en lote…».\n"
            + "2. Elegí las canciones (la flecha → las pasa a la derecha), tipo JSON, y tocá Guardar.\n"
            + "3. Acá abajo tocá «Abrir archivos…» y elegí ese archivo.\n"
            + "También sirven los .json y .txt de una sola canción (Archivo → Guardar → Canción).";
        CanImport = false;
    }

    /// <summary>
    /// The dialog that asks for the files saved from Holyrics. It opens in
    /// C:\Holyrics, where Holyrics lives and saves its exports; if that is
    /// not there, in Documents.
    /// </summary>
    public OpenFileRequest HolyricsFilesRequest() => new(
        "Canciones guardadas desde Holyrics",
        [new FileFilter("Canciones de Holyrics (*.json;*.txt)", ["*.json", "*.txt"])])
    {
        InitialDirectory = _system == PlatformSystem.Windows && Directory.Exists(@"C:\Holyrics")
            ? @"C:\Holyrics"
            : _paths.DocumentFolders.FirstOrDefault(),
    };

    /// <summary>
    /// The way in for the free Holyrics: files saved from its «Guardar» or
    /// «Exportación en lote» (.json or .txt) are read and listed, one row per
    /// song, and the lists and texts are left up to date.
    /// </summary>
    public void ReadHolyricsFiles(IReadOnlyList<string> paths)
    {
        if (IsImporting || paths.Count == 0)
            return;

        var found = new List<(Song Song, string File)>();
        var failed = new List<string>();
        foreach (var path in paths)
        {
            try
            {
                foreach (var song in HolyricsImporter.FromFile(path))
                    found.Add((song, Path.GetFileName(path)));
            }
            catch (Exception ex) when (ex is HolyricsException or IOException or UnauthorizedAccessException)
            {
                Log.Warning(ex, "No se pudo leer {File}", path);
                failed.Add(Path.GetFileName(path));
            }
        }

        _holyricsError = found.Count == 0
            ? "No encontré canciones en ese archivo. Tiene que ser un .json o .txt guardado desde Holyrics."
            : string.Empty;

        if (found.Count > 0)
        {
            var detail = paths.Count == 1
                ? $"Archivo de Holyrics: {Path.GetFileName(paths[0])}"
                : $"{paths.Count} archivos de Holyrics";
            if (failed.Count > 0)
                detail += $"  ·  no se pudo leer: {string.Join(", ", failed)}";

            // One row per song, each with its own tick box, so the operator picks which come over.
            _rows[SongImportSource.Holyrics].Clear();
            foreach (var (song, file) in found)
            {
                var one = song;
                _rows[SongImportSource.Holyrics].Add(new SongLibraryRow(
                    one.Title, file, 1, 0,
                    () => [new SongImportItem(one.Title, null, () => one)],
                    single: true));
            }

            _roots[SongImportSource.Holyrics] = detail;
            Log.Information("Holyrics: {Count} canciones leídas de archivos", found.Count);
        }

        ShowSource();
    }

    /// <summary>The text of the dialog that asks for a folder.</summary>
    public string BrowseTitle => Source == SongImportSource.ProPresenter
        ? "Carpeta de ProPresenter (o una biblioteca suelta)"
        : "Carpeta de EasyWorship con Songs.db y SongWords.db (Databases\\Data)";

    /// <summary>
    /// Warns when the songs are OneDrive placeholders. Without this the import
    /// looks like it works — the files are listed, the progress bar runs — and
    /// every single read fails, which is exactly what happened the first time
    /// this was used for real. Only ProPresenter's are plain files in a folder.
    /// </summary>
    private void ShowCloudWarning()
    {
        var cloudOnly = Source == SongImportSource.ProPresenter ? Rows.Sum(r => r.CloudOnlyCount) : 0;
        if (cloudOnly == 0)
        {
            CloudWarningVisible = false;
            return;
        }

        CloudWarningVisible = true;
        CloudWarningText =
            $"{cloudOnly} de esas canciones están en OneDrive y todavía no bajaron a esta computadora. "
            + "Así como están no se pueden leer.\n\n"
            + $"Abrí la carpeta en {FileBrowser}, hacé clic derecho sobre ella y elegí "
            + "«Conservar siempre en este dispositivo». Esperá a que termine de bajar "
            + "(el ícono pasa de nube ☁ a tilde verde ✓) y volvé a intentar.";
    }

    // ── A folder chosen by hand ──────────────────────────────────

    /// <summary>
    /// The operator chose a folder to look in. True when it held something
    /// (the lists and the texts are then up to date); false after a notice
    /// when it did not.
    /// </summary>
    public bool Browse(string folder)
    {
        var added = Source == SongImportSource.ProPresenter ? BrowseProPresenter(folder) : BrowseEasyWorship(folder);
        if (!added)
            return false;

        _roots[Source] = folder;
        ShowSource();
        HeaderText = $"{Total(Source)} canción(es) en {Rows.Count} biblioteca(s). ¿Las importo todas?";
        return true;
    }

    /// <summary>Either the ProPresenter root (which holds Libraries) or one library.</summary>
    private bool BrowseProPresenter(string folder)
    {
        var libraries = ProPresenterLocator.ReadLibraries(folder);
        if (libraries.Count == 0)
        {
            var single = ProPresenterLocator.ReadFolder(folder);
            if (single.SongCount == 0)
            {
                Notice.Show("En esa carpeta no hay archivos .pro de ProPresenter.");
                return false;
            }
            libraries = [single];
        }

        foreach (var library in libraries)
        {
            if (Rows.Any(r => string.Equals(r.Folder, library.Path, StringComparison.OrdinalIgnoreCase)))
                continue;
            Rows.Add(ProPresenterRow(library));
        }

        return true;
    }

    private bool BrowseEasyWorship(string folder)
    {
        if (EasyWorshipDatabase.FindFiles(folder) is null)
        {
            Notice.Show("En esa carpeta no están los archivos Songs.db y SongWords.db de EasyWorship.");
            return false;
        }

        AddEasyWorship(folder);
        return true;
    }

    /// <summary>The first library that has undownloaded songs, or else the first one; null when it is not there to open.</summary>
    public string? FolderToOpen()
    {
        var folder = Rows.FirstOrDefault(r => r.CloudOnlyCount > 0)?.Folder ?? Rows.FirstOrDefault()?.Folder;
        return folder is null || !Directory.Exists(folder) ? null : folder;
    }

    public void SetAll(bool selected)
    {
        foreach (var row in Rows)
            row.Selected = selected && row.SongCount > 0;
    }

    // ── Import ───────────────────────────────────────────────────

    /// <summary>
    /// Imports the songs of the ticked libraries. <paramref name="repaint"/>
    /// lets the window draw between songs (it runs on the screen's thread,
    /// because the repository is not safe to hit from another one). False
    /// when no library was ticked (it said so); true when it finished, even
    /// if nothing came through (it said that too).
    /// </summary>
    public async Task<bool> ImportAsync(Func<Task> repaint)
    {
        var chosen = Rows.Where(r => r.Selected).ToList();
        if (chosen.Count == 0)
        {
            Notice.Show(IsFromFiles
                ? "Marcá al menos una canción."
                : "Marcá al menos una biblioteca.");
            return false;
        }

        IsImporting = true;
        ProgressText = $"Leyendo las bibliotecas de {SourceName}…";
        ProgressIndeterminate = true;

        await repaint();

        var items = new List<SongImportItem>();
        var unreadableLibraries = 0;
        foreach (var row in chosen)
        {
            try
            {
                items.AddRange(row.Items());
            }
            catch (Exception ex) when (ex is InvalidDataException or Microsoft.Data.Sqlite.SqliteException or IOException)
            {
                Log.Error(ex, "No se pudo leer la biblioteca de {Source} {Path}", SourceName, row.Folder);
                unreadableLibraries++;
            }
        }

        ProgressIndeterminate = false;
        ProgressMaximum = Math.Max(1, items.Count);

        // Titles are matched in memory by the saver: asking the database once
        // per song turns a 300-song import into 300 round trips. A repeated
        // title is asked about, with a box to answer the same for the rest.
        var session = _songSaver.Begin(several: true);

        int imported = 0, replaced = 0, skipped = 0, discarded = 0, failed = unreadableLibraries, cloudOnly = 0;

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            ProgressValue = i + 1;
            ProgressText = $"Importando {i + 1} de {items.Count}: {item.Label}";

            // Let the window repaint between songs.
            await repaint();

            try
            {
                var song = item.Load();

                if (song.Sections.Count == 0)
                {
                    Log.Warning("{Source} sin texto: {Label}", SourceName, item.Path ?? item.Label);
                    skipped++;
                    continue;
                }

                switch (session.Save(song).Result)
                {
                    case SongSaveResult.Replaced: replaced++; break;
                    case SongSaveResult.Discarded: discarded++; break;
                    default: imported++; break;
                }
            }
            catch (IOException ex) when (item.Path is not null && ProPresenterLocator.IsCloudOnly(item.Path))
            {
                // The file is a OneDrive placeholder and nothing downloaded it.
                Log.Warning(ex, "Canción sólo en la nube: {Path}", item.Path);
                cloudOnly++;
                failed++;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Falló la importación de {Label}", item.Path ?? item.Label);
                failed++;
            }
        }

        Imported = imported + replaced;

        var parts = new List<string> { $"{imported} canciones importadas de {SourceName}" };
        if (replaced > 0)
            parts.Add($"{replaced} reemplazadas");
        if (discarded > 0)
            parts.Add($"{discarded} descartadas por repetidas");
        if (skipped > 0)
            parts.Add($"{skipped} omitidas (vacías)");
        if (failed > 0)
            parts.Add($"{failed} con error (ver el log)");
        Summary = string.Join(" · ", parts) + ".";

        Log.Information(
            "Importación de {Source}: {Imported} importadas, {Replaced} reemplazadas, {Discarded} descartadas, {Skipped} omitidas, {Failed} con error ({Cloud} sólo en la nube)",
            SourceName, imported, replaced, discarded, skipped, failed, cloudOnly);

        // Nothing came through: say so out loud instead of leaving a line in
        // the status bar that is easy to miss and looks like success.
        if (imported + replaced == 0)
        {
            var reason = cloudOnly > 0
                ? $"Las {cloudOnly} canciones están en OneDrive y todavía no bajaron a esta computadora.\n\n"
                  + $"Abrí la carpeta en {FileBrowser}, clic derecho sobre ella → «Conservar siempre en "
                  + "este dispositivo», esperá a que termine de bajar y volvé a intentar."
                : discarded > 0 && discarded + skipped == items.Count
                    ? "Todas ya estaban en tu biblioteca y las descartaste."
                    : "No se pudo leer ninguna. El detalle está en el registro de la aplicación.";

            Notice.Show(reason, "No se importó ninguna canción", NoticeKind.Warning);
        }

        _finished = true;
        return true;
    }
}
