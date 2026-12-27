using CommunityToolkit.Mvvm.Input;
using System.IO;
using System.Net.Http;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// The sample video backgrounds that come with the installer (the «Fondos de
/// ejemplo» box), brought into the library the first time the program opens.
/// </summary>
public sealed partial class MainViewModel
{
    /// <summary>Where the installer copies them, when the box was ticked.</summary>
    private string BundledBackgroundsFolder => Path.Combine(_paths.BundledFolder, "fondos");

    /// <summary>
    /// Where the library keeps its own copy. The program's folder is replaced
    /// at every update and goes away with an uninstall; the library must not
    /// lose its pictures with it.
    /// </summary>
    private string SampleBackgroundsFolder => Path.Combine(_paths.DataFolder, "fondos-de-ejemplo");

    private bool IsSampleBackground(string path) =>
        path.StartsWith(SampleBackgroundsFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Brings the sample backgrounds the library does not have yet into their
    /// own tab. Ten short videos (about 30 MB) to copy: a moment, behind the
    /// loading screen and before the library is read.
    /// </summary>
    /// <returns>What the status bar should say, or null when nothing came in.</returns>
    private string? ImportBundledBackgrounds()
    {
        try
        {
            var source = BundledBackgroundsFolder;
            if (!Directory.Exists(source))
                return null;

            var remembered = _settings.Get(BundledBackgrounds.ImportedSettingKey);
            var pending = BundledBackgrounds.Pending(
                Directory.EnumerateFiles(source).Select(Path.GetFileName).OfType<string>(), remembered);
            if (pending.Count == 0)
                return null;

            Directory.CreateDirectory(SampleBackgroundsFolder);
            var known = _media.GetAll().Select(m => m.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var added = 0;
            foreach (var file in pending)
            {
                var copy = Path.Combine(SampleBackgroundsFolder, file);
                if (!known.Contains(copy))
                {
                    File.Copy(Path.Combine(source, file), copy, overwrite: true);
                    // The poster comes from the shell; the ones it cannot make
                    // are made with VLC afterwards (RefreshVideoThumbnailsAsync).
                    _media.Add(new MediaItem
                    {
                        Name = BundledBackgrounds.DisplayName(file),
                        Path = copy,
                        Type = MediaType.Video,
                        ThumbnailPath = _thumbnails.Create(copy, MediaType.Video, videoEngine: null),
                        Category = BundledBackgrounds.Tab,
                        Behavior = MediaBehavior.Background,
                        // Drawn at 1920×1080 to loop without a seam, and silent.
                        Scaling = MediaScaling.Fill,
                        EndBehavior = VideoEndBehavior.Loop,
                        Muted = true,
                    });
                    added++;
                }

                // Written down one by one: if one fails, the ones before it
                // must not come in twice next time.
                remembered = BundledBackgrounds.Remember(remembered, [file]);
                _settings.Set(BundledBackgrounds.ImportedSettingKey, remembered);
            }

            if (added == 0)
                return null;

            Log.Information("Fondos de ejemplo traídos a la biblioteca: {Count}", added);
            return added == 1
                ? string.Format(Textos.FondosEjemplo_AgregadoUno, FactoryNames.Tab(BundledBackgrounds.Tab))
                : string.Format(Textos.FondosEjemplo_Agregados, added, FactoryNames.Tab(BundledBackgrounds.Tab));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warning(ex, "No se pudieron traer los fondos de ejemplo del instalador");
            return null;
        }
    }

    /// <summary>Where the packs are unzipped: the library's own copy, like the sample backgrounds.</summary>
    private string PackBackgroundsFolder => Path.Combine(_paths.DataFolder, "fondos-agregados");

    /// <summary>Brings unzipped pack files into the library's «Fondos agregados» tab.</summary>
    private void AddPackBackgrounds(IReadOnlyList<string> files)
    {
        foreach (var file in files)
        {
            var type = MediaFiles.Classify(file) == MediaFileKind.Image ? MediaType.Image : MediaType.Video;
            _media.Add(new MediaItem
            {
                Name = Path.GetFileNameWithoutExtension(file),
                Path = file,
                Type = type,
                ThumbnailPath = _thumbnails.Create(file, type, videoEngine: null),
                Category = BackgroundPack.Tab,
                Behavior = MediaBehavior.Background,
                Scaling = MediaScaling.Fill,
                EndBehavior = VideoEndBehavior.Loop,
                Muted = true,
            });
        }

        LoadMedia();
        Log.Information("Paquete de fondos agregado: {Count}", files.Count);
        StatusText = files.Count == 1
            ? string.Format(Textos.FondosEjemplo_BajadoUno, FactoryNames.Tab(BackgroundPack.Tab))
            : string.Format(Textos.FondosEjemplo_Bajados, files.Count, FactoryNames.Tab(BackgroundPack.Tab));
    }

    private bool _downloadingBackgroundPack;

    /// <summary>
    /// «Fondos → Bajar más fondos de internet…»: downloads the pack of extra
    /// backgrounds from GitHub (about 22 MB), checks that it is exactly the file
    /// the program knows, and adds what the library does not have yet.
    /// </summary>
    [RelayCommand]
    private async Task DownloadBackgroundPack()
    {
        if (_downloadingBackgroundPack)
            return;

        if (!Notice.Confirm(
                string.Format(Textos.FondosEjemplo_Bajar_Pregunta, FactoryNames.Tab(BackgroundPack.Tab)),
                Textos.FondosEjemplo_Bajar_Boton, Textos.Actualizar_AhoraNo, title: Textos.FondosEjemplo_Bajar_Titulo))
            return;

        _downloadingBackgroundPack = true;
        var work = Path.Combine(Path.GetTempPath(), "ecclesiacast-fondos-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(work);
            var zip = Path.Combine(work, "paquete.zip");
            await DownloadBackgroundPackFile(zip);

            StatusText = Textos.FondosEjemplo_Abriendo;
            var added = await Task.Run(() =>
            {
                // Unzipped apart: the ones the library already has are left out,
                // so bajando dos veces no quedan copias «(2)».
                var unpacked = BackgroundPack.Extract(zip, Path.Combine(work, "fondos"));
                Directory.CreateDirectory(PackBackgroundsFolder);
                var moved = new List<string>();
                foreach (var file in unpacked)
                {
                    var target = Path.Combine(PackBackgroundsFolder, Path.GetFileName(file));
                    if (File.Exists(target))
                        continue;
                    File.Move(file, target);
                    moved.Add(target);
                }

                return moved;
            });

            if (added.Count == 0)
                StatusText = Textos.FondosEjemplo_YaEstaban;
            else
                AddPackBackgrounds(added);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException
                                       or HttpRequestException or TaskCanceledException)
        {
            Log.Warning(ex, "No se pudo bajar el paquete de fondos");
            StatusText = Textos.FondosEjemplo_NoSeBajo;
        }
        finally
        {
            _downloadingBackgroundPack = false;
            try { Directory.Delete(work, recursive: true); } catch (IOException) { /* se limpia solo */ }
        }
    }

    private async Task DownloadBackgroundPackFile(string destination)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"EcclesiaCast/{AppInfo.Version}");
        using var response = await client.GetAsync(AppInfo.BackgroundPackUrl, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();

        var total = response.Content.Headers.ContentLength;
        await using (var source = await response.Content.ReadAsStreamAsync())
        await using (var target = File.Create(destination))
        {
            var buffer = new byte[81920];
            long read = 0;
            var lastPercent = -1;
            int count;
            while ((count = await source.ReadAsync(buffer)) > 0)
            {
                await target.WriteAsync(buffer.AsMemory(0, count));
                read += count;
                var percent = total is > 0 ? (int)(read * 100 / total.Value) : 0;
                if (percent != lastPercent)
                {
                    lastPercent = percent;
                    StatusText = string.Format(Textos.FondosEjemplo_Bajando, percent);
                }
            }
        }

        await using var check = File.OpenRead(destination);
        var hash = Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(check));
        if (!hash.Equals(AppInfo.BackgroundPackSha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("El paquete bajado no es el esperado.");
    }
}
