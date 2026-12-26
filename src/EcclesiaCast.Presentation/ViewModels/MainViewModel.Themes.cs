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
    // ── Pantallas ────────────────────────────────────────────────

    [RelayCommand]
    private void RefreshDisplays()
    {
        var all = _displayProvider.GetDisplays();
        var saved = SelectedDisplay?.Info.DeviceName
            ?? FloatingOutput.Remembered(all, _settings.Get(OutputChoiceKey), _settings.Get(OutputDisplayKey));
        var savedStage = SelectedStageDisplay?.Info.DeviceName ?? _settings.Get(StageDisplayKey);
        if (_operatorScreen.GuardsTheChoice)
        {
            // Before the list is emptied: the box of the window lets go of its choice then.
            saved = GuardedName(SelectedDisplay, all, saved, OutputMonitorKey, ref _outputGuessed);
            savedStage = GuardedName(SelectedStageDisplay, all, savedStage, StageMonitorKey, ref _stageGuessed);
        }

        _refreshingDisplays = true;
        Displays.Clear();
        StageDisplays.Clear();

        // An ordinary window (to share by Discord, or with a single screen). With
        // one screen only it goes first: a full screen there covers the program.
        // Where there is no such window (not on a Mac yet) the list has no entry,
        // and the choice below falls back to the first screen.
        var hasFloating = _platformInfo.IsAvailable(Feature.FloatingOutput);
        var floating = new DisplayOption(FloatingOutput.For(FloatingOutputSettings.Current.Shape), Textos.Principal_Salida_EnVentana);
        if (hasFloating && FloatingOutput.GoesFirst(all))
            Displays.Add(floating);

        for (var i = 0; i < all.Count; i++)
        {
            var d = all[i];
            var label = string.Format(d.IsPrimary ? Textos.Salida_Pantalla_Principal : Textos.Salida_Pantalla_Otra, i + 1, d.Width, d.Height);
            Displays.Add(new DisplayOption(d, label));
            StageDisplays.Add(new DisplayOption(d, label));
        }

        if (hasFloating && !FloatingOutput.GoesFirst(all))
            Displays.Add(floating);

        // The last entry opens no window at all: the words go only to the pages
        // for OBS. The stage never lands on it, so it stays out of that list.
        Displays.Add(new DisplayOption(BroadcastOnlyOutput.For(all), Textos.Principal_Salida_SoloTransmisionItem));

        // The remembered one; else, with a single screen, the window; else the
        // projector. The stream-only entry is only ever picked by hand.
        // (Refreshing the list keeps whatever is chosen, «only the stream» too.)
        saved = DisplayMemory.Resolve(saved, all);
        var start = FloatingOutput.StartingChoice(all, saved);
        var chosen =
            Displays.FirstOrDefault(o => o.Info.DeviceName == saved)
            ?? Displays.FirstOrDefault(o => o.Info.DeviceName == start)
            ?? Displays.FirstOrDefault();
        if (_operatorScreen.GuardsTheChoice && Displays.All(o => o.Info.DeviceName != saved))
            chosen = AwayFromTheOperator(all, saved, chosen);
        SelectedDisplay = chosen;

        // The stage goes anywhere but the congregation's screen.
        savedStage = DisplayMemory.Resolve(savedStage, all);
        var stage = StageDisplays.FirstOrDefault(o => o.Info.DeviceName == savedStage);
        if (stage is null)
        {
            var others = StageDisplays.Where(o => o.Info.DeviceName != SelectedDisplay?.Info.DeviceName).ToList();
            stage = others.FirstOrDefault();
            if (_operatorScreen.GuardsTheChoice)
            {
                var spare = DisplayMemory.Spare(others.Select(o => o.Info), _operatorScreen.Holds);
                stage = others.FirstOrDefault(o => o.Info == spare) ?? (savedStage is null ? stage : null);
            }
        }

        SelectedStageDisplay = stage;
        _refreshingDisplays = false;
    }

    /// <summary>
    /// The output when there is nothing remembered to go by: a screen that is
    /// not the operator's; else the window; else, only if nothing was ever
    /// chosen, the usual one. With a screen remembered and missing and only the
    /// operator's left, none: the operator picks it.
    /// </summary>
    private DisplayOption? AwayFromTheOperator(IReadOnlyList<DisplayInfo> all, string? saved, DisplayOption? usual)
    {
        // With a single screen the window already goes first.
        if (usual is null || usual.Floating || !_operatorScreen.Holds(usual.Info))
            return usual;

        if (DisplayMemory.Spare(all, _operatorScreen.Holds) is { } spare)
            return Displays.First(o => o.Info == spare);

        return Displays.FirstOrDefault(o => o.Floating) ?? (saved is null ? usual : null);
    }

    // ── Temas ────────────────────────────────────────────────────

    private SlideTheme DefaultSongTheme =>
        Resolve(ThemeSeeder.GetDefaultId(_settings, ThemeSeeder.DefaultSongThemeKey));

    private SlideTheme DefaultBibleTheme =>
        Resolve(ThemeSeeder.GetDefaultId(_settings, ThemeSeeder.DefaultBibleThemeKey));

    /// <summary>
    /// Whether «Selah» and the Psalm headings are shown, as the Bible theme
    /// says. Every place that shows a verse's text asks, so the search results
    /// read like the slides do.
    /// </summary>
    private bool ShowSelahAndTitles => DefaultBibleTheme.ShowSelahAndTitles;

    private SlideTheme Resolve(int? themeId) =>
        (themeId is int id ? _themes.Get(id) : null) ?? SlideTheme.Fallback;

    private SlideTheme ResolveSongTheme(Song song) =>
        song.ThemeId is int id ? _themes.Get(id) ?? DefaultSongTheme : DefaultSongTheme;

    [RelayCommand]
    private void OpenThemes()
    {
        if (!_themeManager.Show())
            return;

        SyncBibleSplit();

        // Re-render whatever is on the grid with the fresh themes, keeping
        // the live slide projected.
        RebuildSlidesPreservingLive(() =>
        {
            if (_currentPassage is not null)
                LoadBiblePassage(_currentPassage);
            else if (SelectedSong is not null)
                BuildSongSlides();
        });
        StatusText = Textos.Temas_Actualizados;
    }

    /// <summary>Rebuilds the slide grid and re-projects the slide that was live.</summary>
    private void RebuildSlidesPreservingLive(Action rebuild)
    {
        var live = LiveSlideIndex >= 0 && LiveSlideIndex < Slides.Count
            ? Slides[LiveSlideIndex]
            : null;

        // Which part of a split verse was live, to land on the same one.
        var part = live?.Verses is { } before
            ? live.Index - FindVerseSlide(before.Chapter, before.FirstVerse)
            : 0;

        // The verse marked as next stays marked too, instead of falling back
        // to the chapter's first one.
        var previewed = BibleSlideAt(PreviewSlideIndex);

        // The slide last projected is only put up again when it really is on
        // the air: otherwise (cleared, black, a page or another media took the
        // screen) the rebuild would bring a dismissed slide back by itself.
        var wasOnAir = IsGridOnAir;

        // In a song, the slide is found again by the place of its section and
        // which piece of it it was: a long section is cut into several slides
        // with the same label, and the label alone lands on the first one.
        var liveSpot = SongSlideSpot(live);
        var previewedSpot = PreviewSlideIndex >= 0 && PreviewSlideIndex < Slides.Count
            ? SongSlideSpot(Slides[PreviewSlideIndex])
            : null;
        var previewedLabel = previewedSpot is null ? null : Slides[PreviewSlideIndex].Label;

        rebuild();

        if (previewed is not null && FindVerseSlide(previewed.Chapter, previewed.FirstVerse) is var marked and >= 0)
            SetPreviewIndex(marked);
        else if (previewedSpot is { } spot && SongSlideAt(spot, previewedLabel) is var seen and >= 0)
            SetPreviewIndex(seen);

        if (live is null || !wasOnAir)
            return;

        // A verse is found by its number, not its label: after a theme change
        // it may take more or fewer slides, and its label changes with it.
        // With fewer parts than before, the last one is the nearest to what
        // was being read.
        int index;
        if (live.Verses is { } verses)
        {
            index = FindVerseSlide(verses.Chapter, verses.FirstVerse);
            if (index >= 0 && part > 0)
                index = Math.Min(index + part, FindVerseSlide(verses.Chapter, verses.FirstVerse, lastPart: true));
        }
        else if (live.IsSongExtra)
        {
            // The title or end slide: itself again, never a section that happens to be called «Final».
            index = Slides.ToList().FindIndex(s => s.IsSongExtra && s.Label == live.Label);
        }
        else
        {
            index = liveSpot is { } spot ? SongSlideAt(spot, live.Label) : -1;
            if (index < 0)
                index = Slides.ToList().FindIndex(s => !s.IsSongExtra && s.Label == live.Label);
        }

        if (index >= 0)
            _patternOutput.Happens(ScreenEvent.LiveSlideRedrawn, () => GoLiveSlide(index, keepNamePlate: true));
    }

    /// <summary>Where a song slide sits: the place of its section among the song's and the piece of that section it is.</summary>
    private (int Section, int Piece)? SongSlideSpot(SlideItemViewModel? slide)
    {
        if (slide is null || slide.SectionId == 0)
            return null;

        var section = -1;
        var firstOfSection = 0;
        var lastId = 0;
        for (var i = 0; i <= slide.Index && i < Slides.Count; i++)
        {
            if (Slides[i].SectionId == lastId)
                continue;
            lastId = Slides[i].SectionId;
            section++;
            firstOfSection = i;
        }

        return (section, slide.Index - firstOfSection);
    }

    /// <summary>
    /// The slide at a place found by <see cref="SongSlideSpot"/>, or -1 when
    /// the song no longer has it or it is another section (one was added or
    /// removed): then the caller falls back to the label.
    /// </summary>
    private int SongSlideAt((int Section, int Piece) spot, string? label)
    {
        var section = -1;
        var lastId = 0;
        for (var i = 0; i < Slides.Count; i++)
        {
            // The song's title and end slides are no section of it.
            if (Slides[i].IsSongExtra)
                continue;
            if (Slides[i].SectionId == 0)
                return -1;
            if (Slides[i].SectionId != lastId)
            {
                lastId = Slides[i].SectionId;
                section++;
            }

            if (section != spot.Section)
                continue;

            var last = i;
            while (last + 1 < Slides.Count && Slides[last + 1].SectionId == lastId)
                last++;
            var index = Math.Min(i + spot.Piece, last);
            return Slides[index].Label == label ? index : -1;
        }

        return -1;
    }
}
