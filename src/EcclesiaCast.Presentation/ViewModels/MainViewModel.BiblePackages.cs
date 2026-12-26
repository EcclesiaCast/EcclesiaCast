using System.IO;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// The Bibles the installer leaves next to the program and the packages
/// (<c>.ecbiblias</c>) the operator moves between computers.
/// </summary>
public sealed partial class MainViewModel
{
    private readonly IBiblePackageDialog _biblePackageDialog;

    /// <summary>Where the installer copies the Bibles that were ticked.</summary>
    private string BundledBiblesFolder => Path.Combine(_paths.BundledFolder, "bibles");

    /// <summary>
    /// Where the installer copies the package the operator chose on its own
    /// page. It is a folder apart so the start-up import (which brings in the
    /// free Bibles without asking) never takes it.
    /// </summary>
    private string InstalledPackageFolder => Path.Combine(BundledBiblesFolder, "paquete");

    /// <summary>
    /// At start-up, brings into the library the Bibles the installer left that
    /// it does not have yet. It saves some 31,000 verses per version in one
    /// transaction (about a second and a half each on a modest notebook), and
    /// while that lasts every write the window makes to the library waits for
    /// it: measured, a settings write stalled for the whole version. So it
    /// runs here, in the constructor, behind the loading screen and before
    /// anything reads the Bibles, where nobody can be waiting. Once the
    /// Bibles are in, finding nothing pending costs a few milliseconds.
    /// </summary>
    /// <returns>What the status bar should say, or null when nothing came in.</returns>
    private string? ImportBundledBibles()
    {
        try
        {
            var folder = BundledBiblesFolder;
            if (!Directory.Exists(folder))
                return null;

            var result = BundledBibleImporter.Run(folder, _bibles, _settings);

            foreach (var failed in result.Failed)
                Log.Warning("No se pudo leer la Biblia del instalador: {File}", failed);
            if (result.Imported.Count == 0)
                return null;

            Log.Information("Biblias del instalador traídas a la biblioteca: {Names}", string.Join(", ", result.Imported));
            return result.Imported.Count == 1
                ? string.Format(Textos.PaqueteBiblias_InstaladaUna, result.Imported[0])
                : string.Format(Textos.PaqueteBiblias_InstaladasVarias, result.Imported.Count, string.Join(", ", result.Imported));
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudieron traer las Biblias del instalador");
            return null;
        }
    }

    /// <summary>
    /// Saves the versions the operator ticks in one file, to open it on
    /// another computer. The window warns that versions with rights are for
    /// the operator's own computers only.
    /// </summary>
    [RelayCommand]
    private async Task ExportBiblePackageAsync()
    {
        var versions = _bibles.GetVersions();
        if (versions.Count == 0)
        {
            StatusText = Textos.PaqueteBiblias_NadaParaGuardar;
            return;
        }

        var chosen = _biblePackageDialog.ChooseToExport(versions);
        if (chosen is null)
            return;

        var path = _dialogs.SaveFile(new SaveFileRequest(Textos.PaqueteBiblias_ExportarTitulo,
            [new FileFilter(Textos.PaqueteBiblias_Filtro, ["*.ecbiblias"])])
        {
            FileName = Textos.Copias_Restaurar_Biblias + BiblePackage.Extension,
            AddExtension = true,
            DefaultExtension = BiblePackage.Extension,
        });
        if (path is null)
            return;

        StatusText = Textos.PaqueteBiblias_Guardando;
        try
        {
            await Task.Run(() =>
            {
                try
                {
                    using var file = File.Create(path);
                    // One version is read at a time, as the zip is written.
                    BiblePackage.Write(file, chosen.Select(id =>
                    {
                        var info = versions.First(v => v.Id == id);
                        return (info.Name, info.Abbreviation, info.Language, _bibles.ReadVersion(id));
                    }));
                }
                catch
                {
                    // Not a half-written file that looks like a package.
                    try { File.Delete(path); } catch (IOException) { }
                    throw;
                }
            });
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Falló la exportación del paquete de Biblias a {Path}", path);
            StatusText = Textos.PaqueteBiblias_NoSeGuardo;
            Notice.Show(ex.Message, Textos.Biblia_Exportar_NoSeGuardo, NoticeKind.Error);
            return;
        }

        StatusText = chosen.Count == 1
            ? Textos.PaqueteBiblias_GuardadoUna
            : string.Format(Textos.PaqueteBiblias_GuardadoVarias, chosen.Count);
        Log.Information("Paquete de Biblias exportado: {Count} versiones a {Path}", chosen.Count, path);
    }

