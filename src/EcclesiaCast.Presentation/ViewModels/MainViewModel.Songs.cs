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
using EcclesiaCast.Data;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Presentation.ViewModels;

public sealed partial class MainViewModel
{
    // ── Pestañas de biblioteca ───────────────────────────────────

    [RelayCommand]
    private void ShowSongsTab() => ChooseLibraryTab(sermons: false);

    [RelayCommand]
    private void ShowBibleTab() => IsBibleTabActive = true;

    // ── Canciones ────────────────────────────────────────────────

    private const string SongMaxLinesKey = "songs.maxLinesPerSlide";

    /// <summary>
    /// The most lines a slide of a song shows (1 to 4; 0 is all of the block).
    /// The song keeps its blocks whole: only the slides are cut, so the editor,
    /// the stream and the stage all see the same pieces.
    /// </summary>
    [ObservableProperty]
    private int _songMaxLines;

    /// <summary>The grid holds a song: the only case where the lines-per-slide choice applies.</summary>
    [ObservableProperty]
    private bool _isSongOpen;

    /// <summary>Which theme the open song uses, for the button over its slides («Tema principal», «Tema propio»…).</summary>
    [ObservableProperty]
    private string _songThemeLabel = string.Empty;

    [ObservableProperty]
    private string _songThemeHint = string.Empty;

    private void UpdateSongThemeLabel(Song song)
    {
        switch (new SongThemes(_themes, _songs).StateOf(song))
        {
            case SongThemeState.Own:
                SongThemeLabel = Textos.Canciones_Tema_Propio;
                SongThemeHint = Textos.Canciones_Tema_PropioAyuda;
                break;
            case SongThemeState.Chosen:
                SongThemeLabel = string.Format(Textos.Canciones_Tema_Con, ResolveSongTheme(song).Name);
                SongThemeHint = Textos.Canciones_Tema_ConAyuda;
                break;
            default:
                SongThemeLabel = Textos.Canciones_Tema_Principal;
                SongThemeHint = Textos.Canciones_Tema_PrincipalAyuda;
                break;
        }
    }

    /// <summary>
    /// The song's «🎨 Tema» button and «Tema de esta canción…»: the gallery of
    /// its looks (the main theme, the other themes and the ready-made looks,
    /// each drawn with the song), and from it the theme editor to touch up.
    /// A look of its own is a theme the main theme no longer reaches.
    /// </summary>
    [RelayCommand]
    private void EditSongTheme()
    {
        if (SelectedSong is null)
            return;

        if (SelectedSong.IsSermon)
        {
            ChooseLookFor(SelectedSong);
            return;
        }

        ChooseLookFor(_songs.Get(SelectedSong.Id) ?? SelectedSong);
    }

    [RelayCommand]
    private void EditSongThemeFor(Song? song)
    {
        if (song is null)
            return;
        SelectedSong = Songs.FirstOrDefault(s => s.Id == song.Id) ?? song;
        EditSongTheme();
    }

    private void LoadSongMaxLines()
    {
        // The field, not the property: nothing is open yet to rebuild.
        // MVVMTK0034 asks for the property, but its setter would run
        // OnSongMaxLinesChanged and write the setting back: silenced here only.
#pragma warning disable MVVMTK0034
        _songMaxLines = int.TryParse(_settings.Get(SongMaxLinesKey), out var lines)
            ? Math.Clamp(lines, 0, SlideSplitter.MaxLinesLimit)
            : 0;
        _songTitleSlide = SongExtraSlides.IsOn(_settings.Get(SongExtraSlides.TitleKey));
        _songEndSlide = SongExtraSlides.IsOn(_settings.Get(SongExtraSlides.EndKey));
#pragma warning restore MVVMTK0034
    }

    /// <summary>
    /// Settings → Canciones: every song starts with a slide of its title and
    /// artist (asked for on 20/12/2026). Off unless turned on; never saved in the song.
    /// </summary>
    [ObservableProperty]
    private bool _songTitleSlide;

    /// <summary>Settings → Canciones: every song ends with an empty slide, only the background.</summary>
    [ObservableProperty]
    private bool _songEndSlide;

    partial void OnSongTitleSlideChanged(bool value)
    {
        _settings.Set(SongExtraSlides.TitleKey, SongExtraSlides.Store(value));
        RebuildOpenSongKeepingPlace();
    }

