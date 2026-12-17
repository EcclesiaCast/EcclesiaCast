using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// The bar over a song's slides (asked for in GitHub #32): the lock that keeps
/// the slides from being moved by accident, Ctrl+Z / Ctrl+Y for the song's
/// changes, a new empty slide, and «Buscar en la letra».
/// </summary>
public sealed partial class MainViewModel
{
    // ── Candado del orden ────────────────────────────────────────

    private SlideOrderLocks? _slideOrderLocks;

    private SlideOrderLocks SlideOrderLocks => _slideOrderLocks ??= new SlideOrderLocks(_settings);

    /// <summary>The grid holds a sermon: its slides follow the sermons' lock.</summary>
    private bool IsSermonOpen => SelectedSong?.IsSermon == true;

    /// <summary>
    /// The slides of the open song or sermon cannot be dragged to another
    /// place while this is on. Songs and sermons have a lock each (asked for
    /// on 9/12/2026). Both start locked: someone moved slides by mistake more
    /// than once and did not know how to put them back. The program remembers
    /// how each was left.
    /// </summary>
    public bool SlidesOrderLocked
    {
        get => SlideOrderLocks.IsLocked(IsSermonOpen);
        set
        {
            if (value == SlidesOrderLocked)
                return;

            SlideOrderLocks.Set(IsSermonOpen, value);
            OnPropertyChanged();
            StatusText = value
                ? (IsSermonOpen ? Textos.Candado_Trabado_Sermon : Textos.Candado_Trabado_Canciones)
                : Keys(IsSermonOpen ? Textos.Candado_Destrabado_Sermon : Textos.Candado_Destrabado_Canciones);
            UpdateSongUndoState();
        }
    }

    [RelayCommand]
    private void ToggleSlidesOrderLock() => SlidesOrderLocked = !SlidesOrderLocked;

    /// <summary>Someone tried to drag a slide with the order locked: says how to unlock it.</summary>
    public void TellSlidesOrderIsLocked() =>
        StatusText = "🔒 El orden de las diapositivas está trabado. Para moverlas, tocá «🔒 Orden trabado» arriba de las diapositivas.";

    /// <summary>A song slide that could be moved if the order were unlocked.</summary>
    public bool IsSongSlide(SlideItemViewModel? item) => SectionOf(item) is not null;

    // ── Deshacer / rehacer ───────────────────────────────────────

    private readonly SongHistory _songHistory = new();

    [ObservableProperty]
    private bool _canUndoSongChange;

    [ObservableProperty]
    private bool _canRedoSongChange;

    [ObservableProperty]
    private string _undoSongHint = "Deshacer el último cambio de la canción (Ctrl+Z)";

    [ObservableProperty]
    private string _redoSongHint = "Rehacer lo que se deshizo (Ctrl+Y)";

    private void UpdateSongUndoState()
    {
        var id = SelectedSong?.Id ?? 0;

        // With the order locked the song cannot change by accident, and that
        // goes for Ctrl+Z / Ctrl+Y too (asked for on 19/11).
        if (SlidesOrderLocked)
        {
            CanUndoSongChange = false;
            CanRedoSongChange = false;
            UndoSongHint = RedoSongHint = Keys("Con el orden trabado (🔒) no se deshace ni se rehace. Destrabá el candado para usar Ctrl+Z / Ctrl+Y.");
            return;
        }

        CanUndoSongChange = _songHistory.CanUndo(id);
        CanRedoSongChange = _songHistory.CanRedo(id);
        UndoSongHint = _songHistory.NextUndo(id) is { } undo
            ? $"Deshacer: {undo} ({Keys("Ctrl+Z")})"
            : Keys("No hay cambios para deshacer en esta canción (Ctrl+Z)");
        RedoSongHint = _songHistory.NextRedo(id) is { } redo
            ? $"Rehacer: {redo} ({Keys("Ctrl+Y")})"
            : Keys("No hay nada para rehacer (Ctrl+Y)");
    }