    /// <summary>Opens a package and brings in the versions the operator ticks.</summary>
    [RelayCommand]
    private async Task ImportBiblePackageAsync()
    {
        var file = _dialogs.OpenFile(new OpenFileRequest(Textos.PaqueteBiblias_ImportarTitulo,
            [new FileFilter(Textos.PaqueteBiblias_Filtro, ["*.ecbiblias"])]));
        if (file is null)
            return;

        await ImportBiblePackageFileAsync(file);
    }

    private async Task ImportBiblePackageFileAsync(string path)
    {
        IReadOnlyList<BiblePackageEntry> entries;
        try
        {
            using var stream = File.OpenRead(path);
            entries = BiblePackage.ReadManifest(stream);
        }
        catch (Exception ex) when (ex is IOException or FormatException or UnauthorizedAccessException)
        {
            Log.Warning(ex, "No se pudo leer el paquete de Biblias {Path}", path);
            Notice.Show(ex.Message, Textos.PaqueteBiblias_NoSeLeyo, NoticeKind.Error);
            return;
        }

        if (entries.Count == 0)
        {
            Notice.Show(Textos.PaqueteBiblias_Vacio, kind: NoticeKind.Warning);
            return;
        }

        var choices = BibleInstallPlanner.Offer(entries, _bibles.GetVersions());
        var picked = _biblePackageDialog.ChooseToImport(Path.GetFileName(path), choices);
        if (picked is null || picked.Count == 0)
            return;

        var chosen = ConfirmReplacing(picked, e => e, "importar");
        if (chosen is null || chosen.Count == 0)
            return;

        var hadVersions = BibleVersionOptions.Count > 0;
        StatusText = Textos.PaqueteBiblias_Importando;
        var imported = new List<string>();
        var failed = new List<string>();
        var replaced = new List<(IReadOnlyList<int> OldIds, int NewId)>();
        await Task.Run(() =>
        {
            foreach (var (entry, replaces) in chosen)
            {
                try
                {
                    ParsedBible bible;
                    using (var stream = File.OpenRead(path))
                        bible = BiblePackage.ReadVersion(stream, entry);

                    if (bible.VerseCount == 0)
                    {
                        failed.Add(entry.Name);
                        continue;
                    }

                    // The old copy goes only once the new one is in.
                    var saved = _bibles.Import(entry.Name, entry.Abbreviation, entry.Language, bible);
                    ReplaceOldCopies(replaces, saved.Id);
                    if (replaces.Count > 0)
                        replaced.Add((replaces, saved.Id));
                    imported.Add(saved.Name);
                }
                catch (Exception ex) when (ex is IOException or FormatException or UnauthorizedAccessException)
                {
                    Log.Warning(ex, "No se pudo importar {Name} del paquete {Path}", entry.Name, path);
                    failed.Add(entry.Name);
                }
            }
        });

        var activeReplaced = KeepActiveAfterReplacing(replaced);
        LoadBibleVersions();
        if ((!hadVersions && imported.Count > 0) || activeReplaced)
            RefreshAfterVersionChange();

        StatusText = imported.Count switch
        {
            0 => Textos.PaqueteBiblias_NadaImportado,
            1 => string.Format(Textos.PaqueteBiblias_ImportadaUna, imported[0]),
            _ => string.Format(Textos.PaqueteBiblias_ImportadasVarias, imported.Count, string.Join(", ", imported)),
        };
        if (failed.Count > 0)
        {
            Notice.Show(string.Format(Textos.PaqueteBiblias_NoSeLeyeron, string.Join(", ", failed)), kind: NoticeKind.Warning);
        }

        Log.Information("Paquete de Biblias importado: {Imported} (fallaron {Failed})",
            string.Join(", ", imported), string.Join(", ", failed));
    }

