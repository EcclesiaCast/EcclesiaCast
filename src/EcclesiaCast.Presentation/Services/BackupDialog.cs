using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The operator's side of backups, the same on every system. Until now the
/// answer to "how do I not lose the songs" was "copy this file from a folder
/// you have never opened", which is not an answer for a volunteer.
///
/// What belongs to each system comes from outside: how the program is opened
/// again, how it stays quiet while it closes and how it is closed.
/// </summary>
/// <param name="relaunch">Opens the program again; throws when it cannot.</param>
/// <param name="beQuiet">No farewell question on the way out.</param>
public sealed class BackupDialog(
    string dbPath, IDialogs dialogs, Action relaunch, Action beQuiet, Action shutdown) : IBackupDialog
{
    public void SaveBackup()
    {
        var path = dialogs.SaveFile(new SaveFileRequest(
            "Guardar una copia de la biblioteca",
            [new FileFilter("Copia de EcclesiaCast (*.ecbackup)", ["*.ecbackup"]), AllFiles])
        {
            FileName = DatabaseBackup.SuggestedFileName(DateTimeOffset.Now),
            AddExtension = true,
            DefaultExtension = ".ecbackup",
        });

        if (path is null)
            return;

        try
        {
            DatabaseBackup.Create(dbPath, path);
            var size = new FileInfo(path).Length / (1024d * 1024d);

            Log.Information("Copia de seguridad guardada en {Path}", path);
            Notice.Show(
                $"La copia quedó en:\n\n{path}\n\n({size:0.0} MB)\n\n"
                + "Guardala fuera de esta computadora — en un pendrive o en la nube —, "
                + "porque si se rompe el disco se va con él.",
                "Copia guardada");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "No se pudo guardar la copia en {Path}", path);
            Notice.Show(ex.Message, "No se pudo guardar la copia", NoticeKind.Error);
        }
    }

    public void RestoreBackup()
    {
        var path = dialogs.OpenFile(new OpenFileRequest(
            "Restaurar desde una copia",
            [new FileFilter("Copia de EcclesiaCast (*.ecbackup;*.db)", ["*.ecbackup", "*.db"]), AllFiles]));

        if (path is null)
            return;

        // From 1.6 on a copy is a package (a zip) with the library and maybe
        // its files. Its library is looked at from a temporary copy: the file
        // the operator chose is never touched.
        var package = LibraryPackage.IsPackage(path);
        var temporary = package ? Path.Combine(Path.GetTempPath(), $"ecclesiacast-revisar-{Guid.NewGuid():N}.db") : null;
        try
        {
            RestoreFrom(path, temporary);
        }
        finally
        {
            if (temporary is not null)
            {
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                foreach (var leftover in new[] { temporary, temporary + "-wal", temporary + "-shm" })
                    try { File.Delete(leftover); } catch (IOException) { }
            }
        }
    }

    /// <summary>
    /// The whole copy in place of the whole library. A package brings its
    /// files into one folder beside the library and the library is pointed
    /// at them, wherever they were on the computer that made it.
    /// </summary>
    /// <param name="temporary">Where to take out the package's library; null for a bare one.</param>
    private void RestoreFrom(string path, string? temporary)
    {
        var library = path;
        var files = 0;
        if (temporary is not null)
        {
            bool readable;
            try
            {
                readable = LibraryPackage.ExtractDatabase(path, temporary);
                if (readable)
                    files = LibraryPackage.FileCount(path);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "No se pudo abrir el paquete {Path}", path);
                readable = false;
            }

            if (!readable)
            {
                NotACopy();
                return;
            }

            library = temporary;
        }

        var summary = DatabaseBackup.Inspect(library);
        if (summary is null)
        {
            NotACopy();
            return;
        }

        if (DatabaseBackup.IsFromANewerVersion(library, dbPath))
        {
            Notice.Show(
                "Esa copia la hizo una versión de EcclesiaCast más nueva que la que tenés instalada.\n\n"
                + "Actualizá el programa y volvé a intentarlo.",
                kind: NoticeKind.Warning);
            return;
        }

        var restoreIt = Notice.Confirm(
            $"La copia tiene:\n\n"
            + $"    • {summary.Songs} canciones\n"
            + $"    • {summary.BibleVersions} versiones de la Biblia\n"
            + $"    • {summary.MediaItems} medios\n"
            + $"    • {summary.Playlists} playlists\n"
            + (files > 0 ? $"    • {string.Format(Textos.Copias_Restaurar_Archivos, files)}\n" : "")
            + "\nAl restaurarla, TODO lo que tenés ahora (canciones, Biblias, temas, medios y playlists) "
            + "se reemplaza por lo que hay en la copia.\n\n"
            + "EcclesiaCast se va a cerrar y volver a abrir solo.",
            "Restaurar", "Ahora no", "Restaurar la copia", destructive: true);

        if (!restoreIt)
            return;

        try
        {
            if (temporary is not null)
                LibraryPackage.StageRestore(path, dbPath, LibraryPackage.RestoredFilesFolder(dbPath));
            else
                DatabaseBackup.StageRestore(path, dbPath);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "No se pudo preparar la restauración desde {Path}", path);
            Notice.Show(ex.Message, "No se pudo leer la copia", NoticeKind.Error);
            return;
        }

        Log.Information("Restauración preparada desde {Path}; reiniciando", path);
        Restart();
    }

    private static void NotACopy() => Notice.Show(
        "Buscá el que termina en «.ecbackup», o el archivo «ecclesiacast.db».",
        "Ese archivo no es una copia de EcclesiaCast",
        NoticeKind.Warning);

    private static FileFilter AllFiles => new("Todos los archivos", ["*.*"]);

    /// <summary>
    /// «Buscar archivos que faltan…» (1.6.1): says how many files the library
    /// points at that are not on this computer and offers to look for them, by
    /// their name, in a folder and the ones inside it. True when some were found.
    /// </summary>
    public bool FindMissingFiles()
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
            Notice.Show(Textos.Copias_Faltan_Ninguno, Textos.Copias_Faltan_NingunoTitulo);
            return false;
        }

        var examples = string.Join("\n", missing.Take(3).Select(path => $"    • {Path.GetFileName(path)}"));
        if (!Notice.Confirm(string.Format(Textos.Copias_Faltan_Pregunta, missing.Count, examples),
                Textos.Copias_Faltan_Buscar, Textos.Copias_Faltan_Cancelar, Textos.Copias_Faltan_Titulo))
            return false;

        if (dialogs.PickFolder(Textos.Copias_Faltan_Donde) is not { } folder)
            return false;

        RelinkResult result;
        try
        {
            result = LibraryPackage.Relink(dbPath, folder);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Falló la búsqueda de archivos en {Folder}", folder);
            Notice.Show(ex.Message, Textos.Copias_Faltan_NoSePudo, NoticeKind.Error);
            return false;
        }

        Log.Information("Archivos que faltaban: {Found} encontrados, {Missing} siguen faltando", result.Found, result.StillMissing);
        Notice.Show(
            result.Found == 0
                ? Textos.Copias_Faltan_NoAparecieron
                : string.Format(Textos.Copias_Faltan_Encontre, result.Found, result.StillMissing),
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
            Notice.Show(
                "Abrilo de nuevo a mano y la restauración se completa sola.",
                "La copia quedó lista, pero no pude volver a abrir EcclesiaCast solo");
        }

        beQuiet();
        shutdown();
    }
}