    /// <summary>
    /// Keeps the step a change to the open song is about to save, so Ctrl+Z
    /// can take it back. Called after changing the song and before saving it;
    /// a change that left everything the same is not a step.
    /// </summary>
    private void RememberSongChange(SongSnapshot before, string what)
    {
        if (SelectedSong is not { Id: > 0 } song || before.SameAs(SongSnapshot.Of(song)))
            return;

        _songHistory.Record(song.Id, before, what);
    }

    [RelayCommand]
    private void UndoSongChange()
    {
        if (TellUndoIsLocked())
            return;

        if (SelectedSong is not { Id: > 0 } song || _songHistory.Undo(song.Id, SongSnapshot.Of(song)) is not { } step)
        {
            StatusText = "No hay cambios para deshacer en esta canción.";
            return;
        }

        PutSongState(song, step.State);
        StatusText = $"↶ Se deshizo: {step.What}. {Keys("Ctrl+Y lo vuelve a hacer.")}";
    }

    [RelayCommand]
    private void RedoSongChange()
    {
        if (TellUndoIsLocked())
            return;

        if (SelectedSong is not { Id: > 0 } song || _songHistory.Redo(song.Id, SongSnapshot.Of(song)) is not { } step)
        {
            StatusText = "No hay nada para rehacer en esta canción.";
            return;
        }

        PutSongState(song, step.State);
        StatusText = $"↷ Se volvió a hacer: {step.What}.";
    }

    /// <summary>With the order locked, Ctrl+Z / Ctrl+Y only say how to unlock it.</summary>
    private bool TellUndoIsLocked()
    {
        if (!SlidesOrderLocked)
            return false;

        StatusText = "🔒 Con el orden trabado no se deshace ni se rehace. Tocá «🔒 Orden trabado» para destrabarlo.";
        return true;
    }

    private void PutSongState(Song song, SongSnapshot state)
    {
        state.ApplyTo(song);
        NoteAction($"Guardar la canción «{song.Title}» (deshacer/rehacer)");
        var saved = _songs.Save(song);
        ReloadSongKeepingPlace(saved.Id);
        UpdateSongUndoState();
    }

    // ── Diapositiva nueva ────────────────────────────────────────

    /// <summary>
    /// A new slide written from scratch, after the one right-clicked (or at the
    /// end, from the bar over the slides). Before, the only way was to
    /// duplicate one and change its text.
    /// </summary>
    [RelayCommand]
    private void NewSlide(SlideItemViewModel? after)
    {
        if (SelectedSong is not { } song)
            return;

        var text = _quickTextEditor.Edit(
            string.Empty,
            "Nueva diapositiva",
            "Escribí la letra de la diapositiva nueva. Un renglón en blanco no la parte: queda todo en esta.");
        if (string.IsNullOrWhiteSpace(text))
            return;

        var before = SongSnapshot.Of(song);
        var at = SectionOf(after) is { } section
            ? song.Sections.FindIndex(s => s.Id == section.Id) + 1
            : song.Sections.Count;
        at = Math.Clamp(at, 0, song.Sections.Count);
        song.Sections.Insert(at, new SongSection { Label = "Nueva", Text = text.Trim() });
        ReindexAndSaveSong(Textos.Canciones_DiapositivaAgregada, before, Textos.Sermones_Deshacer_Nueva, focusSection: at);
    }

    // ── Buscar en la letra ───────────────────────────────────────

    /// <summary>What is typed in «Buscar en la letra».</summary>
    [ObservableProperty]
    private string _lyricsSearchText = string.Empty;

    /// <summary>«2 de 3», «Ninguna», or nothing while the box is empty.</summary>
    [ObservableProperty]
    private string _lyricsSearchStatus = string.Empty;

    private List<SlideItemViewModel> _lyricsMatches = [];
    private int _lyricsMatchIndex = -1;

    /// <summary>Raised with the slide found, so the grid scrolls to it.</summary>
    public event EventHandler<SlideItemViewModel>? LyricsMatchFocused;

    partial void OnLyricsSearchTextChanged(string value) => RunLyricsSearch(keepPlace: false);