    /// <summary>
    /// Of the chosen Bibles, the ones the library already has are asked about
    /// once, all together. Yes: they come in and take the place of the ones
    /// there. No: only the new ones come in. Null: nothing comes in. Each
    /// chosen one comes back with the installed versions it replaces (none
    /// for a new one).
    /// </summary>
    /// <param name="verb">«bajar» or «importar», for the question.</param>
    private IReadOnlyList<(T Item, IReadOnlyList<int> Replaces)>? ConfirmReplacing<T>(
        IReadOnlyList<T> chosen, Func<T, BiblePackageEntry> entryOf, string verb)
    {
        var installed = _bibles.GetVersions();
        var plan = chosen
            .Select(c => (Item: c, Replaces: (IReadOnlyList<int>)BibleInstallPlanner.Matching(entryOf(c), installed).Select(v => v.Id).ToList()))
            .ToList();
        var repeated = plan.Where(p => p.Replaces.Count > 0).ToList();
        if (repeated.Count == 0)
            return plan;

        var othersToo = repeated.Count < plan.Count;
        var question = ReplaceQuestion(
            repeated.Select(p => entryOf(p.Item).Abbreviation).ToList(), verb, othersToo);

        if (othersToo)
        {
            // Yes / No / Cancel; closing the notice counts as Cancel.
            return Notice.Choose(question, Textos.DisenoSermon_Si, Textos.DisenoSermon_No, Textos.Actualizar_Cancelar, "EcclesiaCast") switch
            {
                true => plan,
                false => plan.Where(p => p.Replaces.Count == 0).ToList(),
                null => null,
            };
        }

        // Yes / No: anything but Yes brings nothing in. With the system box the
        // window could not be closed any other way; here closing counts as No.
        return Notice.Confirm(question, Textos.DisenoSermon_Si, Textos.DisenoSermon_No, "EcclesiaCast") ? plan : null;
    }

    /// <summary>
    /// The question of <see cref="BibleInstallPlanner.ReplaceQuestion"/> (Core,
    /// which only speaks Spanish and also serves WPF), in the language of the
    /// program. <paramref name="verb"/> is «bajar» or «importar».
    /// </summary>
    private static string ReplaceQuestion(IReadOnlyList<string> names, string verb, bool othersToo)
    {
        var one = names.Count == 1;
        var download = verb == "bajar";
        var text = one
            ? string.Format(download ? Textos.Biblia_Reemplazar_UnaBajar : Textos.Biblia_Reemplazar_UnaImportar, names[0])
            : string.Format(download ? Textos.Biblia_Reemplazar_VariasBajar : Textos.Biblia_Reemplazar_VariasImportar, string.Join(", ", names));
        if (othersToo)
            text += one
                ? download ? Textos.Biblia_Reemplazar_SiNoUnaBajar : Textos.Biblia_Reemplazar_SiNoUnaImportar
                : download ? Textos.Biblia_Reemplazar_SiNoVariasBajar : Textos.Biblia_Reemplazar_SiNoVariasImportar;
        return text;
    }

    /// <summary>
    /// The new copy takes the place of the old ones in the library and in the
    /// playlists. Called off the window's thread; the versions on screen are
    /// fixed afterwards with <see cref="KeepActiveAfterReplacing"/>.
    /// </summary>
    private void ReplaceOldCopies(IReadOnlyList<int> oldIds, int newId)
    {
        foreach (var oldId in oldIds)
            _bibles.ReplaceVersion(oldId, newId);
    }

    /// <summary>
    /// A replaced version that was ticked for projection leaves its new copy
    /// ticked in its place. True when one of them was (the text on the grid
    /// has to be read again).
    /// </summary>
    private bool KeepActiveAfterReplacing(IEnumerable<(IReadOnlyList<int> OldIds, int NewId)> replaced)
    {
        var any = false;
        foreach (var (oldIds, newId) in replaced)
        {
            foreach (var oldId in oldIds)
            {
                var position = _checkedVersionIds.IndexOf(oldId);
                if (position < 0)
                    continue;
                any = true;
                if (_checkedVersionIds.Contains(newId))
                    _checkedVersionIds.RemoveAt(position);
                else
                    _checkedVersionIds[position] = newId;
            }
        }

        return any;
    }

    /// <summary>
    /// If the installer left a package the operator chose on its setup page,
    /// opens the import window for it. Once per package: it is written down
    /// before the window opens, so closing the program without answering does
    /// not make it come back; a different package (from another install) does.
    /// </summary>
    public async Task OfferInstalledBiblePackageAsync()
    {
        try
        {
            // The free Bibles are already in (they come in at start-up), so the
            // window marks them as already there.
            var folder = InstalledPackageFolder;
            if (!Directory.Exists(folder))
                return;

            var file = new DirectoryInfo(folder)
                .GetFiles("*" + BiblePackage.Extension)
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .FirstOrDefault();
            if (file is null)
                return;

            var fingerprint = BibleInstallPlanner.Fingerprint(file.Name, file.Length, file.LastWriteTimeUtc);
            if (!BibleInstallPlanner.IsNewPackage(_settings.Get(BibleInstallPlanner.PackageSeenSettingKey), fingerprint))
                return;

            _settings.Set(BibleInstallPlanner.PackageSeenSettingKey, fingerprint);
            await ImportBiblePackageFileAsync(file.FullName);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo ofrecer el paquete de Biblias del instalador");
        }
    }
}