    partial void OnSongEndSlideChanged(bool value)
    {
        _settings.Set(SongExtraSlides.EndKey, SongExtraSlides.Store(value));
        RebuildOpenSongKeepingPlace();
    }

    /// <summary>The song in the grid is built again, keeping the playlist place and the live slide.</summary>
    private void RebuildOpenSongKeepingPlace()
    {
        if (SelectedSong is null || !IsSongOpen)
            return;

        var wasOpening = _openingPlaylistItem;
        _openingPlaylistItem = true;
        try
        {
            RebuildSlidesPreservingLive(BuildSongSlides);
        }
        finally
        {
            _openingPlaylistItem = wasOpening;
        }
    }

    partial void OnSongMaxLinesChanged(int value)
    {
        _settings.Set(SongMaxLinesKey, value.ToString());
        if (SelectedSong is null || !IsSongOpen)
            return;

        // A song in the grid is cut again.
        RebuildOpenSongKeepingPlace();
        StatusText = value == 0
            ? Textos.Canciones_Lineas_Todas
            : string.Format(value == 1 ? Textos.Canciones_Lineas_Una : Textos.Canciones_Lineas_Varias, value);
    }

    partial void OnSearchTextChanged(string value) => LoadSongs();

    partial void OnSelectedSongChanged(Song? value)
    {
        if (value is { IsSermon: true })
            _lastOpenSermonId = value.Id;
        else if (value is not null)
            _lastOpenSongId = value.Id;
        BuildSongSlides();
        AfterSongSlidesBuilt();
    }

    private void LoadSongs()
    {
        var keepId = SelectedSong?.Id;
        Songs.Clear();
        foreach (var song in _songs.Search(SearchText).Where(s => s.IsSermon == IsSermonTab))
            Songs.Add(song);
        SelectedSong = Songs.FirstOrDefault(s => s.Id == keepId) ?? SelectedSong;
        var none = Songs.Count == 0;
        var filtering = !string.IsNullOrWhiteSpace(SearchText);
        IsSongLibraryEmpty = none && !filtering && !IsSermonTab;
        IsSermonLibraryEmpty = none && !filtering && IsSermonTab;
        IsSongSearchEmpty = none && filtering;
    }

    /// <summary>The library has no songs at all (not just the search): the list says what to do.</summary>
    [ObservableProperty]
    private bool _isSongLibraryEmpty;

    /// <summary>The search box found nothing.</summary>
    [ObservableProperty]
    private bool _isSongSearchEmpty;

