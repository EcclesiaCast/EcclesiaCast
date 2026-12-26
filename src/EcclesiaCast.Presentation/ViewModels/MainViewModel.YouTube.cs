using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Diagnostics;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Logos;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Performance;
using EcclesiaCast.Core.Playlists;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Stage;
using EcclesiaCast.Core.Timing;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Data.Persistence;
using Serilog;

namespace EcclesiaCast.Presentation.ViewModels;

public sealed partial class MainViewModel
{
    // ── YouTube ──────────────────────────────────────────────────

    /// <summary>Opens the embedded browser: sign in with the church account and pick videos.</summary>
    [RelayCommand]
    private void OpenYouTube()
    {
        if (!_webEngine.IsRuntimeAvailable())
        {
            Notice.Show(
                "Es el Microsoft Edge WebView2, que EcclesiaCast usa para YouTube.\n\n" +
                "Se descarga gratis desde el sitio de Microsoft; en Windows 11 suele venir instalado.",
                "Falta el runtime de WebView2");
            return;
        }

        var ids = _youTube.Browse();
        AddYouTubeVideos(ids, "desde el navegador");
    }

    /// <summary>Adds a video from a pasted link.</summary>
    [RelayCommand]
    private void AddYouTubeLink()
    {
        var text = _textPrompt.Ask("Agregar de YouTube", "Pegá el link del video:");
        if (string.IsNullOrWhiteSpace(text))
            return;

        var id = YouTubeUrl.TryParseVideoId(text);
        if (id is null)
        {
            StatusText = "Ese link no parece un video de YouTube.";
            return;
        }

        AddYouTubeVideos([id], "por link");
    }

    private void AddYouTubeVideos(IReadOnlyList<string> videoIds, string source)
    {
        var fresh = videoIds
            .Distinct()
            .Where(id => !_allMedia.Any(m => m.Type == MediaType.YouTube && m.YouTubeId == id))
            .ToList();
        if (fresh.Count == 0)
        {
            if (videoIds.Distinct().ToList() is [var only])
                OfferYouTubeAgain(only);
            else if (videoIds.Count > 0)
                StatusText = "Esos videos ya estaban en la biblioteca.";
            return;
        }

        // Played over the internet the video is always YouTube's to serve (and
        // its ads, if the account has no Premium); a copy on this computer
        // depends on nothing. The operator picks, once for the whole batch.
        // Where YouTube cannot play over the internet (the Mac, until phase
        // 5) there is nothing to pick: it is downloaded.
        var canPlayOnline = _platformInfo.IsAvailable(Feature.YouTubeLive);
        var choice = !canPlayOnline ? 1 : _textPrompt.Choose(
            "Agregar de YouTube",
            fresh.Count == 1
                ? "¿Cómo querés usar este video?"
                : $"¿Cómo querés usar estos {fresh.Count} videos?",
            [
                "🌐  Reproducir por internet",
                "💾  Descargar para usar sin internet",
            ]);
        if (choice < 0)
            return;

        // A download lands in the tab that was open, not in the YouTube one.
        var openTab = SelectedMediaTab;
        const string tab = "YouTube";

        // With its sound (tanda Q de la 1.6.1); named by its id until its title
        // arrives (FillYouTubeTitlesAsync, just below).
        foreach (var id in fresh)
            _media.Add(YouTubeEntries.Online(id, tab));

        LoadMedia();
        SelectedMediaTab = tab;

        if (choice == 0)
        {
            StatusText = $"{fresh.Count} video(s) de YouTube agregado(s) {source}, para reproducir por internet. "
                       + "En un momento toman el título del video.";
            _ = FillYouTubeTitlesAsync();
            return;
        }

        var downloaded = 0;
        foreach (var id in fresh)
        {
            if (_allMedia.FirstOrDefault(m => m.Type == MediaType.YouTube && m.YouTubeId == id) is not { } online)
                continue;
            if (DownloadYouTubeCore(online, openTab, removeOnlineEntry: true))
                downloaded++;
        }

        StatusText = downloaded == fresh.Count
            ? StatusText
            : canPlayOnline
                ? $"Se bajaron {downloaded} de {fresh.Count}. Los que no, quedaron en «{tab}» para reproducir por internet."
                : string.Format(System.Globalization.CultureInfo.CurrentCulture,
                    Textos.Medios_YouTube_SinBajarSinReproducir, downloaded, fresh.Count, tab);
    }

