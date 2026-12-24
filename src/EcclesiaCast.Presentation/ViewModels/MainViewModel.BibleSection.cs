using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Core.Bible;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// La Biblia en su propia sección (tanda 10, issue #52, «como Holyrics»):
/// with the Bible tab open the left panel gets wide, for the books, chapters
/// and verses, and the middle shows the chapter to be read, one column per
/// version, instead of the small cards. Same clicks as the cards: a verse is
/// projected (or marked, with «Ver antes de proyectar») the same way.
/// </summary>
public sealed partial class MainViewModel
{
    private const string BibleSectionKey = "bible.section";

    /// <summary>On unless the operator turned it off (Ver menu or the 📖 button).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBibleReading))]
    [NotifyPropertyChangedFor(nameof(ShowBibleVerseGrid))]
    private bool _isBibleSection = true;

    partial void OnIsBibleSectionChanged(bool value) => _settings.Set(BibleSectionKey, value ? "1" : "0");

    partial void OnIsBibleOpenChanged(bool value)
    {
        OnPropertyChanged(nameof(IsBibleReading));
        OnPropertyChanged(nameof(ShowBibleVerseGrid));
        OnPropertyChanged(nameof(SlideCardBackdrop));
    }

    /// <summary>The middle shows the chapter as text to read (verses in it, and the section on).</summary>
    public bool IsBibleReading => IsBibleSection && IsBibleOpen;

    /// <summary>Over the first column of the reading: the version projected as main text.</summary>
    [ObservableProperty]
    private string _bibleReadingPrimaryName = string.Empty;

    /// <summary>Over the second column; empty with only one version (and the column is not shown).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBibleReadingSecondary))]
    private string _bibleReadingSecondaryName = string.Empty;

    public bool HasBibleReadingSecondary => BibleReadingSecondaryName.Length > 0;

    /// <summary>
    /// True while a chapter is being put into <see cref="Slides"/>. The flags
    /// that change how the middle looks (reading or cards) are worked out once,
    /// at the end: the first verse used to turn «lectura» on in the middle of
    /// the loading, WPF swapped the panel just then, and that verse («2:1»)
    /// ended up after the «SIGUIENTE» card.
    /// </summary>
    private bool _slidesBatch;

    private void RefreshSlideFlags()
    {
        HasSlides = Slides.Count > 0;
        IsSongOpen = Slides.Any(s => s.SectionId != 0);
        ShowSongLines = IsSongOpen && SelectedSong?.IsSermon != true;
        IsBibleOpen = Slides.Any(s => s.Verses is not null);
        UpdateBibleReadingNames();
        UpdateBibleBackgroundLabel();
    }

    // ── La lista de libros con colores (como la grilla) ─────────────

    private const string BibleListColoredKey = "bible.list.colored";

    /// <summary>The list of books carries the group colours of the grid. Remembered.</summary>
    [ObservableProperty]
    private bool _isBibleListColored;

    partial void OnIsBibleListColoredChanged(bool value) => _settings.Set(BibleListColoredKey, value ? "1" : "0");

    // ── La grilla de versículos de la izquierda, con la lectura abierta ─

    private const string HideNumberGridsKey = "bible.grids.hideInReading";

    /// <summary>
    /// Opt-in: with the chapter in reading mode the middle already lists
    /// every verse, so the «Versículos» grid can step aside. The chapters
    /// stay: they are how one jumps to another chapter. Off by default.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowBibleVerseGrid))]
    private bool _hideBibleNumberGrids;

    partial void OnHideBibleNumberGridsChanged(bool value) => _settings.Set(HideNumberGridsKey, value ? "1" : "0");

    /// <summary>The verse grid under the book tiles is shown; the chapters always stay.</summary>
    public bool ShowBibleVerseGrid => !(HideBibleNumberGrids && IsBibleReading);

    // ── Cambiar de pestaña cambia el centro ─────────────────────────

    private BibleReference? _lastOpenPassage;
    private int? _lastOpenSongId;
    private bool _tabFromNavigation;

    /// <summary>The tab is changed by opening something (playlist, search): the something is loaded next, so the centre is not touched.</summary>
    private void SetTabFromNavigation(bool bible)
    {
        _tabFromNavigation = true;
        try
        {
            IsBibleTabActive = bible;
        }
        finally
        {
            _tabFromNavigation = false;
        }
    }

    partial void OnIsBibleTabActiveChanged(bool value)
    {
        if (!_tabFromNavigation)
            ShowCenterOfTab(value);
    }

    /// <summary>
    /// Clicking the Songs, Sermons or Bible tab brings that section's last thing back
    /// to the centre: the song that was open, or the chapter that was open.
    /// Only when the centre is showing the other section; anything else
    /// (a presentation, a web page, a section already in place) is left alone.
    /// </summary>
    internal void ShowCenterOfTab(bool bible)
    {
        var lastId = IsSermonTab ? _lastOpenSermonId : _lastOpenSongId;
        // Looked up in the whole library: the search box may be hiding it from the list.
        var song = lastId is int id
            ? Songs.FirstOrDefault(s => s.Id == id)
              ?? _songs.Search(string.Empty).FirstOrDefault(s => s.Id == id && s.IsSermon == IsSermonTab)
            : null;
        var action = BibleCenterRules.OnTabChosen(
            bible, IsBibleOpen, IsSongOpen, IsPresentationOpen,
            hasLastPassage: _lastOpenPassage is not null && PrimaryVersion is not null,
            hasLastSong: song is not null,
            songSelected: SelectedSong is not null,
            otherKindSelected: SelectedSong is { } selected && selected.IsSermon != IsSermonTab);

        switch (action)
        {
            case TabCenterAction.ReloadPassage:
                LoadBiblePassage(_lastOpenPassage!);
                break;
            case TabCenterAction.ReloadSong:
                SelectedSong = song;
                break;
            case TabCenterAction.ClearSong:
                SelectedSong = null;
                break;
        }
    }

    /// <summary>The 📖 Lectura / ▦ Tarjetas button over the verses, and Ver → «La Biblia en su propia sección».</summary>
    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void ToggleBibleSection() => IsBibleSection = !IsBibleSection;

    private void LoadBibleSection()
    {
        IsBibleSection = _settings.Get(BibleSectionKey) != "0";
        IsBibleListColored = _settings.Get(BibleListColoredKey) == "1";
        HideBibleNumberGrids = _settings.Get(HideNumberGridsKey) == "1";
    }

    /// <summary>The column titles follow the verses in the middle: the versions they were read in.</summary>
    private void UpdateBibleReadingNames()
    {
        var hasSecond = Slides.Any(s => !string.IsNullOrWhiteSpace(s.Slide.SecondaryText));
        BibleReadingPrimaryName = PrimaryVersion is { } first ? $"{first.Abbreviation} · {first.Name}" : string.Empty;
        BibleReadingSecondaryName = hasSecond && SecondaryVersion is { } second
            ? $"{second.Abbreviation} · {second.Name}"
            : string.Empty;
    }
}