    private void BuildSongSlides()
    {
        NoteAction(string.Format(Textos.Canciones_Accion_Abrir, SelectedSong?.Title));
        Slides.Clear();
        LiveSlideIndex = -1;
        PreviewSlideIndex = -1;
        _currentPassage = null;
        IsWebPanelOpen = false;
        PreviewMedia = null;
        GridTitle = null;
        LeavePresentation();
        if (!_openingPlaylistItem)
            _currentPlaylistIndex = -1;

        if (SelectedSong is null)
            return;

        // Its own colour or gradient (tanda R) goes in the slides' theme.
        var theme = ShownSongTheme(SelectedSong);
        var fill = FillOf(SelectedSong);
        UpdateSongThemeLabel(SelectedSong);
        var caption = string.IsNullOrWhiteSpace(SelectedSong.Artist)
            ? SelectedSong.Title
            : $"{SelectedSong.Title} — {SelectedSong.Artist}";
        GridTitle = caption;
        var sermon = SelectedSong.IsSermon;
        SlideTheme? bibleTheme = null;

        // Settings → Canciones: the title slide first, in the song's theme.
        // Added here and never saved, so turning it off takes it out of every song.
        if (SongTitleSlide && SongExtraSlides.TitleText(SelectedSong) is { } titleText)
            Slides.Add(new SlideItemViewModel(
                _images, Slides.Count, SongExtraSlides.TitleLabel, new SlideContent(titleText, null, null, theme))
            {
                IsSongExtra = true,
            });

        foreach (var section in SelectedSong.Sections)
        {
            // A sermon's verse in the Bible's look is drawn as the Bible tab
            // draws it: the Bible theme, with the reference as its caption.
            var over = section.GetOverride();
            var slideTheme = theme;
            var slideCaption = sermon ? null : caption;
            if (sermon && over?.Verses is { Look: VerseLook.Bible })
            {
                // The sermon's own colour covers these too, as it covers the screen.
                slideTheme = bibleTheme ??= fill?.Over(DefaultBibleTheme) ?? DefaultBibleTheme;
                slideCaption = SermonVerses.CaptionOf(over, slideTheme.ShowVersionName);
            }

            var ownBackground = SlideOwnBackground(over);
            foreach (var piece in SlideSplitter.Split(section.Text, sermon ? 0 : SongMaxLines))
            {
                // A verse in two versions: the second goes under it, as in the Bible tab.
                var (main, second) = sermon ? SermonVerses.Shown(piece, over) : (piece, null);
                var card = new SlideItemViewModel(
                    _images,
                    Slides.Count,
                    section.Label,
                    SlideContent.FromMarked(main, slideCaption, second, slideTheme, over),
                    sectionId: section.Id)
                {
                    CardText = sermon ? SermonSlides.CardText(piece, section.GetOverride()) : null,
                };

                // Its own background behind its words; a video's frame comes a little later.
                if (ownBackground is not null)
                    card.OwnBackdrop = Backdrops.Backdrop(ownBackground, frame => card.OwnBackdrop = frame);
                Slides.Add(card);
            }
        }

        // And the empty one last: no words, only the background.
        if (SongEndSlide && SongExtraSlides.HasEnd(SelectedSong) && Slides.Any(s => s.SectionId != 0))
            Slides.Add(new SlideItemViewModel(
                _images, Slides.Count, SongExtraSlides.EndLabel, new SlideContent(string.Empty, null, null, theme))
            {
                IsSongExtra = true,
            });

        PreviewSlide = Slides.FirstOrDefault()?.Slide;
    }

    /// <summary>
    /// Shows a song again after it was saved, staying where the operator was:
    /// the live slide stays live, the marked one stays marked and the playlist
    /// keeps its place, instead of everything going back to the first slide.
    /// </summary>
    private void ReloadSongKeepingPlace(int songId)
    {
        var wasOpening = _openingPlaylistItem;
        _openingPlaylistItem = true;
        try
        {
            RebuildSlidesPreservingLive(() =>
            {
                LoadSongs();
                SelectedSong = Songs.FirstOrDefault(s => s.Id == songId);
            });
        }
        finally
        {
            _openingPlaylistItem = wasOpening;
        }
    }

    private SongSection? SectionOf(SlideItemViewModel? item) =>
        item is null || SelectedSong is null || item.SectionId == 0
            ? null
            : SelectedSong.Sections.FirstOrDefault(s => s.Id == item.SectionId);

    /// <summary>Opens the full-song ProPresenter-style designer (right-click → Editar canción / Diseñar).</summary>
    [RelayCommand]
    private void EditSongDesign(SlideItemViewModel? item) => EditSongDesignStarting(item, SermonLookStart.None);

    /// <summary>The designer; a sermon's may open its design or theme choice at once.</summary>
    private void EditSongDesignStarting(SlideItemViewModel? item, SermonLookStart start)
    {
        if (SelectedSong is null || (item is not null && item.SectionId == 0))
        {
            StatusText = Textos.Canciones_DisenoSoloCanciones;
            return;
        }

        var index = item is not null
            ? SelectedSong.Sections.FindIndex(s => s.Id == item.SectionId)
            : 0;
        if (index < 0)
            index = 0;

        var theme = ResolveSongTheme(SelectedSong);
        var before = SongSnapshot.Of(SelectedSong);
        var song = SelectedSong;
        var look = SermonLookFor(song, start);
        if (!_songDesigner.Edit(song, theme, index, look))
        {
            if (look?.ThemeChanged == true)
                ReloadSongKeepingPlace(song.Id);
            return;
        }

        RememberSongChange(before, Textos.Canciones_Cambio_Diseno);
        SaveChosenLook(song, look.PendingChoice);
        NoteAction(string.Format(Textos.Canciones_Accion_Guardar, SelectedSong.Title));
        var saved = _songs.Save(SelectedSong);
        ReloadSongKeepingPlace(saved.Id);
        StatusText = SelectedSong?.IsSermon == true ? Textos.Sermones_Guardado : Textos.Canciones_DisenoGuardado;
    }