    /// <summary>
    /// The link of a video that is already here to be played over the internet,
    /// often because its download was cancelled: pasting it again is asking for
    /// the download, so it is offered instead of only saying it was there.
    /// </summary>
    private void OfferYouTubeAgain(string id)
    {
        if (_allMedia.FirstOrDefault(m => m.Type == MediaType.YouTube && m.YouTubeId == id) is not { } online)
            return;

        // Where YouTube cannot play over the internet, it is downloaded without asking, as the first time.
        var tab = string.IsNullOrWhiteSpace(online.Category) ? "YouTube" : online.Category;
        var choice = !_platformInfo.IsAvailable(Feature.YouTubeLive) ? 0 : _textPrompt.Choose(
            Textos.Medios_YouTube_Repetido_Titulo,
            string.Format(System.Globalization.CultureInfo.CurrentCulture, Textos.Medios_YouTube_Repetido_Pregunta, online.Name, tab),
            [Textos.Medios_YouTube_Repetido_Descargar, Textos.Medios_YouTube_Repetido_Dejar]);
        if (choice == 0)
        {
            DownloadYouTubeCore(online, SelectedMediaTab, removeOnlineEntry: true);
            return;
        }

        SelectedMediaTab = tab;
        StatusText = string.Format(System.Globalization.CultureInfo.CurrentCulture, Textos.Medios_YouTube_Repetido_YaEstaba, online.Name, tab);
    }

    private bool _fillingYouTubeTitles;
    private bool _fillYouTubeTitlesAgain;

    /// <summary>
    /// Gives the YouTube videos still named by their id («YouTube DctG4SabK9k»)
    /// the title of the video (tanda K). Runs after adding videos for the
    /// internet and once when the program opens, so the ones added before get
    /// fixed the next time there is internet. A name the operator changed is
    /// left alone; without internet nothing changes and it is tried next time.
    /// </summary>
    private async Task FillYouTubeTitlesAsync()
    {
        if (_fillingYouTubeTitles)
        {
            // Videos added while it runs: one more pass when it ends.
            _fillYouTubeTitlesAgain = true;
            return;
        }

        _fillingYouTubeTitles = true;
        try
        {
            do
            {
                _fillYouTubeTitlesAgain = false;
                var named = 0;
                var failures = 0;
                foreach (var pending in _media.GetAll().Where(YouTubeTitles.NeedsTitle).ToList())
                {
                    var title = await YtDlp.TitleAsync(pending.YouTubeId!, CancellationToken.None);
                    if (title is null)
                    {
                        // Two in a row: most likely no internet. Next time.
                        if (++failures >= 2)
                            break;
                        continue;
                    }

                    failures = 0;
                    // The library as it is now: the operator may have renamed
                    // or removed it while the title was on its way.
                    if (_media.GetAll().FirstOrDefault(m => m.Id == pending.Id) is not { } current
                        || !YouTubeTitles.NeedsTitle(current))
                        continue;

                    current.Name = title;
                    _media.Update(current);
                    named++;
                }

                if (named > 0)
                    LoadMedia();
            }
            while (_fillYouTubeTitlesAgain);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudieron poner los títulos de los videos de YouTube");
        }
        finally
        {
            _fillingYouTubeTitles = false;
        }
    }

