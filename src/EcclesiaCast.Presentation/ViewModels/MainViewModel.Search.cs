using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Presentation.Remote;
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
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Presentation.ViewModels;

public sealed partial class MainViewModel
{
    // ── Búsqueda global ──────────────────────────────────────────

    /// <summary>
    /// One box over the whole library. Each panel had its own search, so
    /// finding a word meant first guessing whether it was a song, a verse or
    /// a video — and mid-service there is no time to guess.
    /// </summary>
    [RelayCommand]
    private void SearchEverything()
    {
        var hit = _globalSearch.Show(SearchEverywhere, SearchText);
        if (hit is not null)
            OpenSearchHit(hit);
    }

    /// <summary>Loads what a search result points at (song, verse or media), as the operator's box and the phone's both do.</summary>
    private void OpenSearchHit(SearchHit hit)
    {
        switch (hit.Kind)
        {
            case SearchHitKind.Song when FindInLibrary(hit.Id) is { } song:
                SetTabFromNavigation(false);
                SelectedSong = song;
                StatusText = string.Format(Textos.Busqueda_CancionCargada, song.Title);
                break;

            case SearchHitKind.Verse:
                SetTabFromNavigation(true);
                // The verse opens in the version it was found in, not in
                // whichever one happened to be selected.
                if (BibleVersionOptions.FirstOrDefault(o => o.Info.Id == hit.Id) is { } found)
                    SelectSoloVersion(found);
                BibleQuery = hit.Reference ?? hit.Title;
                StatusText = string.Format(Textos.Busqueda_Cargado, hit.Title);
                break;

            case SearchHitKind.Media when MediaItems.FirstOrDefault(m => m.Id == hit.Id) is { } media:
                SelectedMediaTab = media.Category;
                ApplyBackground(media);
                break;
        }
    }

    /// <summary>
    /// Looks through songs, every Bible version and the media library at
    /// once. Capped per kind so one enormous group cannot bury the others.
    /// </summary>
    private IReadOnlyList<SearchHit> SearchEverywhere(string query)
    {
        var hits = new List<SearchHit>();

        // «juan 3 16» is a place in the Bible, not words to look for: it comes first.
        if (ReferenceHit(query) is { } place)
            hits.Add(place);

        // A song whose NAME is what was typed goes first, then one whose name
        // starts or contains it, then the artist, and last the ones that only
        // have it in the lyrics. Alphabetical order alone buried «Hay Libertad»
        // under every song that says «hay libertad» in its words.
        foreach (var song in _songs.Search(query)
                     .OrderBy(s => SongMatchRank(s, query))
                     .ThenBy(s => s.Title, StringComparer.CurrentCultureIgnoreCase)
                     .Take(12))
        {
            var rank = SongMatchRank(song, query);
            hits.Add(new SearchHit(
                SearchHitKind.Song, song.Id, "♪", song.Title,
                song.IsSermon ? Textos.Busqueda_Sermon : rank >= 3 ? Textos.Busqueda_EnLaLetra : string.IsNullOrWhiteSpace(song.Artist) ? Textos.Busqueda_Cancion : song.Artist));
        }

        // Every installed version is searched, and each result says which one
        // it came from: the same phrase reads differently in each translation.
        // The cap is per version so one of them cannot bury the others.
        var perVersion = Math.Clamp(24 / Math.Max(1, BibleVersionOptions.Count), 4, 12);
        foreach (var option in BibleVersionOptions)
        {
            foreach (var verse in BibleTextCleaner.ForList(_bibles.SearchText(option.Info.Id, query, perVersion), ShowSelahAndTitles))
            {
                var shown = Shown(verse);
                hits.Add(new SearchHit(
                    SearchHitKind.Verse, option.Info.Id, "†",
                    $"{shown.Reference} · {option.Info.Abbreviation}", Shorten(verse.Text),
                    verse.BookNumber, verse.Chapter, verse.Verse, shown.Reference));
            }
        }

        foreach (var media in MediaItems.Where(m => m.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).Take(8))
        {
            hits.Add(new SearchHit(
                SearchHitKind.Media, media.Id,
                media.Type switch { MediaType.Image => "▣", MediaType.Web => "🌐", _ => "▶" }, media.Name, media.Category));
        }

        return hits;
    }

    /// <summary>0 = the title is exactly what was typed, 1 = it starts with it, 2 = it has it (or the artist does), 3 = only the lyrics do.</summary>
    private static int SongMatchRank(Song song, string query)
    {
        var wanted = SongTitles.Normalize(query);
        var title = SongTitles.Normalize(song.Title);
        if (wanted.Length == 0)
            return 3;

        if (title == wanted)
            return 0;
        if (title.StartsWith(wanted, StringComparison.Ordinal))
            return 1;
        return title.Contains(wanted, StringComparison.Ordinal) || SongTitles.Normalize(song.Artist).Contains(wanted, StringComparison.Ordinal)
            ? 2
            : 3;
    }