    /// <summary>Right-click → "Editar como texto plano": the lyrics editor.</summary>
    [RelayCommand]
    private void EditSongAsText(SlideItemViewModel? item)
    {
        if (SelectedSong is not null)
            EditSong();
    }

    /// <summary>Right-click on a slide → "Edición rápida": corrects just this slide's text.</summary>
    [RelayCommand]
    private void QuickEditSlide(SlideItemViewModel? item)
    {
        var section = SectionOf(item);
        if (section is null)
            return;

        var edited = _quickTextEditor.Edit(section.Text);
        if (edited is null || edited == section.Text)
            return;

        if (edited.Length == 0)
        {
            StatusText = Textos.Canciones_TextoVacio;
            return;
        }

        var before = SongSnapshot.Of(SelectedSong!);
        section.Text = edited;
        RememberSongChange(before, string.Format(Textos.Canciones_Cambio_Texto, section.Label));
        NoteAction(string.Format(Textos.Canciones_Accion_Guardar, SelectedSong!.Title));
        var saved = _songs.Save(SelectedSong!);
        ReloadSongKeepingPlace(saved.Id);
        StatusText = Textos.Canciones_Diapositiva_Corregida;
    }

    // ── Copiar / pegar / duplicar / eliminar diapositivas ────────

    [RelayCommand]
    private void CopySlide(SlideItemViewModel? item)
    {
        var section = SectionOf(item);
        if (section is null)
            return;
        _clipboardSlide = (section.Label, section.Text, section.StyleJson);
        StatusText = Textos.Canciones_Diapositiva_Copiada;
    }

    [RelayCommand]
    private void PasteSlide(SlideItemViewModel? item)
    {
        if (_clipboardSlide is null || SelectedSong is null)
            return;

        var at = item is not null
            ? SelectedSong.Sections.FindIndex(s => s.Id == item.SectionId) + 1
            : SelectedSong.Sections.Count;
        if (at <= 0)
            at = SelectedSong.Sections.Count;

        var c = _clipboardSlide.Value;
        var before = SongSnapshot.Of(SelectedSong);
        SelectedSong.Sections.Insert(at,
            new SongSection { Label = c.Label, Text = c.Text, StyleJson = c.StyleJson });
        ReindexAndSaveSong(Textos.Canciones_Diapositiva_Pegada, before, string.Format(Textos.Canciones_Cambio_Pegar, c.Label), focusSection: at);
    }

    [RelayCommand]
    private void DuplicateSlide(SlideItemViewModel? item)
    {
        var section = SectionOf(item);
        if (section is null || SelectedSong is null)
            return;

        var at = SelectedSong.Sections.FindIndex(s => s.Id == section.Id) + 1;
        var before = SongSnapshot.Of(SelectedSong);
        SelectedSong.Sections.Insert(at,
            new SongSection { Label = section.Label, Text = section.Text, StyleJson = section.StyleJson });
        ReindexAndSaveSong(Textos.Canciones_Diapositiva_Duplicada, before, string.Format(Textos.Canciones_Cambio_Duplicar, section.Label), focusSection: at);
    }

    [RelayCommand]
    private void DeleteSlide(SlideItemViewModel? item)
    {
        var section = SectionOf(item);
        if (section is null || SelectedSong is null)
            return;

        if (SelectedSong.Sections.Count <= 1)
        {
            StatusText = Textos.Canciones_Diapositiva_AlMenosUna;
            return;
        }

        var before = SongSnapshot.Of(SelectedSong);
        var removed = SelectedSong.Sections.FindIndex(s => s.Id == section.Id);
        var focus = SlidePlaces.AfterDelete(SelectedSong.Sections.Count, removed);
        SelectedSong.Sections.RemoveAll(s => s.Id == section.Id);
        var undo = SlidesOrderLocked
            ? Textos.Canciones_Diapositiva_DestrabaParaVolver
            : Textos.Canciones_Diapositiva_CtrlZVuelve;
        ReindexAndSaveSong(string.Format(Textos.Canciones_Diapositiva_Eliminada, Keys(undo)), before, string.Format(Textos.Canciones_Cambio_Eliminar, section.Label), focusSection: focus);
    }