    /// <summary>
    /// Saves a YouTube video as a local file, so the service doesn't depend on
    /// the connection holding up (and the quality stops being YouTube's call).
    /// The copy goes into the tab that is open; the YouTube entry is kept.
    /// </summary>
    [RelayCommand]
    private void DownloadYouTube(MediaItem? item)
    {
        if (item is not { Type: MediaType.YouTube } || string.IsNullOrWhiteSpace(item.YouTubeId))
        {
            StatusText = "Elegí un video de YouTube para descargar.";
            return;
        }

        DownloadYouTubeCore(item, SelectedMediaTab, removeOnlineEntry: false);
    }

    /// <summary>
    /// Runs the download window for <paramref name="item"/> and, when it works,
    /// adds the file to <paramref name="targetTab"/>. With
    /// <paramref name="removeOnlineEntry"/> the YouTube entry is dropped once the
    /// copy exists (it was only added as a stand-in); if the download fails it
    /// stays, so the video is never lost.
    /// </summary>
    private bool DownloadYouTubeCore(MediaItem item, string targetTab, bool removeOnlineEntry)
    {
        if (_youTubeDownload.Download(item.YouTubeId!, item.Name) is not { } path)
        {
            StatusText = "La descarga no se completó.";
            return false;
        }

        // Behaves like the YouTube entry did, but with its sound (see LocalCopyOf).
        var downloaded = YouTubeDownloadFiles.LocalCopyOf(item, path, targetTab);
        downloaded.ThumbnailPath = _thumbnails.Create(path, MediaType.Video, _video.Instance);
        var name = downloaded.Name;
        // Now a file like any other: fitted as Ajustes → Videos says (a Short is vertical).
        ApplyNewVideoFit(downloaded);
        _media.Add(downloaded);

        if (removeOnlineEntry)
            _media.Delete(item.Id);

        LoadMedia();
        SelectedMediaTab = targetTab;
        RefreshLightCopies();
        StatusText = $"«{name}» descargado y agregado a «{targetTab}».";
        return true;
    }

    /// <summary>
    /// The item chosen to fill the screen behind this one. Looked up here
    /// because the presentation layer knows nothing about the library.
    /// </summary>
    private MediaItem? ResolveFill(MediaItem? item) =>
        item is null ? null
        : item.FillsWithSelf ? item
        : item.FillMediaId is { } id and > 0 ? _media.GetAll().FirstOrDefault(m => m.Id == id)
        : null;

    [RelayCommand]
    private void InspectMedia(MediaItem? item)
    {
        if (item is null)
            return;

        // The menu of a card of a presentation holds the object the card was
        // built with, which a reload may have replaced: edit the current one.
        item = CurrentMedia(item);
        if (_mediaInspector.Edit(item, MediaTabs.ToList(), _media.GetAll(), tab => TabRule(tab).Brightness))
        {
            _media.Update(item);
            LoadMedia();
            // The cards of a song or the Bible may show this very media.
            RefreshSlideCardBrightness();
            // The edited item goes to the screen as a fresh copy: the one on
            // screen is this same object, edited in place, so nothing would
            // notice the change.
            if (_presentation.Background?.Id == item.Id)
                _presentation.RefreshBackground(Resolved(item).Clone(), ResolveFill(item));
            StatusText = $"«{item.Name}» actualizado.";
        }
    }

