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
    // ── Proyección de slides ─────────────────────────────────────

    [RelayCommand]
    private void ProjectSlide(SlideItemViewModel item)
    {
        // A click on «◀ Anterior» or «▶ Siguiente» only opens that chapter: the
        // operator may be looking for another passage with the screen cleared,
        // and picks the verse. The arrows still read straight across chapters.
        if (item.JumpTarget is { } jump)
        {
            // Like the chapter buttons: an old reference left in the search box
            // would send the next Enter back to it.
            BibleQuery = string.Empty;
            OpenJumpChapter(jump);
            return;
        }

        if (PreviewBeforeProject)
            ShowBeforeProjecting(item.Index);
        else
        {
            GoLiveSlide(item.Index);
            RememberLiveVerse(item.Index);
        }
    }

    private void OpenJumpChapter(BibleReference chapter)
    {
        if (SelectedBibleBook?.Number != chapter.BookNumber)
            SelectedBibleBook = BibleBooksAvailable.FirstOrDefault(b => b.Number == chapter.BookNumber);

        LoadBiblePassage(chapter);
    }

    [RelayCommand]
    private void ProjectFirstSlide() => GoLiveSlide(0);

    [RelayCommand]
    private void NextSlide() => Navigate(+1, isRepeat: false);

    [RelayCommand]
    private void PreviousSlide() => Navigate(-1, isRepeat: false);

    private readonly ArrowStepGate _arrowGate = new();

    /// <summary>
    /// One arrow press. A press that comes from a key held down (the keyboard's
    /// own repetition) never leaves the playlist item: it stops at the edge and
    /// says what another press does, so a held key can't run through the whole
    /// service, putting backgrounds on as it goes.
    /// </summary>
    public void Navigate(int direction, bool isRepeat)
    {
        var neighbour = _currentPlaylistIndex + direction;
        var hasNeighbour = _currentPlaylistIndex >= 0 && neighbour >= 0 && neighbour < PlaylistItems.Count;

        // A media item has no slides of its own: the arrows move between
        // playlist items (the slide grid still shows the previous item), so
        // every press is at the edge.
        // With nothing live it starts from the verse marked in the search (or
        // the first real slide), never from a chapter-jump card.
        var target = SlideStep.Target(LiveSlideIndex, PreviewSlideIndex, direction,
            Slides.Select(s => s.JumpTarget is not null).ToList());
        var atEdge = CurrentPlaylistItemIsMedia
            || target < 0 || target >= Slides.Count || LeavesPassage(direction);

        // At the end of the item, the arrow continues to the next playlist
        // item. For a Bible passage the item ends at its last planned verse,
        // not at the chapter's end (the whole chapter is loaded around it).
        // When there is no next item, the operator can keep reading past the
        // passage.
        switch (_arrowGate.Decide(atEdge, hasNeighbour, isRepeat))
        {
            case ArrowAction.Ignore:
                return;

            case ArrowAction.Hold:
                StatusText = EdgeMessage(direction, PlaylistItems[neighbour]);
                return;

            case ArrowAction.Cross:
                TryAdvancePlaylist(direction);
                return;

            default:
                if (!CurrentPlaylistItemIsMedia)
                {
                    GoLiveSlide(target);
                    RememberLiveVerseAfterDwell();
                }
                return;
        }
    }

    /// <summary>What the status bar says when an arrow stops at the edge of an item.</summary>
    private string EdgeMessage(int direction, PlaylistItem neighbour)
    {
        var current = _currentPlaylistIndex >= 0 && _currentPlaylistIndex < PlaylistItems.Count
            ? PlaylistItems[_currentPlaylistIndex].Type
            : PlaylistItemType.Media;
        var forward = direction > 0;
        var message = current switch
        {
            PlaylistItemType.Song => forward ? Textos.Proyeccion_Borde_FinCancion : Textos.Proyeccion_Borde_PrincipioCancion,
            PlaylistItemType.BiblePassage => forward ? Textos.Proyeccion_Borde_FinPasaje : Textos.Proyeccion_Borde_PrincipioPasaje,
            PlaylistItemType.Presentation => forward ? Textos.Proyeccion_Borde_FinPresentacion : Textos.Proyeccion_Borde_PrincipioPresentacion,
            _ => forward ? Textos.Proyeccion_Borde_FinElemento : Textos.Proyeccion_Borde_PrincipioElemento,
        };
        return string.Format(message, neighbour.Caption);
    }

    private bool CurrentPlaylistItemIsMedia
    {
        get
        {
            if (_currentPlaylistIndex < 0
                || _currentPlaylistIndex >= PlaylistItems.Count
                || PlaylistItems[_currentPlaylistIndex] is not { Type: PlaylistItemType.Media } item)
                return false;

            // A page of a presentation added on its own: projecting it opened
            // the whole presentation in the grid, so the arrows walk its pages
            // like in any presentation instead of jumping to the next entry.
            return !(IsPresentationOpen && Slides.Any(s => s.Page?.Id == item.MediaId));
        }
    }

    /// <summary>
    /// True when the live slide sits on the edge of the current playlist
    /// item's verse range and the next arrow press in this direction would
    /// step outside the planned passage.
    /// </summary>
    private bool LeavesPassage(int direction)
    {
        if (_currentPlaylistIndex < 0 || _currentPlaylistIndex >= PlaylistItems.Count)
            return false;

        // The edge in this direction is where entering from the opposite
        // direction would land (forward exit = VerseEnd, backward = VerseStart).
        var edge = PassageBoundarySlideIndex(PlaylistItems[_currentPlaylistIndex], -direction);
        return edge is int index && LiveSlideIndex == index;
    }

    /// <summary>Moves to the adjacent playlist item and projects it. False if not applicable.</summary>
    private bool TryAdvancePlaylist(int direction)
    {
        if (_currentPlaylistIndex < 0)
            return false;

        var target = _currentPlaylistIndex + direction;
        if (target < 0 || target >= PlaylistItems.Count)
            return false;

        var item = PlaylistItems[target];
        // An item that could not be loaded leaves the previous one in the
        // grid: nothing is projected, and its message stays in the status bar.
        // It is still the current entry, so the next arrow goes on past it.
        if (!LoadPlaylistItem(item, projectMedia: true))
            return true;

        // A media item projects itself when opened (ApplyBackground); putting a
        // slide live on top of it would paint the previous item's text over it.
        if (item.Type != PlaylistItemType.Media)
        {
            // Forward lands on the first slide, backward on the last, so
            // reading through the service is continuous in both directions. A
            // Bible passage bounds that to its own verse range (its item loads
            // the whole chapter; landing on verse 1 would be wrong).
            var projectable = Slides.Where(s => s.JumpTarget is null).ToList();
            var landing = PassageBoundarySlideIndex(item, direction)
                ?? (projectable.Count > 0
                    ? (direction > 0 ? projectable[0].Index : projectable[^1].Index)
                    : null);
            if (landing is int index)
            {
                GoLiveSlide(index);
                RememberLiveVerseAfterDwell();
            }
        }

        StatusText = string.Format(Textos.Proyeccion_Playlist, item.Caption);
        return true;
    }

    /// <summary>
    /// The slide to land on when arrowing into a Bible-passage playlist item:
    /// its first verse going forward, its last verse going backward. Null for
    /// other item types (or when the verse isn't in the loaded chapter).
    /// </summary>
    private int? PassageBoundarySlideIndex(PlaylistItem item, int direction)
    {
        if (item.Type != PlaylistItemType.BiblePassage || item.Chapter is not int chapter)
            return null;

        var verse = direction > 0 ? item.VerseStart : item.VerseEnd ?? item.VerseStart;
        if (verse is not int number)
            return null;

        var index = FindVerseSlide(chapter, number, lastPart: direction < 0);
        return index >= 0 ? index : null;
    }

    /// <summary>
    /// The slide showing a verse of the loaded chapter, or -1. A verse can
    /// share its slide with others (a paragraph of the TLA) or be split over
    /// several: then it is the first part, or the last one going backward.
    /// </summary>
    private int FindVerseSlide(int chapter, int verse, bool lastPart = false)
    {
        var matches = Slides.Where(s => s.Verses is { } v && v.Chapter == chapter && v.Contains(verse));
        return (lastPart ? matches.LastOrDefault() : matches.FirstOrDefault())?.Index ?? -1;
    }

    /// <param name="keepNamePlate">
    /// True when the live slide is only drawn again (a theme change). A song or
    /// a verse the operator projects takes the name plate off, so it is seen at
    /// once. (The quick text leaves it: see <see cref="GoLive"/>.)
    /// </param>
    private void GoLiveSlide(int index, bool keepNamePlate = false)
    {
        if (SelectedDisplay is null)
        {
            Log.Warning("GoLiveSlide({Index}) rechazado: no hay pantalla de salida seleccionada", index);
            StatusText = Textos.Proyeccion_SinPantalla;
            return;
        }

        if (index < 0 || index >= Slides.Count)
        {
            Log.Debug("GoLiveSlide({Index}) fuera de rango (slides: {Count})", index, Slides.Count);
            return;
        }

        // Whatever goes up now, the verse waiting to enter the history is gone.
        _verseDwellTimer?.Stop();

        var item = Slides[index];

        // A card of a presentation is a picture, never text.
        if (item.Page is { } page)
        {
            GoLivePage(index, page);
            return;
        }

        NoteAction(string.Format(Textos.Proyeccion_Accion_Diapositiva, index + 1, Slides.Count, item.Label));

        // Lyrics or a verse after the quick text: the media it sent away stays
        // off, as any foreground does when words go up.
        if (item.JumpTarget is null)
            _mediaUnderQuickText = null;

        // A foreground media takes the whole screen and hides the text: it is
        // an announcement, not a background. Projecting lyrics on top of one
        // means the operator is done with it, so it comes off.
        if (_presentation.Background is { Behavior: MediaBehavior.Foreground } foreground
            && item.JumpTarget is null)
        {
            // A presentation gives back what was behind before it.
            if (IsPresentationPageOnAir)
                RemovePageForText();
            else
                _presentation.SetBackground(null);
            Log.Debug("Fondo de primer plano «{Name}» retirado al proyectar texto", foreground.Name);

            // The song's own (or drawn) background was put when it first went
            // up, and the foreground has just taken it away with it: the song
            // puts it back now, or the screen stays black behind the words.
            _songBackgroundRunId = 0;
        }

        // Chapter jump cards never project themselves. Reached by the arrows
        // (a click goes through ProjectSlide), they load the target passage and
        // go live on its first verse (next) or its last verse (previous, so
        // backward reading is continuous) in one motion.
        if (item.JumpTarget is { } jump)
        {
            var jumpToEnd = item.JumpToEnd;

            OpenJumpChapter(jump);

            var landing = jumpToEnd
                ? Slides.LastOrDefault(s => s.JumpTarget is null)
                : Slides.FirstOrDefault(s => s.JumpTarget is null);
            if (landing is not null)
                GoLiveSlide(landing.Index, keepNamePlate);
            return;
        }

        // A background waiting on the PREVIEW goes on with the slide.
        TakePreviewChosenMediaAlong();

        if (!keepNamePlate)
            _presentation.HideNamePlate();

        var cameFromBible = _liveSlideOrigin == SlideOrigin.Bible;
        _liveSlideOrigin = item.Verses is not null ? SlideOrigin.Bible
            : item.IsSongSlide ? SlideOrigin.Song
            : SlideOrigin.None;
        _liveIsSermon = item.SectionId != 0 && SelectedSong?.IsSermon == true;
        _textLiveTitle = GridTitle;
        // A verse goes up at the size chosen with A− / A+ for its chapter.
        _liveVerseBase = null;
        _presentation.GoLive(item.Verses is { } live ? SizedVerse(item.Slide, live.Chapter) : item.Slide);
        SyncHighlightBox();
        LiveTitle = GridTitle;
        ShowOutputWindow();
        RememberOutputDisplay();
        IsProjecting = true;

        // A song reaching the screen may draw its own background. Done after
        // going live so the slide already exists and the output doesn't dip
        // into "background only" on the way.
        // Its title and end slides too: the end one is there for the background.
        if (item.IsSongSlide)
        {
            // Another song: a slide's own background of the last one gives back what it covered.
            if (SelectedSong?.Id != _songBackgroundRunId)
                LeaveSlideBackground();

            // Its own background first; only a song without one draws at random.
            // A slide with a background of its own puts that one instead.
            var slideOwn = SlideBackgroundOf(item);
            if (!ApplySongOwnBackground(put: slideOwn is null) && slideOwn is null)
                ApplyRandomBackgroundForSong();
            ApplySlideOwnBackground(slideOwn);
            NoteSongProjected();
        }
        else
        {
            LeaveSlideBackground();
            _songBackgroundRunId = 0;

            // The first verse after something else puts the Bible's own background, if it has one.
            if (item.Verses is not null && !cameFromBible)
                ApplyBibleOwnBackground();
        }

        LiveSlideIndex = index;
        PreviewSlideIndex = -1;
        foreach (var slide in Slides)
        {
            slide.IsLive = slide.Index == index;
            slide.IsPreviewed = false;
        }

        RefreshSlideOnAir();
        PreviewSlide = index + 1 < Slides.Count ? Slides[index + 1].Slide : null;

        // The stage display needs the label of what is live and the text of
        // what follows, skipping the Bible's chapter-jump cards.
        Projection.SlideLabel = item.Label;
        Projection.NextSlide = Slides
            .Skip(index + 1)
            .FirstOrDefault(s => s.JumpTarget is null)?.Slide;

        Log.Debug("Slide {Index} en vivo: {Label}", index, item.Label);
        StatusText = string.Format(Textos.Proyeccion_EnVivoDiapositiva, index + 1, Slides.Count, Keys("F1 Black · F2 Clear · F3 Logo."));
    }

    // ── Texto rápido ─────────────────────────────────────────────

    partial void OnQuickTextChanged(string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            PreviewSlide = QuickSlide(value.Trim());
    }

    partial void OnQuickTextFontChanged(string value)
    {
        _settings.Set(QuickTextFontKey, value);
        if (!string.IsNullOrWhiteSpace(QuickText))
            PreviewSlide = QuickSlide(QuickText.Trim());
    }

    /// <summary>
    /// The quick text as a slide: the songs' theme, with the typeface chosen
    /// for the quick text when there is one. A name plate does not hide it: it
    /// moves up above the plate (<see cref="QuickTextBesidePlate"/>).
    /// </summary>
    private SlideContent QuickSlide(string text) =>
        new(text, Theme: DefaultSongTheme,
            Override: string.IsNullOrWhiteSpace(QuickTextFont) ? null : new SlideOverride(FontFamily: QuickTextFont.Trim()),
            BesideNamePlate: true);

    [RelayCommand]
    private void GoLive()
    {
        if (string.IsNullOrWhiteSpace(QuickText) || SelectedDisplay is null)
            return;

        // A page of a presentation would hide the words: it comes off, as it
        // does for a song.
        if (IsPresentationPageOnAir)
            RemovePageForText();
        else
            StepAsideForQuickText();

        _liveSlideOrigin = SlideOrigin.QuickText;
        _textLiveTitle = Textos.Proyeccion_TextoRapido;
        // The name plate stays: the quick text goes above it (the subject of
        // the message under the preacher's name). Songs and verses still take it off.
        _presentation.GoLive(QuickSlide(QuickText.Trim()));
        SyncHighlightBox();
        ShowOutputWindow();
        RememberOutputDisplay();
        IsProjecting = true;

        LiveSlideIndex = -1;
        foreach (var slide in Slides)
            slide.IsLive = false;
        RefreshSlideOnAir();

        // Quick text stands alone: nothing follows it on the stage display.
        Projection.SlideLabel = Textos.Proyeccion_TextoRapido;
        LiveTitle = Textos.Proyeccion_TextoRapido;
        Projection.NextSlide = null;

        StatusText = Keys(Textos.Proyeccion_TextoRapidoEnVivo);
    }

    /// <summary>
    /// The picture or video in the foreground that the quick text sent away,
    /// waiting to come back when the quick text comes off (F2). Anything else
    /// that takes the screen in the meantime forgets it.
    /// </summary>
    private MediaItem? _mediaUnderQuickText;

    /// <summary>
    /// A media in the foreground hides the words: while the quick text is up
    /// the screen behind it goes black, and the media is kept to come back.
    /// </summary>
    private void StepAsideForQuickText()
    {
        var background = _presentation.Background;
        if (!QuickTextOverMedia.Hides(background))
            return;

        _mediaUnderQuickText = QuickTextOverMedia.ComesBack(background) ? background : null;
        StopAfterImageTimer();
        _presentation.SetBackground(null);
        Log.Debug("Primer plano «{Name}» apartado mientras está el texto rápido", background!.Name);
    }

    /// <summary>The quick text came off (F2): the media it sent away comes back.</summary>
    private void BringBackMediaUnderQuickText()
    {
        if (_mediaUnderQuickText is not { } media)
            return;

        _mediaUnderQuickText = null;
        ApplyBackgroundCore(CurrentMedia(media));
        Log.Debug("Primer plano «{Name}» de vuelta al sacar el texto rápido", media.Name);
    }

    // ── Notas para la plataforma ─────────────────────────────────

    /// <summary>
    /// The preacher's outline. It only ever reaches the stage display, so
    /// unlike everything else in this panel it does not need the projector on.
    /// </summary>
    [RelayCommand]
    private void ShowStageNotes()
    {
        if (string.IsNullOrWhiteSpace(StageNotesText))
            return;

        var notes = StageNotesText.Trim();
        _presentation.SetStageNotes(notes);
        _settings.Set(StageNotesKey, notes);
        _patternStage.Happens(ScreenEvent.NotesShown); // on a stage the test pattern opened: it stays

        StatusText = IsStageVisible
            ? Textos.Proyeccion_Notas_EnEscenario
            : Textos.Proyeccion_Notas_Guardadas;
    }

    [RelayCommand]
    private void HideStageNotes()
    {
        _presentation.SetStageNotes(null);
        StatusText = Textos.Proyeccion_Notas_Fuera;
    }

    // ── Aviso al pie ─────────────────────────────────────────────

    [RelayCommand]
    private void ShowOverlay()
    {
        if (string.IsNullOrWhiteSpace(OverlayText) || SelectedDisplay is null)
            return;

        _presentation.ShowOverlay(OverlayText.Trim());
        ShowOutputWindow();
        IsProjecting = true;
        StatusText = Textos.Proyeccion_Aviso_Visible;
    }

    [RelayCommand]
    private void HideOverlay()
    {
        _presentation.HideOverlay();
        StatusText = Textos.Proyeccion_Aviso_Retirado;
    }

    // ── Estados de salida ────────────────────────────────────────

    /// <summary>
    /// Keeps the screen for the next time the program opens. «Only the stream»
    /// is never kept: left on by mistake, a service with the projector would
    /// start with no window to show it.
    /// </summary>
    private void RememberOutputDisplay()
    {
        if (SelectedDisplay is not { BroadcastOnly: false } display)
            return;

        // The new key is what the program goes by from 1.4.1 on (see
        // FloatingOutput.Remembered); the old one stays for an older version.
        _settings.Set(OutputChoiceKey, display.Info.DeviceName);
        _settings.Set(OutputDisplayKey, display.Info.DeviceName);
        RememberMonitor(OutputMonitorKey, display.Info);
    }

    /// <summary>The list is being filled again: the choices it makes are not the operator's.</summary>
    private bool _refreshingDisplays;

    /// <summary>
    /// Opens the output window on the selected screen. With «only the stream»
    /// there is no window: going live then only means the pages for OBS, the
    /// phone and the stage carry the words, and a window left open from before
    /// comes down so it stops covering the program.
    /// </summary>
    /// <param name="goingLive">Something was sent to the output (not just the output changing place).</param>
    private void ShowOutputWindow(bool goingLive = true)
    {
        if (SelectedDisplay is null)
            return;

        // The output is the operator's now: taking the test pattern away no longer turns it off.
        _patternOutput.Happens(goingLive ? ScreenEvent.Projected : ScreenEvent.Moved);

        // Something goes on the air (the screen or only the stream): the
        // first time each day, the anonymous count of use hears about it.
        UsageReporter.NoteProjected(_settings);

        if (SelectedDisplay.BroadcastOnly)
        {
            if (_projection.IsOutputVisible)
                _projection.HideOutput();
            return;
        }

        _projection.EnsureVisible(SelectedDisplay.Info);
    }

    /// <summary>
    /// Changing the choice while live: to «only the stream» the window comes
    /// down and the stream goes on; back to a screen, the window opens there.
    /// </summary>
    partial void OnSelectedDisplayChanged(DisplayOption? oldValue, DisplayOption? newValue)
    {
        // Picked by hand in the list: kept for the next time, even without
        // going live. (A choice the program makes while filling the list is
        // not kept: a projector still off at start must not lose its place.)
        if (!_refreshingDisplays)
        {
            _outputGuessed = false;
            RememberOutputDisplay();
        }

        if (!IsProjecting || newValue is null)
            return;

        if (newValue.BroadcastOnly)
        {
            ShowOutputWindow(goingLive: false);
            StatusText = Textos.Proyeccion_SoloTransmision;
        }
        else if (oldValue?.BroadcastOnly == true || newValue.Floating || oldValue?.Floating == true)
        {
            // Into or out of the floating window: the output moves to the new place.
            ShowOutputWindow(goingLive: false);
            StatusText = newValue.Floating
                ? Textos.Proyeccion_EnVentana
                : string.Format(Textos.Proyeccion_EnPantalla, newValue.Label);
        }
    }

    /// <summary>Turns the output window on (if a display is selected).</summary>
    private bool EnsureOutputOn()
    {
        if (SelectedDisplay is null)
        {
            StatusText = Textos.Proyeccion_SinPantalla;
            return false;
        }

        ShowOutputWindow();
        IsProjecting = true;
        return true;
    }

    [RelayCommand]
    private void ToggleOutput()
    {
        if (IsProjecting)
        {
            _projection.HideOutput();
            IsProjecting = false;
            StatusText = IsBroadcastOnly ? Textos.Proyeccion_TransmisionApagada : Textos.Proyeccion_SalidaApagada;
        }
        else if (EnsureOutputOn())
        {
            StatusText = IsBroadcastOnly
                ? Textos.Proyeccion_SoloObs
                : Textos.Proyeccion_SalidaEnVivo;
        }
    }

    [RelayCommand]
    private void ToggleClear()
    {
        // With the output off the key turns it on showing what it names; it
        // must not «toggle back» from a state left over from before.
        if (IsProjecting) _presentation.ToggleClear(); else _presentation.ShowState(OutputState.Clear);

        // The quick text came off: the media it sent away comes back. Back on
        // (F2 again), it sends the media away again.
        if (_presentation.State == OutputState.Clear)
            BringBackMediaUnderQuickText();
        else if (_presentation.State == OutputState.Content && _liveSlideOrigin == SlideOrigin.QuickText)
            StepAsideForQuickText();

        // Clear, Black and Logo take the name plate off too, from every screen.
        _presentation.HideNamePlate();
        EnsureOutputOn();
    }

    [RelayCommand]
    private void ToggleBlack()
    {
        NoteAction(Textos.Proyeccion_Accion_Black);
        if (IsProjecting) _presentation.ToggleBlack(); else _presentation.ShowState(OutputState.Black);
        _presentation.HideNamePlate();
        EnsureOutputOn();
    }

    [RelayCommand]
    private void ToggleLogo()
    {
        if (IsProjecting) _presentation.ToggleLogo(); else _presentation.ShowState(OutputState.Logo);
        _presentation.HideNamePlate();
        EnsureOutputOn();
    }

    /// <summary>
    /// The Esc key switches the output off at once. (For a while it asked for
    /// two presses; the 15/11 test asked to go back to one.)
    /// </summary>
    [RelayCommand]
    private void EscapeOutput()
    {
        if (IsProjecting)
            HideOutput();
    }

    [RelayCommand]
    private void HideOutput()
    {
        _projection.HideOutput();
        IsProjecting = false;
        StatusText = IsBroadcastOnly ? Textos.Proyeccion_TransmisionApagada : Textos.Proyeccion_SalidaApagada;
    }

    private void UpdateStateFlags()
    {
        IsClearActive = _presentation.State == OutputState.Clear;
        IsBlackActive = _presentation.State == OutputState.Black;
        IsLogoActive = _presentation.State == OutputState.Logo;
        IsOverlayActive = _presentation.OverlayMessage is not null;
        UpdateCountdownBar();
        IsStageNotesActive = _presentation.StageNotes is not null;
        HasBackground = _presentation.Background is not null;
        UpdateBackgroundSoundFlags();

        // A page of a presentation stops being «on screen» the moment
        // anything else takes the background.
        if (_livePageId != 0 && _presentation.Background?.Id != _livePageId)
            _livePageId = 0;

        UpdateOnAir();

        // The live page switches itself off the moment anything else takes the
        // background (or it is cleared): the button must follow.
        IsWebLive = _presentation.Background is { Type: MediaType.Web };
        IsWindowLive = _presentation.Background is { Type: MediaType.Window };

        // Show the blur the current background carries, without saving it back.
        var blur = _presentation.Background?.Blur ?? 0;
        if (Math.Abs(BackgroundBlur - blur) > 0.01)
            BackgroundBlur = blur;

        // And the brightness of its tab (darker «Fondos», say).
        SyncBackgroundBrightness();

        SyncPlaybackTimer();
    }
}