    /// <summary>
    /// Supr on a slide of the grid (asked for on 9/12/2026): deletes it, as
    /// «Eliminar» of its right click does. With the order locked (🔒) it asks
    /// first, because a stray Supr in the middle of the service could not be
    /// taken back with Ctrl+Z until the lock is opened. False when the card is
    /// not a slide of a song or a sermon (a verse, a page): nothing happens.
    /// </summary>
    public bool DeleteSlideWithKey(SlideItemViewModel? item)
    {
        var section = SectionOf(item);
        if (section is null || SelectedSong is null)
            return false;

        if (SlidesOrderLocked && SelectedSong.Sections.Count > 1
            && !Notice.Confirm(
                string.Format(Textos.Canciones_Diapositiva_EliminarPregunta, section.Label),
                Textos.Biblioteca_Sermones_MenuEliminar))
            return true;

        DeleteSlide(item);
        return true;
    }

    /// <summary>
    /// Raised after a slide was moved, duplicated, pasted or deleted, with the
    /// card that should keep the focus: the one moved, the copy, or the one
    /// beside the deleted one. The grid scrolls to it and focuses it, instead
    /// of going back to the first slide.
    /// </summary>
    public event EventHandler<SlideItemViewModel>? SlideFocusRequested;

    /// <summary>The first card of the block at <paramref name="section"/> of the open song, once the grid was rebuilt.</summary>
    private void RequestSlideFocus(int section)
    {
        if (SelectedSong is null || section < 0 || section >= SelectedSong.Sections.Count)
            return;

        var id = SelectedSong.Sections[section].Id;
        if (Slides.FirstOrDefault(s => s.SectionId == id) is { } card)
            SlideFocusRequested?.Invoke(this, card);
    }

    /// <summary>
    /// Puts a dragged slide in the gap before the slide at <paramref name="gap"/>
    /// (0 = first, the number of slides = after the last), the way a word is
    /// dropped between two others: nothing else trades places.
    /// </summary>
    public void MoveSlideTo(SlideItemViewModel dragged, int gap)
    {
        var from = SectionOf(dragged);
        if (from is null || SelectedSong is null)
            return;

        var sections = SelectedSong.Sections;
        var fromIndex = sections.FindIndex(s => s.Id == from.Id);
        if (fromIndex < 0)
            return;

        // The gap is counted in cards: a long block takes several and the
        // title and end slides none, so it is turned into a gap among blocks.
        var blockGap = SlidePlaces.BlockGap(Slides.Select(s => s.SectionId).ToList(), gap);
        if (SlidePlaces.MoveTarget(sections.Count, fromIndex, blockGap) is not int toIndex)
            return;

        var before = SongSnapshot.Of(SelectedSong);
        sections.RemoveAt(fromIndex);
        sections.Insert(toIndex, from);
        ReindexAndSaveSong(string.Format(Textos.Canciones_Diapositiva_Movida, from.Label, toIndex + 1, Keys(Textos.Canciones_Deshacer_CtrlZ)), before,
            string.Format(Textos.Canciones_Cambio_Mover, from.Label, toIndex + 1), focusSection: toIndex);
    }

    /// <summary>
    /// True for slides that can be dragged to a new place: song slides, while
    /// the order is not locked (🔒).
    /// </summary>
    public bool CanMoveSlide(SlideItemViewModel? item) => SectionOf(item) is not null && !SlidesOrderLocked;

    private void ReindexAndSaveSong(string status, SongSnapshot before, string what, int focusSection = -1)
    {
        if (SelectedSong is null)
            return;

        for (var i = 0; i < SelectedSong.Sections.Count; i++)
            SelectedSong.Sections[i].Order = i;

        RememberSongChange(before, what);

        NoteAction(string.Format(Textos.Canciones_Accion_Guardar, SelectedSong.Title));
        var saved = _songs.Save(SelectedSong);
        LoadSongs();
        SelectedSong = Songs.FirstOrDefault(s => s.Id == saved.Id);
        StatusText = status;
        RequestSlideFocus(focusSection);
    }

    // ── Menú contextual de la lista de canciones ─────────────────