    /// <summary>
    /// Right click on a page of a PDF or a deck → «Volver a importar en alta
    /// calidad»: draws every page of that document again at 4K over the same
    /// files. Pages imported before the document was kept ask for the original
    /// once. Nothing is re-imported on its own.
    /// </summary>
    [RelayCommand]
    private async Task ReimportDocumentPage(MediaItem? item)
    {
        if (item is null || !DocumentImporter.IsRenderedPage(item.Path))
            return;

        string? original = null;
        if (!DocumentImporter.HasSource(item.Path))
        {
            original = _dialogs.OpenFile(new OpenFileRequest($"Elegí el documento original de «{item.Name}»",
                [new FileFilter("PDF y PowerPoint", ["*.pdf", "*.pptx", "*.ppt"])]));
            if (original is null)
                return;
        }

        NoteAction($"Volver a importar en alta calidad «{item.Name}»");
        StatusText = "Dibujando de nuevo las páginas del documento… puede tardar un rato.";
        var result = await DocumentImporter.ReimportAsync(item.Path, original);
        if (result.Error is not null)
        {
            StatusText = result.Error;
            return;
        }

        // The pictures changed under the same names; their small posters are
        // made again from the sharper pages.
        var folder = Path.GetDirectoryName(item.Path);
        var pages = _media.GetAll()
            .Where(m => m.Type == MediaType.Image
                        && string.Equals(Path.GetDirectoryName(m.Path), folder, StringComparison.OrdinalIgnoreCase))
            .ToList();
        foreach (var page in pages)
        {
            _thumbnails.Delete(page.ThumbnailPath);
            page.ThumbnailPath = _thumbnails.Create(page.Path, MediaType.Image, videoEngine: null);
            _media.Update(page);
        }

        LoadMedia();

        // A page on screen is shown again from the new file.
        if (pages.FirstOrDefault(p => p.Id == _presentation.Background?.Id) is { } onScreen)
            _presentation.RefreshBackground(Resolved(onScreen).Clone(), ResolveFill(onScreen));

        StatusText = $"{pages.Count} página(s) dibujadas de nuevo en alta calidad.";
    }

    [RelayCommand]
    private void OpenMediaLocation(MediaItem? item)
    {
        if (item is null || !File.Exists(item.Path))
        {
            StatusText = "No se encuentra el archivo.";
            return;
        }

        _shell.ShowInFolder(item.Path);
    }

    /// <summary>Right click → «Quitar de la biblioteca»: the whole selection when the card belongs to it.</summary>
    [RelayCommand]
    private void DeleteMedia(MediaItem? item)
    {
        if (item is not null)
            RemoveMedia(MediaTargets(item), alwaysAsk: false);
    }

    /// <summary>
    /// Takes media out of the library. One alone goes without asking, as it
    /// always did (the menu is a deliberate click); several — or Supr, which
    /// is easy to hit by accident — ask once, saying how many.
    /// </summary>
    private void RemoveMedia(IReadOnlyList<MediaItem> items, bool alwaysAsk)
    {
        if (items.Count == 0)
            return;

        if (alwaysAsk || items.Count > 1)
        {
            var what = items.Count == 1 ? $"«{items[0].Name}»" : $"{items.Count} medios";
            var answer = _textPrompt.Choose(
                "Quitar de la biblioteca",
                $"Se va a quitar {what} de la biblioteca. Los archivos de tu computadora no se borran "
                + "(sólo las páginas de un PDF o una presentación que el programa dibujó).",
                ["Quitar"]);
            if (answer != 0)
                return;
        }

        NoteAction(items.Count == 1 ? $"Quitar el medio «{items[0].Name}»" : $"Quitar {items.Count} medios");
        foreach (var item in items)
            RemoveMediaCore(item);

        MediaSelection.Clear();
        LoadMedia();
        StatusText = items.Count == 1
            ? $"«{items[0].Name}» quitado de la biblioteca."
            : $"{items.Count} medios quitados de la biblioteca.";
    }

    private void RemoveMediaCore(MediaItem item)
    {
        if (_presentation.Background?.Id == item.Id)
            _presentation.SetBackground(null);
        _media.Delete(item.Id);

        // A page of a PDF or a deck is a file this program made; taking the
        // item out of the library has to take the image with it.
        if (DocumentImporter.IsRenderedPage(item.Path))
            DocumentImporter.Forget(item.Path);

        // The same for the video made from a GIF.
        if (GifImporter.IsConverted(item.Path))
            GifImporter.Forget(item.Path);

        // And the picture brought in from Google Images, or the library's copy
        // of a sample background (it stays out: see BundledBackgrounds).
        if (IsDownloadedWebImage(item.Path) || IsSampleBackground(item.Path))
        {
            try
            {
                File.Delete(item.Path);
            }
            catch (IOException ex)
            {
                Log.Debug(ex, "No se pudo borrar la imagen bajada {Path}", item.Path);
            }
        }
    }
}
