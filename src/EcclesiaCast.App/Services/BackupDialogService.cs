using System.Diagnostics;
using System.IO;
using System.Windows;
using EcclesiaCast.App.Views;
using EcclesiaCast.Data.Persistence;
using Serilog;

namespace EcclesiaCast.App.Services;

/// <summary>
/// The operator's side of backups. Until now the answer to "how do I not lose
/// the songs" was "copy this file from a folder you have never opened", which
/// is not an answer for a volunteer.
///
/// A copy is a package with the library and, if the operator wants, the
/// pictures, videos and music it uses; restored on another computer, those
/// files go into one folder of the program's, beside the library.
/// </summary>
public sealed class BackupDialogService(string dbPath) : IBackupDialog
{
    /// <summary>The one folder where the files of a restored copy are put.</summary>
    public static string RestoredFilesFolder(string dbPath) =>
        Path.Combine(Path.GetDirectoryName(dbPath)!, "medios");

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
            Notice.Show(ex.Message, "No se pudo preparar la copia", NoticeKind.Error);
            return;
        }

        var choose = new BackupExportWindow(files, missing) { Owner = Application.Current.MainWindow };
        if (choose.ShowDialog() != true)
            return;
        var chosen = choose.ChosenFiles;

        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Guardar una copia de la biblioteca",
            Filter = "Copia de EcclesiaCast (*.ecbackup)|*.ecbackup|Todos los archivos|*.*",
            FileName = DatabaseBackup.SuggestedFileName(DateTimeOffset.Now),
            AddExtension = true,
            DefaultExt = ".ecbackup",
        };

        if (dialog.ShowDialog() != true)
            return;

        var destination = dialog.FileName;
        PackageResult? result = null;
        var finished = BackupProgressWindow.Run(
            "Guardar una copia",
            chosen.Count == 0 ? "Guardando la biblioteca…" : "Guardando la biblioteca y sus archivos…",
            (progress, cancellation) => result = LibraryPackage.Create(dbPath, destination, chosen, progress, cancellation),
            out var error);

        if (error is not null)
        {
            Log.Error(error, "No se pudo guardar la copia en {Path}", destination);
            Notice.Show(error.Message, "No se pudo guardar la copia", NoticeKind.Error);
            return;
        }

        if (!finished || result is null)
            return;

        var size = new FileInfo(destination).Length;
        Log.Information("Copia de seguridad guardada en {Path} con {Files} archivos", destination, result.FilesIncluded);

        var skipped = result.Skipped.Count switch
        {
            0 => "",
            1 => $"\n\nNo se pudo leer «{Path.GetFileName(result.Skipped[0])}», así que no va en la copia.",
            var n => $"\n\nNo se pudieron leer {n} archivos, así que no van en la copia "
                     + $"(por ejemplo «{Path.GetFileName(result.Skipped[0])}»).",
        };

        Notice.Show(
            $"La copia quedó en:\n\n{destination}\n\n({BackupExportWindow.FormatSize(size)})"
            + skipped
            + "\n\nGuardala fuera de esta computadora — en un pendrive o en la nube —, "
            + "porque si se rompe el disco se va con él.",
            "Copia guardada");
    }

    public void RestoreBackup()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Restaurar desde una copia",
            Filter = "Copia de EcclesiaCast (*.ecbackup;*.db)|*.ecbackup;*.db|Todos los archivos|*.*",
        };

        if (dialog.ShowDialog() != true)
            return;

        var file = dialog.FileName;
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
                ? LibraryPackage.ExtractDatabase(file, temporary)
                : CopyTo(file, temporary);

            if (!readable || DatabaseBackup.Inspect(temporary) is null)
            {
                Notice.Show(
                    "Buscá el que termina en «.ecbackup», o el archivo «ecclesiacast.db».",
                    "Ese archivo no es una copia de EcclesiaCast",
                    NoticeKind.Warning);
                return;
            }

            if (DatabaseBackup.IsFromANewerVersion(temporary, dbPath))
            {
                Notice.Show(
                    "Esa copia la hizo una versión de EcclesiaCast más nueva que la que tenés instalada.\n\n"
                    + "Actualizá el programa y volvé a intentarlo.",
                    kind: NoticeKind.Warning);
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
            Notice.Show(ex.Message, "No se pudo leer la copia", NoticeKind.Error);
            return;
        }

        var choose = new BackupRestoreWindow(contents, contents.Files > 0) { Owner = Application.Current.MainWindow };
        if (choose.ShowDialog() != true)
            return;

        var selection = choose.Selection;
        var mode = choose.Mode;

        // Everything, in place of everything: the whole file, as always.
        if (mode == RestoreMode.Replace && selection.IsEverything(contents))
        {
            if (!Notice.Confirm(
                    "TODO lo que tenés ahora (canciones, sermones, Biblias, temas, medios y playlists) "
                    + "se reemplaza por lo que hay en la copia.\n\n"
                    + "La biblioteca de ahora queda guardada aparte por las dudas, y EcclesiaCast se va a "
                    + "cerrar y volver a abrir solo.",
                    "Reemplazar todo", "Ahora no", "Restaurar la copia", destructive: true))
                return;

            ReplaceEverything(file, isPackage, contents.Files);
            return;
        }

        IReadOnlyList<RestoreConflict>? conflicts = null;
        if (mode == RestoreMode.Replace)
        {
            if (!Notice.Confirm(
                    "Lo que tenés ahora de esto pasa a ser lo de la copia:\n\n"
                    + string.Join("\n", choose.ChosenTitles.Select(title => $"    • {title}"))
                    + "\n\nLo que tenga el mismo nombre queda en su lugar con lo de la copia, y lo que la copia "
                    + "no tiene se va. Lo demás de tu biblioteca queda como está.\n\n"
                    + "La biblioteca de ahora queda guardada aparte por las dudas, y EcclesiaCast se va a "
                    + "cerrar y volver a abrir solo.",
                    "Reemplazar", "Ahora no", "Restaurar parte de la copia", destructive: true))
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
                Notice.Show(ex.Message, "No se pudo leer la copia", NoticeKind.Error);
                return;
            }

            if (conflicts.Count > 0)
            {
                var decide = new BackupConflictsWindow(conflicts, Previews(file, isPackage, conflicts, previews))
                {
                    Owner = Application.Current.MainWindow,
                };
                if (decide.ShowDialog() != true)
                    return;
            }
        }

        MergeResult? result = null;
        var finished = BackupProgressWindow.Run(
            "Restaurar la copia",
            mode == RestoreMode.Merge ? "Sumando la copia a la biblioteca…" : "Preparando la biblioteca…",
            (progress, cancellation) => result = LibraryMerge.StageMerge(
                isPackage ? file : null, temporary, dbPath, RestoredFilesFolder(dbPath),
                selection, mode, conflicts, progress, cancellation),
            out var error);

        if (error is not null)
        {
            Log.Error(error, "No se pudo preparar la restauración desde {Path}", file);
            Notice.Show(error.Message, "No se pudo restaurar la copia", NoticeKind.Error);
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
            var finished = BackupProgressWindow.Run(
                "Restaurar la copia",
                fileCount == 0 ? "Preparando la biblioteca…" : "Copiando las imágenes, los videos y la música…",
                (progress, cancellation) => LibraryPackage.StageRestore(
                    file, dbPath, RestoredFilesFolder(dbPath), progress, cancellation),
                out var error);

            if (error is not null)
            {
                Log.Error(error, "No se pudo preparar la restauración desde {Path}", file);
                Notice.Show(error.Message, "No se pudo leer la copia", NoticeKind.Error);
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
                Notice.Show(ex.Message, "No se pudo leer la copia", NoticeKind.Error);
                return;
            }
        }

        Log.Information("Restauración preparada desde {Path}; reiniciando", file);
        Restart();
    }

    public bool FindMissingFiles() => FindMissingFiles(dbPath, afterRestore: false);

    /// <summary>
    /// Says how many files the library points at that are not on this
    /// computer and offers to look for them in a folder. Right after a
    /// restore it only speaks when something is missing.
    /// </summary>
    public static bool FindMissingFiles(string dbPath, bool afterRestore)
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
                Notice.Show("Todas las imágenes, videos y canciones de la biblioteca están en esta computadora.",
                    "No falta ningún archivo");
            return false;
        }

        var count = missing.Count == 1 ? "1 archivo" : $"{missing.Count} archivos";
        var search = Notice.Confirm(
            $"{count} de la biblioteca (imágenes, videos o música) no {(missing.Count == 1 ? "está" : "están")} "
            + "en esta computadora, por ejemplo:\n\n"
            + string.Join("\n", missing.Take(3).Select(path => $"    • {Path.GetFileName(path)}"))
            + "\n\nSi los tenés en otra carpeta o en un pendrive, elegila y EcclesiaCast los busca "
            + "por su nombre, también dentro de las carpetas que tenga adentro.",
            "Buscar en una carpeta…", afterRestore ? "Ahora no" : "Cancelar",
            afterRestore ? "Faltan archivos de la copia" : "Buscar archivos que faltan");

        if (!search)
            return false;

        var folder = new Microsoft.Win32.OpenFolderDialog { Title = "¿Dónde están los archivos?" };
        if (folder.ShowDialog() != true)
            return false;

        RelinkResult? result = null;
        var finished = BackupProgressWindow.Run(
            "Buscar archivos que faltan",
            $"Buscando en «{folder.FolderName}»…",
            (_, cancellation) => result = LibraryPackage.Relink(dbPath, folder.FolderName, cancellation),
            out var error);

        if (error is not null)
        {
            Log.Error(error, "Falló la búsqueda de archivos en {Folder}", folder.FolderName);
            Notice.Show(error.Message, "No se pudo buscar en esa carpeta", NoticeKind.Error);
            return false;
        }

        if (!finished || result is null)
            return false;

        Log.Information("Archivos que faltaban: {Found} encontrados, {Missing} siguen faltando", result.Found, result.StillMissing);
        Notice.Show(
            result.Found == 0
                ? "No encontré ninguno con el mismo nombre en esa carpeta."
                : (result.Found == 1 ? "Encontré 1 archivo" : $"Encontré {result.Found} archivos")
                  + " y la biblioteca ya los usa desde ahí."
                  + (result.StillMissing == 0 ? "" : $"\n\nSiguen faltando {result.StillMissing}: podés buscar en otra carpeta "
                                                   + "desde Archivo → Buscar archivos que faltan…"),
            result.Found == 0 ? "No aparecieron" : "Listo",
            result.Found == 0 ? NoticeKind.Warning : NoticeKind.Info);

        return result.Found > 0;
    }

    /// <summary>
    /// The library is swapped in at startup, before anything opens it, so the
    /// program has to go around again for the restore to take effect.
    /// </summary>
    private static void Restart()
    {
        var exe = Environment.ProcessPath;
        if (exe is not null)
        {
            try
            {
                Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Log.Error(ex, "No se pudo relanzar EcclesiaCast; queda por cuenta del operador");
                Notice.Show(
                    "Abrilo de nuevo a mano y la restauración se completa sola.",
                    "La copia quedó lista, pero no pude volver a abrir EcclesiaCast solo");
            }
        }

        FeedbackCoordinator.Quiet = true;
        Application.Current.Shutdown();
    }
}