    [RelayCommand]
    private void EditSongDesignFor(Song? song)
    {
        if (song is null)
            return;
        SelectedSong = Songs.FirstOrDefault(s => s.Id == song.Id) ?? song;
        EditSongDesign(null);
    }

    [RelayCommand]
    private void EditSongTextFor(Song? song)
    {
        if (song is null)
            return;
        SelectedSong = Songs.FirstOrDefault(s => s.Id == song.Id) ?? song;
        EditSong();
    }

    [RelayCommand]
    private void DuplicateSong(Song? song)
    {
        var source = song is null ? null : _songs.Get(song.Id);
        if (source is null)
            return;

        var copy = new Song
        {
            Title = $"{source.Title} (copia)",
            Artist = source.Artist,
            IsSermon = source.IsSermon,
            Copyright = source.Copyright,
            // Its own background travels with the copy (tanda R).
            BackgroundMediaId = source.BackgroundMediaId,
            BackgroundFill = source.BackgroundFill,
            DesignOnScreenShape = source.DesignOnScreenShape,
            Sections = source.Sections
                .Select(s => new SongSection { Order = s.Order, Label = s.Label, Text = s.Text, StyleJson = s.StyleJson })
                .ToList(),
        };

        NoteAction(string.Format(Textos.Canciones_Accion_Guardar, copy.Title));
        var saved = _songs.Save(copy);

        // An own theme is copied, not shared: each song keeps its own.
        if (source.ThemeId is not null)
            new SongThemes(_themes, _songs).CopyTheme(source, saved);
        LoadSongs();
        SelectedSong = Songs.FirstOrDefault(s => s.Id == saved.Id);
        StatusText = string.Format(saved.IsSermon ? Textos.Sermones_Duplicado : Textos.Canciones_Duplicada, saved.Title);
    }

    [RelayCommand]
    private void DeleteSongFor(Song? song)
    {
        if (song is null)
            return;
        SelectedSong = Songs.FirstOrDefault(s => s.Id == song.Id) ?? song;
        DeleteSong();
    }

    [RelayCommand]
    private void NewSong()
    {
        var created = _songEditor.Edit(null);
        if (created is null)
            return;

        NoteAction(string.Format(Textos.Canciones_Accion_Guardar, created.Title));
        var outcome = _songSaver.Begin().Save(created);
        if (outcome.Song is not { } saved)
        {
            StatusText = string.Format(Textos.Canciones_NoSeGuardoRepetida, created.Title);
            return;
        }

        ShowSongsTab();
        LoadSongs();
        SelectedSong = Songs.FirstOrDefault(s => s.Id == saved.Id);
        StatusText = outcome.Result switch
        {
            SongSaveResult.Replaced => string.Format(Textos.Canciones_Reemplazada, saved.Title),
            SongSaveResult.SavedAsCopy => string.Format(Textos.Canciones_GuardadaComo, saved.Title),
            _ => string.Format(Textos.Canciones_Guardada, saved.Title),
        };
    }

    [RelayCommand]
    private void EditSong()
    {
        if (SelectedSong is null)
            return;

        // A sermon has no lyrics to retype: it is edited on its slides.
        if (SelectedSong.IsSermon)
        {
            EditSongDesign(null);
            return;
        }

        var before = SongSnapshot.Of(SelectedSong);
        var edited = _songEditor.Edit(SelectedSong);
        if (edited is null)
            return;

        if (edited.Id == SelectedSong.Id && edited.Id > 0 && !before.SameAs(SongSnapshot.Of(edited)))
            _songHistory.Record(edited.Id, before, Textos.Canciones_Cambio_Letra);
        NoteAction(string.Format(Textos.Canciones_Accion_Guardar, edited.Title));
        var saved = _songs.Save(edited);
        ReloadSongKeepingPlace(saved.Id);
        StatusText = string.Format(Textos.Canciones_Actualizada, saved.Title);
    }

    [RelayCommand]
    private void DeleteSong()
    {
        if (SelectedSong is null)
            return;

        var confirm = Notice.Confirm(
            string.Format(Textos.Canciones_EliminarPregunta, SelectedSong.Title),
            Textos.Canciones_MandarPapelera);
        if (!confirm)
            return;

        var sermon = SelectedSong.IsSermon;
        _songs.Delete(SelectedSong.Id);
        SelectedSong = null;
        LoadSongs();
        StatusText = sermon ? Textos.Sermones_EnviadoPapelera : Textos.Canciones_EnviadaPapelera;
    }