    /// <summary>
    /// The search result for what looks like a Bible reference («juan 3 16»,
    /// «sal 23», «1 co 13 4-7»), in the version that is selected: opening it
    /// loads the chapter with the verse picked, as typing it in the Bible box
    /// does. Null when it is not a reference or the version does not have it.
    /// </summary>
    private SearchHit? ReferenceHit(string query)
    {
        var reference = ParseReference(query);
        var version = PrimaryVersion ?? BibleVersionOptions.FirstOrDefault()?.Info;
        if (reference is null || version is null)
            return null;

        var passage = _bibles.GetPassage(version.Id, reference);
        if (passage.Count == 0)
            return null;

        var first = passage[0];
        var place = reference.VerseStart is null
            ? $"{first.BookName} {reference.Chapter}"
            : reference.VerseEnd is { } end && end != reference.VerseStart
                ? $"{first.BookName} {reference.Chapter}:{reference.VerseStart}-{end}"
                : $"{first.BookName} {reference.Chapter}:{reference.VerseStart}";

        if (BibleBookLanguages.Has(UiLanguage.Current))
            place = FormatReference(reference);

        var detail = reference.VerseStart is null
            ? string.Format(Textos.Busqueda_CapituloCompleto, passage.Count)
            : Shorten(string.Join(' ', BibleTextCleaner.ForList(passage, ShowSelahAndTitles).Select(v => v.Text)));

        return new SearchHit(
            SearchHitKind.Verse, version.Id, "†", $"{place} · {version.Abbreviation}", detail,
            reference.BookNumber, reference.Chapter, reference.VerseStart ?? 0, place);
    }

    /// <summary>
    /// The whole library is one file, so a backup is one file too. Volunteers
    /// were being told to go find it in AppData; now it is a menu item.
    /// </summary>
    [RelayCommand]
    private void SaveBackup() => _backup.SaveBackup();

    [RelayCommand]
    private void RestoreBackup() => _backup.RestoreBackup();

    /// <summary>
    /// Pictures, videos or music the library points at but that are not where
    /// it says: after a copy from another computer, or files moved to another
    /// folder. Found by name in a folder the operator picks.
    /// </summary>
    [RelayCommand]
    private void FindMissingFiles()
    {
        if (!_backup.FindMissingFiles())
            return;

        ReloadAfterRelink();
        StatusText = Textos.Busqueda_ArchivosEncontrados;
    }

    /// <summary>
    /// The lists that show files, read again after the library was pointed
    /// at files found in a folder (also right after a restore on the Mac,
    /// whose window is already up when it asks).
    /// </summary>
    public void ReloadAfterRelink()
    {
        LoadMedia(SelectedMediaTab);
        LoadLogos(SelectedLogo?.Id);
        LoadAudioTracks();
    }

    [RelayCommand]
    private void OpenLogos()
    {
        if (!_logoManager.Show())
            return;

        LoadLogos(null);
        RefreshLightCopies();
        // Re-apply so the output picks up an edited logo without a toggle.
        _presentation.SetActiveLogo(SelectedLogo);
        StatusText = Textos.Busqueda_LogosActualizados;
    }

    /// <summary>
    /// Puts the active logo behind the lyrics as a background, blurred by the
    /// amount set for it — the usual "our logo, softened, under the words".
    /// </summary>
    [RelayCommand]
    private void UseLogoAsBackground()
    {
        if (SelectedLogo is not { CanBeBackground: true } logo)
        {
            StatusText = Textos.Busqueda_LogoNoSirve;
            return;
        }

        _presentation.SetBackground(LogoBackground(logo));
        BackgroundBlur = logo.BackgroundBlur;

        // The logo is a background now, not the Logo state.
        if (IsLogoActive)
            _presentation.ToggleLogo();

        EnsureOutputOn();
        StatusText = string.Format(Textos.Busqueda_LogoDeFondo, logo.Name, logo.BackgroundBlur);
    }

    /// <summary>
    /// Wraps a logo as a background media item. Its id is negative so the rest
    /// of the app can tell it apart from a real library item and never tries
    /// to write it back to the media table.
    /// </summary>
    private static MediaItem LogoBackground(Logo logo)
    {
        var media = logo.AsFramedMedia();
        media.Behavior = MediaBehavior.Background;
        media.Muted = true;
        media.Blur = logo.BackgroundBlur;
        return media;
    }
}
