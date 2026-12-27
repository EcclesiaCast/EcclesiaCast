using EcclesiaCast.Core.IO;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;
using Serilog;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The operator's side of backups, step by step as WPF's BackupDialogService
/// does it (tanda 28o): a copy is a package with the library and, if the
/// operator wants, the pictures, videos and music it uses; restoring one can
/// bring all of it or some kinds, added to what is here or in its place, and
/// what is already here by the same name is asked about. All of it is left
/// waiting beside the library and swapped in on the next start, so a restore
/// that is cancelled or fails leaves the library as it was.
///
/// What belongs to each system comes from outside: its windows, how the
/// program is opened again, how it stays quiet while it closes and how it is
/// closed.
/// </summary>
/// <param name="relaunch">Opens the program again; throws when it cannot.</param>
/// <param name="beQuiet">No farewell question on the way out.</param>
public sealed class BackupDialog(
    string dbPath, IDialogs dialogs, IBackupWindows windows, Action relaunch, Action beQuiet, Action shutdown) : IBackupDialog
{
    public void SaveBackup()
    {
        IReadOnlyList<LibraryFile> files;
        int missing;
        try
        {
            files = LibraryPackage.ReferencedFiles(dbPath);
            missing = LibraryPackage.MissingFiles(dbPath).Count;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "No se pudo leer qué archivos usa la biblioteca");
            Notice.Show(ex.Message, Textos.Copias_Guardar_NoSePudoPreparar, NoticeKind.Error);
            return;
        }

        var choose = new BackupExportViewModel(files, missing);
        if (!windows.ChooseFiles(choose))
            return;
        var chosen = choose.ChosenFiles;

        var destination = dialogs.SaveFile(new SaveFileRequest(
            Textos.Copias_Guardar_Titulo,
            [new FileFilter(Textos.Copias_Guardar_Filtro, ["*.ecbackup"]), AllFiles])
        {
            FileName = DatabaseBackup.SuggestedFileName(DateTimeOffset.Now),
            AddExtension = true,
            DefaultExtension = ".ecbackup",
        });

        if (destination is null)
            return;

        PackageResult? result = null;
        var finished = windows.RunWithProgress(
            Textos.Copias_Guardar_Progreso,
            chosen.Count == 0 ? Textos.Copias_Guardar_ProgresoBiblioteca : Textos.Copias_Guardar_ProgresoConArchivos,
            (progress, cancellation) => result = LibraryPackage.Create(dbPath, destination, chosen, progress, cancellation),
            out var error);

        if (error is not null)
        {
            Log.Error(error, "No se pudo guardar la copia en {Path}", destination);
            Notice.Show(error.Message, Textos.Copias_Guardar_NoSePudo, NoticeKind.Error);
            return;
        }

        if (!finished || result is null)
            return;

        var size = new FileInfo(destination).Length;
        Log.Information("Copia de seguridad guardada en {Path} con {Files} archivos", destination, result.FilesIncluded);

        var skipped = result.Skipped.Count switch
        {
            0 => "",
            1 => "\n\n" + string.Format(Textos.Copias_Guardar_NoSeLeyoUno, PortablePath.FileName(result.Skipped[0])),
            var n => "\n\n" + string.Format(Textos.Copias_Guardar_NoSeLeyeronVarios, n, PortablePath.FileName(result.Skipped[0])),
        };

        Notice.Show(
            string.Format(Textos.Copias_Guardar_QuedoEn, destination, BackupExportViewModel.FormatSize(size))
            + skipped
            + "\n\n" + Textos.Copias_Guardar_GuardalaAfuera,
            Textos.Copias_Guardar_Guardada);
    }

    public void RestoreBackup()
    {
        var file = dialogs.OpenFile(new OpenFileRequest(
            Textos.Copias_Restaurar_Titulo,
            [new FileFilter(Textos.Copias_Restaurar_Filtro, ["*.ecbackup", "*.db"]), AllFiles]));

        if (file is null)
            return;

        var isPackage = LibraryPackage.IsPackage(file);

        // The copy's library is read from a temporary copy brought up to date
        // (it may come from an older version): the file the operator chose is
        // never touched.
        var temporary = Path.Combine(Path.GetTempPath(), $"ecclesiacast-revisar-{Guid.NewGuid():N}.db");
        var previews = Path.Combine(Path.GetTempPath(), $"ecclesiacast-vistas-{Guid.NewGuid():N}");
        try
        {
            ChooseAndRestore(file, isPackage, temporary, previews);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            foreach (var leftover in new[] { temporary, temporary + "-wal", temporary + "-shm" })
                try { File.Delete(leftover); } catch (IOException) { }
            try { if (Directory.Exists(previews)) Directory.Delete(previews, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private void ChooseAndRestore(string file, bool isPackage, string temporary, string previews)
    {
        LibraryContents contents;
        IReadOnlyList<PackageFileInfo> packageFiles = [];
        try
        {
            var readable = isPackage
                ? ExtractDatabase(file, temporary)
                : CopyTo(file, temporary);

            if (!readable || DatabaseBackup.Inspect(temporary) is null)
            {
                NotACopy();
                return;
            }

            if (DatabaseBackup.IsFromANewerVersion(temporary, dbPath))
            {
                Notice.Show(Textos.Copias_Restaurar_MasNueva, kind: NoticeKind.Warning);
                return;
            }

            LibraryMerge.BringUpToDate(temporary);
            if (isPackage)
                packageFiles = LibraryPackage.Files(file);
            contents = LibraryMerge.Describe(temporary, packageFiles.Count(item => !item.Poster));
        }
        catch (Exception ex)
        {
            Log.Error(ex, "No se pudo revisar la copia {Path}", file);
            Notice.Show(ex.Message, Textos.Copias_Restaurar_NoSePudoLeer, NoticeKind.Error);
            return;
        }

        var choose = new BackupRestoreViewModel(contents, contents.Files > 0);
        if (!windows.ChooseWhatToRestore(choose))
            return;

        var selection = choose.Selection;
        var mode = choose.Mode;

        // Everything, in place of everything: the whole file, as always.
        if (mode == RestoreMode.Replace && selection.IsEverything(contents))
        {
            if (!Notice.Confirm(
                    Textos.Copias_Restaurar_ReemplazarTodoPregunta,
                    Textos.Copias_Restaurar_ReemplazarTodo, Textos.Copias_Restaurar_AhoraNo,
                    Textos.Copias_Restaurar_TituloPregunta, destructive: true))
                return;

            ReplaceEverything(file, isPackage, contents.Files);
            return;
        }

        IReadOnlyList<RestoreConflict>? conflicts = null;
        if (mode == RestoreMode.Replace)
        {
            if (!Notice.Confirm(
                    string.Format(Textos.Copias_Restaurar_ReemplazarPartePregunta,
                        string.Join("\n", choose.ChosenTitles.Select(title => $"    • {title}"))),
                    Textos.Copias_Restaurar_Reemplazar, Textos.Copias_Restaurar_AhoraNo,
                    Textos.Copias_Restaurar_TituloParte, destructive: true))
                return;
        }
        else
        {
            try
            {
                conflicts = LibraryMerge.FindConflicts(dbPath, temporary, selection, packageFiles);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "No se pudo comparar la copia {Path} con la biblioteca", file);
                Notice.Show(ex.Message, Textos.Copias_Restaurar_NoSePudoLeer, NoticeKind.Error);
                return;
            }

            if (conflicts.Count > 0
                && !windows.DecideConflicts(new BackupConflictsViewModel(conflicts, Previews(file, isPackage, conflicts, previews))))
                return;
        }

        MergeResult? result = null;
        var finished = windows.RunWithProgress(
            Textos.Copias_Restaurar_TituloPregunta,
            mode == RestoreMode.Merge ? Textos.Copias_Restaurar_Sumando : Textos.Copias_Restaurar_Preparando,
            (progress, cancellation) => result = LibraryMerge.StageMerge(
                isPackage ? file : null, temporary, dbPath, LibraryPackage.RestoredFilesFolder(dbPath),
                selection, mode, conflicts, progress, cancellation),
            out var error);

        if (error is not null)
        {
            Log.Error(error, "No se pudo preparar la restauración desde {Path}", file);
            Notice.Show(error.Message, Textos.Copias_Restaurar_NoSePudo, NoticeKind.Error);
            return;
        }

        if (!finished || result is null)
            return;

        Log.Information(
            "Restauración ({Mode}) preparada desde {Path}: {Added} nuevos, {Replaced} reemplazados, {Skipped} sin traer, {Files} archivos; reiniciando",
            mode, file, result.Added, result.Replaced, result.Skipped, result.FilesPlaced);
        Restart();
    }

    /// <summary>The copy's pictures of the conflicts, taken out to look at them.</summary>
    private static IReadOnlyDictionary<string, string> Previews(string file, bool isPackage,
        IReadOnlyList<RestoreConflict> conflicts, string folder)
    {
        var wanted = conflicts
            .Select(conflict => conflict.CopyPreviewOriginal)
            .OfType<string>()
            .ToList();
        try
        {
            if (isPackage)
                return LibraryPackage.ExtractFiles(file, wanted, folder);

            // A bare library: the pictures can only be where it remembers them.
            return wanted.Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase)
                .ToDictionary(path => path, path => path, StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Log.Warning(ex, "No se pudieron sacar las miniaturas de la copia");
            return new Dictionary<string, string>();
        }
    }

    /// <summary>A zip that cannot be opened is no copy: said as such, not as an error.</summary>
    private static bool ExtractDatabase(string file, string temporary)
    {
        try
        {
            return LibraryPackage.ExtractDatabase(file, temporary);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            Log.Warning(ex, "No se pudo abrir el paquete {Path}", file);
            return false;
        }
    }

    private static bool CopyTo(string file, string destination)
    {
        File.Copy(file, destination, overwrite: true);
        return true;
    }

    /// <summary>The whole copy in place of the whole library, as restores always did.</summary>
    private void ReplaceEverything(string file, bool isPackage, int fileCount)
    {
        if (isPackage)
        {
            var finished = windows.RunWithProgress(
                Textos.Copias_Restaurar_TituloPregunta,
                fileCount == 0 ? Textos.Copias_Restaurar_Preparando : Textos.Copias_Restaurar_Copiando,
                (progress, cancellation) => LibraryPackage.StageRestore(
                    file, dbPath, LibraryPackage.RestoredFilesFolder(dbPath), progress, cancellation),
                out var error);

            if (error is not null)
            {
                Log.Error(error, "No se pudo preparar la restauración desde {Path}", file);
                Notice.Show(error.Message, Textos.Copias_Restaurar_NoSePudoLeer, NoticeKind.Error);
                return;
            }

            if (!finished)
                return;
        }
        else
        {
            try
            {
                DatabaseBackup.StageRestore(file, dbPath);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "No se pudo preparar la restauración desde {Path}", file);
                Notice.Show(ex.Message, Textos.Copias_Restaurar_NoSePudoLeer, NoticeKind.Error);
                return;
            }
        }

        Log.Information("Restauración preparada desde {Path}; reiniciando", file);
        Restart();
    }

    private static void NotACopy() => Notice.Show(
        Textos.Copias_Restaurar_NoEsCopia, Textos.Copias_Restaurar_NoEsCopiaTitulo, NoticeKind.Warning);

    private static FileFilter AllFiles => new(Textos.Copias_TodosLosArchivos, ["*.*"]);

    public bool FindMissingFiles() => FindMissingFiles(afterRestore: false);

    /// <summary>
    /// «Buscar archivos que faltan…» (1.6.1): says how many files the library
    /// points at that are not on this computer and offers to look for them, by
    /// their name, in a folder and the ones inside it. Right after a restore it
    /// only speaks when something is missing. True when some were found.
    /// </summary>
    public bool FindMissingFiles(bool afterRestore)
    {
        IReadOnlyList<string> missing;
        try
        {
            missing = LibraryPackage.MissingFiles(dbPath);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "No se pudo revisar qué archivos faltan");
            return false;
        }

        if (missing.Count == 0)
        {
            if (!afterRestore)
                Notice.Show(Textos.Copias_Faltan_Ninguno, Textos.Copias_Faltan_NingunoTitulo);
            return false;
        }

        var examples = string.Join("\n", missing.Take(3).Select(path => $"    • {LibraryPackage.RememberedName(path)}"));
        if (!Notice.Confirm(Plural.Format(Textos.Copias_Faltan_Pregunta, missing.Count, examples),
                Textos.Copias_Faltan_Buscar,
                afterRestore ? Textos.Copias_Faltan_AhoraNo : Textos.Copias_Faltan_Cancelar,
                afterRestore ? Textos.Copias_Faltan_TituloDespues : Textos.Copias_Faltan_Titulo))
            return false;

        if (dialogs.PickFolder(Textos.Copias_Faltan_Donde) is not { } folder)
            return false;

        RelinkResult? result = null;
        var finished = windows.RunWithProgress(
            Textos.Copias_Faltan_Titulo,
            string.Format(Textos.Copias_Faltan_Buscando, folder),
            (_, cancellation) => result = LibraryPackage.Relink(dbPath, folder, cancellation),
            out var error);

        if (error is not null)
        {
            Log.Error(error, "Falló la búsqueda de archivos en {Folder}", folder);
            Notice.Show(error.Message, Textos.Copias_Faltan_NoSePudo, NoticeKind.Error);
            return false;
        }

        if (!finished || result is null)
            return false;

        Log.Information("Archivos que faltaban: {Found} encontrados, {Missing} siguen faltando", result.Found, result.StillMissing);
        Notice.Show(
            result.Found == 0
                ? Textos.Copias_Faltan_NoAparecieron
                : Plural.Format(Textos.Copias_Faltan_Encontre, result.Found, result.StillMissing),
            result.Found == 0 ? Textos.Copias_Faltan_NoAparecieronTitulo : Textos.Copias_Faltan_Listo,
            result.Found == 0 ? NoticeKind.Warning : NoticeKind.Info);
        return result.Found > 0;
    }

    /// <summary>
    /// The library is swapped in at startup, before anything opens it, so the
    /// program has to go around again for the restore to take effect.
    /// </summary>
    private void Restart()
    {
        try
        {
            relaunch();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "No se pudo relanzar EcclesiaCast; queda por cuenta del operador");
            Notice.Show(Textos.Copias_Restaurar_AbriloAMano, Textos.Copias_Restaurar_NoSeAbrioSolo);
        }

        beQuiet();
        shutdown();
    }
}