    /// <summary>Edición → «Papelera…»: lo borrado en los últimos 30 días, para recuperarlo.</summary>
    [RelayCommand]
    private void OpenTrash()
    {
        _trashDialog.Show();
        LoadSongs();
        ThemeSeeder.EnsureDefaults(_themes, _settings);
        StatusText = Textos.Canciones_PapeleraCerrada;
    }

    /// <summary>Brings the libraries of another program (ProPresenter, EasyWorship) over, on the window's own choice.</summary>
    [RelayCommand]
    private void ImportFromOtherProgram() => ShowSongImport(powerPoint: false);

    /// <summary>The same window, straight on the PowerPoint choice.</summary>
    [RelayCommand]
    private void ImportFromPowerPoint() => ShowSongImport(powerPoint: true);

    private void ShowSongImport(bool powerPoint)
    {
        if (_songImport.Show(powerPoint) is not { } summary)
            return;

        LoadSongs();
        StatusText = summary;
    }

    /// <summary>Finds songs on the internet (musica.com, LRCLIB) and imports them.</summary>
    [RelayCommand]
    private void SearchSongsOnline()
    {
        var imported = _webSongSearch.Show();
        if (imported.Count == 0)
            return;

        // Clear the filter so the new song is in the list to be selected.
        ShowSongsTab();
        SearchText = string.Empty;
        LoadSongs();
        SelectedSong = Songs.FirstOrDefault(s => s.Id == imported[^1].Id) ?? SelectedSong;
        StatusText = imported.Count == 1
            ? string.Format(Textos.Canciones_ImportadaInternet, imported[0].Title)
            : string.Format(Textos.Canciones_ImportadasInternet, imported.Count);
    }

    [RelayCommand]
    private void ImportSongs()
    {
        var files = _dialogs.OpenFiles(new OpenFileRequest(Textos.Canciones_ImportarArchivos_Titulo,
        [
            new FileFilter(Textos.Canciones_Importar_Filtro, ["*.txt", "*.pro"]),
            new FileFilter(Textos.Canciones_Importar_FiltroTexto, ["*.txt"]),
            new FileFilter("ProPresenter 7 (*.pro)", ["*.pro"]),
        ]));
        if (files is null)
            return;

        int imported = 0, replaced = 0, skipped = 0, discarded = 0, failed = 0;

        // One question about a repeated title is asked once per song, unless
        // the operator ticks "the same for the rest".
        var session = _songSaver.Begin(several: files.Count > 1);

        foreach (var path in files)
        {
            try
            {
                var song = Path.GetExtension(path).ToLowerInvariant() == ".pro"
                    ? ProPresenterImporter.FromFile(Path.GetFileName(path), File.ReadAllBytes(path))
                    : TxtSongImporter.FromText(Path.GetFileName(path), ReadTextFile(path));

                if (song.Sections.Count == 0)
                {
                    Log.Warning("Importación sin texto: {Path}", path);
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
            catch (Exception ex)
            {
                Log.Error(ex, "Falló la importación de {Path}", path);
                failed++;
            }
        }

        LoadSongs();

        var parts = new List<string> { string.Format(Textos.Canciones_Importar_Importadas, imported) };
        if (replaced > 0)
            parts.Add(string.Format(Textos.Canciones_Importar_Reemplazadas, replaced));
        if (discarded > 0)
            parts.Add(string.Format(Textos.Canciones_Importar_Descartadas, discarded));
        if (skipped > 0)
            parts.Add(string.Format(Textos.Canciones_Importar_Omitidas, skipped));
        if (failed > 0)
            parts.Add(string.Format(Textos.Canciones_Importar_ConError, failed));
        StatusText = string.Join(" · ", parts) + ".";
    }


    /// <summary>Reads a text file as UTF-8, falling back to Latin-1.</summary>
    private static string ReadTextFile(string path)
    {
        var bytes = File.ReadAllBytes(path);
        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes).TrimStart('﻿');
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(bytes).TrimStart('﻿');
        }
    }
}