    /// <summary>Marks the slides that have the words and goes to the first one.</summary>
    private void RunLyricsSearch(bool keepPlace)
    {
        foreach (var slide in Slides)
        {
            slide.IsSearchMatch = false;
            slide.IsSearchCurrent = false;
        }

        var songSlides = Slides.Where(s => s.SectionId != 0).ToList();
        var found = LyricsSearch.Matches(songSlides.Select(s => s.PreviewText).ToList(), LyricsSearchText);
        _lyricsMatches = found.Select(i => songSlides[i]).ToList();

        if (string.IsNullOrWhiteSpace(LyricsSearchText))
        {
            _lyricsMatchIndex = -1;
            LyricsSearchStatus = string.Empty;
            return;
        }

        if (_lyricsMatches.Count == 0)
        {
            _lyricsMatchIndex = -1;
            LyricsSearchStatus = "Ninguna";
            return;
        }

        foreach (var match in _lyricsMatches)
            match.IsSearchMatch = true;

        _lyricsMatchIndex = keepPlace ? Math.Clamp(_lyricsMatchIndex, 0, _lyricsMatches.Count - 1) : 0;
        FocusLyricsMatch();
    }

    private void FocusLyricsMatch()
    {
        foreach (var match in _lyricsMatches)
            match.IsSearchCurrent = false;

        var current = _lyricsMatches[_lyricsMatchIndex];
        current.IsSearchCurrent = true;
        LyricsSearchStatus = $"{_lyricsMatchIndex + 1} de {_lyricsMatches.Count}";
        LyricsMatchFocused?.Invoke(this, current);
    }

    /// <summary>↓ or F3 in the box: the next slide that has the words (back to the first after the last).</summary>
    [RelayCommand]
    private void NextLyricsMatch()
    {
        if (_lyricsMatches.Count == 0)
            return;
        _lyricsMatchIndex = (_lyricsMatchIndex + 1) % _lyricsMatches.Count;
        FocusLyricsMatch();
    }

    [RelayCommand]
    private void PreviousLyricsMatch()
    {
        if (_lyricsMatches.Count == 0)
            return;
        _lyricsMatchIndex = (_lyricsMatchIndex - 1 + _lyricsMatches.Count) % _lyricsMatches.Count;
        FocusLyricsMatch();
    }

    /// <summary>Enter in the box: the slide found goes on the screen.</summary>
    [RelayCommand]
    private void ProjectLyricsMatch()
    {
        if (_lyricsMatchIndex < 0 || _lyricsMatchIndex >= _lyricsMatches.Count)
            return;

        // Enter is already the confirmation «Ver antes de proyectar» asks for.
        GoLiveSlide(_lyricsMatches[_lyricsMatchIndex].Index);
    }

    /// <summary>Esc in the box: the search is cleared.</summary>
    [RelayCommand]
    private void ClearLyricsSearch() => LyricsSearchText = string.Empty;

    /// <summary>A key typed in the box (see <see cref="LyricsSearchKeys"/>); true when the box took it.</summary>
    public bool PressLyricsSearchKey(LyricsSearchKey key, bool withoutModifiers, bool onlyShift)
    {
        switch (LyricsSearchKeys.For(key, withoutModifiers, onlyShift, LyricsSearchText.Length == 0))
        {
            case LyricsSearchAction.Project:
                ProjectLyricsMatch();
                return true;
            case LyricsSearchAction.Next:
                NextLyricsMatch();
                return true;
            case LyricsSearchAction.Previous:
                PreviousLyricsMatch();
                return true;
            case LyricsSearchAction.Clear:
                ClearLyricsSearch();
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// After the grid is filled again: a new song starts with an empty box; the
    /// same song (saved, or its lines per slide changed) keeps the search.
    /// </summary>
    private int _lyricsSearchSongId;

    private void AfterSongSlidesBuilt()
    {
        // A song and a sermon have a lock each: the button shows the one of what is open.
        OnPropertyChanged(nameof(SlidesOrderLocked));
        UpdateSongUndoState();
        UpdateSongBackgroundLabel();
        var id = SelectedSong?.Id ?? 0;
        if (id != _lyricsSearchSongId)
        {
            _lyricsSearchSongId = id;
            _lyricsMatchIndex = -1;
            if (LyricsSearchText.Length > 0)
            {
                LyricsSearchText = string.Empty; // runs the search, which clears the marks
                return;
            }
        }

        RunLyricsSearch(keepPlace: true);
    }
}
