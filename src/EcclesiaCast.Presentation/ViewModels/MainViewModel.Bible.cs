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
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Presentation.ViewModels;

public sealed partial class MainViewModel
{
    // ── Biblia ───────────────────────────────────────────────────

    /// <summary>The version projected as main text (the first one checked).</summary>
    private BibleVersionInfo? PrimaryVersion =>
        _checkedVersionIds.Count > 0
            ? BibleVersionOptions.FirstOrDefault(o => o.Info.Id == _checkedVersionIds[0])?.Info
            : null;

    /// <summary>The second checked version, shown below the main text.</summary>
    private BibleVersionInfo? SecondaryVersion =>
        _checkedVersionIds.Count > 1
            ? BibleVersionOptions.FirstOrDefault(o => o.Info.Id == _checkedVersionIds[1])?.Info
            : null;

    private void OnVersionOptionChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (_suppressVersionEvents
            || e.PropertyName != nameof(BibleVersionOption.IsSelected)
            || sender is not BibleVersionOption option)
            return;

        if (option.IsSelected)
        {
            _checkedVersionIds.Add(option.Info.Id);

            // Up to two versions at a time: a third takes the place of the
            // second. The first one stays — it is the version being read.
            while (_checkedVersionIds.Count > 2)
            {
                var replacedId = _checkedVersionIds[1];
                _checkedVersionIds.RemoveAt(1);
                var replaced = BibleVersionOptions.FirstOrDefault(o => o.Info.Id == replacedId);
                if (replaced is not null)
                {
                    _suppressVersionEvents = true;
                    replaced.IsSelected = false;
                    _suppressVersionEvents = false;
                }
            }
        }
        else
        {
            _checkedVersionIds.Remove(option.Info.Id);
        }

        RefreshAfterVersionChange();
    }

    /// <summary>
    /// A click on a version uses only that one; Ctrl+click adds it as the
    /// second version (in place of the second, if there were two already),
    /// or takes it out if it was already active.
    /// </summary>
    [RelayCommand]
    private void ChooseVersion(BibleVersionOption? option)
    {
        if (option is null)
            return;

        if (!_keyboard.IsControlDown)
        {
            SelectSoloVersion(option);
            return;
        }

        SelectedBibleVersionOption = option;
        // The last active version cannot be taken out: something must project.
        if (option.IsSelected && _checkedVersionIds.Count <= 1)
            return;

        // The change handler keeps the list of active ids, the badges and the grid.
        option.IsSelected = !option.IsSelected;
    }

    /// <summary>Marks which active version is the first and which the second.</summary>
    private void UpdateVersionBadges()
    {
        foreach (var option in BibleVersionOptions)
        {
            var position = _checkedVersionIds.IndexOf(option.Info.Id);
            option.IsPrimary = position == 0;
            option.IsSecondary = position == 1;
        }
    }

    private void SelectSoloVersion(BibleVersionOption? option)
    {
        if (option is null)
            return;

        SelectedBibleVersionOption = option;

        _suppressVersionEvents = true;
        foreach (var other in BibleVersionOptions)
            other.IsSelected = other == option;
        _suppressVersionEvents = false;

        _checkedVersionIds.Clear();
        _checkedVersionIds.Add(option.Info.Id);

        RefreshAfterVersionChange();
    }

    /// <summary>
    /// Refreshes the grid and — if a verse is live — re-projects it right
    /// away, so version changes update the output in real time.
    /// </summary>
    private void RefreshAfterVersionChange()
    {
        SaveCheckedVersions();
        UpdateVersionBadges();
        RebuildSlidesPreservingLive(() =>
        {
            LoadBibleBooksAvailable();
            if (_currentPassage is not null)
                LoadBiblePassage(_currentPassage);
        });
    }

    private void LoadBibleBooksAvailable()
    {
        var keepNumber = SelectedBibleBook?.Number;
        BibleBooksAvailable.Clear();
        BibleBookTiles.Clear();
        SelectedBibleBook = null;

        if (PrimaryVersion is null)
        {
            UpdateBibleViewState();
            return;
        }

        // Each version's own names: an Italian Bible lists «Genesi», not «Génesis».
        _versionBooks = BibleBookNames.ForVersion(_bibles.GetBookNames(PrimaryVersion.Id));
        foreach (var info in BibleBookLanguages.Localize(_versionBooks, UiLanguage.Current))
        {
            BibleBooksAvailable.Add(info);
            BibleBookTiles.Add(new BibleBookTile(info) { Format = BibleGridFormat });
        }

        if (keepNumber is int n)
            SelectedBibleBook = BibleBooksAvailable.FirstOrDefault(b => b.Number == n);

        UpdateBibleViewState();
    }

    partial void OnSelectedBibleBookChanged(BibleBookInfo? value)
    {
        BibleChapters.Clear();
        BibleVerses.Clear();
        ChaptersTitle = value?.Name ?? string.Empty;
        foreach (var tile in BibleBookTiles)
            tile.IsSelected = tile.Number == value?.Number;
        if (value is not null && BibleBookTiles.FirstOrDefault(t => t.Number == value.Number) is { } focus)
            BibleBookTileFocusRequested?.Invoke(this, focus);

        if (value is not null && PrimaryVersion is not null)
        {
            foreach (var chapter in _bibles.GetChapterNumbers(PrimaryVersion.Id, value.Number))
                BibleChapters.Add(new ChapterOption(chapter));
        }

        UpdateBibleViewState();
    }

    [RelayCommand]
    private void BackToBooks() => SelectedBibleBook = null;

    // ── Versiones que quedaron marcadas ───────────────────────────

    private const string BibleVersionsKey = "bible.versions";

    /// <summary>Remembers which Bibles were active (the first is the one read), for the next time the program opens.</summary>
    private void SaveCheckedVersions()
    {
        if (_startingUp || _checkedVersionIds.Count == 0)
            return;
        _settings.Set(BibleVersionsKey, string.Join(",", _checkedVersionIds));
    }

    private void RestoreCheckedVersions()
    {
        var saved = (_settings.Get(BibleVersionsKey) ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var id) ? id : -1)
            .Where(id => id > 0)
            .Distinct()
            .Take(2);
        _checkedVersionIds.AddRange(saved);
    }

    // ── Vista en grilla ──────────────────────────────────────────

    private const string BibleGridFormatKey = "bible.grid.format";

    /// <summary>A grid tile asks to be shown: the book picked (or typed) may be far down.</summary>
    public event EventHandler<BibleBookTile>? BibleBookTileFocusRequested;

    /// <summary>The chapters and verses under the grid are open; closed, the books get the room.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BibleTileHeight), nameof(BibleTileWidth), nameof(BibleTileAbbrSize))]
    private bool _bibleChaptersOpen = true;

    /// <summary>How the book tiles look: only the abbreviation, abbreviation and name, or the name.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BibleTileHeight), nameof(BibleTileWidth), nameof(BibleTileAbbrSize),
        nameof(IsBibleGridAbbreviation), nameof(IsBibleGridBoth), nameof(IsBibleGridNames))]
    private BibleGridFormat _bibleGridFormat = BibleGridFormat.Abbreviation;

    public bool IsBibleGridAbbreviation
    {
        get => BibleGridFormat == BibleGridFormat.Abbreviation;
        set { if (value) BibleGridFormat = BibleGridFormat.Abbreviation; }
    }

    public bool IsBibleGridBoth
    {
        get => BibleGridFormat == BibleGridFormat.Both;
        set { if (value) BibleGridFormat = BibleGridFormat.Both; }
    }

    public bool IsBibleGridNames
    {
        get => BibleGridFormat == BibleGridFormat.Names;
        set { if (value) BibleGridFormat = BibleGridFormat.Names; }
    }

    public double BibleTileWidth => BibleGridFormat switch
    {
        BibleGridFormat.Abbreviation => BibleChaptersOpen ? 42 : 54,
        BibleGridFormat.Both => BibleChaptersOpen ? 60 : 78,
        _ => BibleChaptersOpen ? 92 : 112,
    };

    public double BibleTileHeight => BibleGridFormat switch
    {
        BibleGridFormat.Abbreviation => BibleChaptersOpen ? 30 : 40,
        BibleGridFormat.Both => BibleChaptersOpen ? 46 : 60,
        _ => BibleChaptersOpen ? 34 : 42,
    };

    public double BibleTileAbbrSize => BibleGridFormat switch
    {
        BibleGridFormat.Abbreviation => BibleChaptersOpen ? 13 : 16,
        _ => BibleChaptersOpen ? 15 : 19,
    };

    partial void OnBibleGridFormatChanged(BibleGridFormat value)
    {
        _settings.Set(BibleGridFormatKey, value.ToString());
        foreach (var tile in BibleBookTiles)
            tile.Format = value;
    }

    /// <summary>The one button over the grid: abbreviation → abbreviation and name → name → abbreviation.</summary>
    [RelayCommand]
    private void CycleBibleGridFormat() => BibleGridFormat = BibleGridFormat switch
    {
        BibleGridFormat.Abbreviation => BibleGridFormat.Both,
        BibleGridFormat.Both => BibleGridFormat.Names,
        _ => BibleGridFormat.Abbreviation,
    };

    private void LoadBibleGridFormat() =>
        BibleGridFormat = Enum.TryParse<BibleGridFormat>(_settings.Get(BibleGridFormatKey), out var format)
            && Enum.IsDefined(format) ? format : BibleGridFormat.Abbreviation;

    [RelayCommand]
    private void ToggleBibleChapters() => BibleChaptersOpen = !BibleChaptersOpen;

    private const string BibleGridViewKey = "bible.view.grid";

    /// <summary>The books of the primary version as coloured tiles (grid view).</summary>
    public ObservableCollection<BibleBookTile> BibleBookTiles { get; } = [];

    /// <summary>Verses of the chapter on screen, as numbered buttons (grid view).</summary>
    public ObservableCollection<VerseOption> BibleVerses { get; } = [];

    /// <summary>The Bible tab shows books, chapters and verses as grids instead of the list.</summary>
    [ObservableProperty]
    private bool _isBibleGridView;

    /// <summary>The grid is what is on screen right now (and no text search is covering it).</summary>
    [ObservableProperty]
    private bool _showBibleGrid;

    partial void OnIsBibleGridViewChanged(bool value)
    {
        _settings.Set(BibleGridViewKey, value ? "1" : "0");
        UpdateBibleViewState();
    }

    [RelayCommand]
    private void ToggleBibleView() => IsBibleGridView = !IsBibleGridView;

    [RelayCommand]
    private void SelectBibleBookTile(BibleBookTile? tile)
    {
        if (tile is null)
            return;

        BibleChaptersOpen = true;
        // Browsing replaces whatever was typed, as with the chapter buttons.
        if (!string.IsNullOrEmpty(BibleQuery))
            BibleQuery = string.Empty;
        SelectedBibleBook = tile.Info;
    }

    /// <summary>A verse button does what a click on that verse's slide does.</summary>
    [RelayCommand]
    private void SelectVerse(VerseOption? option)
    {
        if (option is null || _currentPassage is null)
            return;

        var index = FindVerseSlide(_currentPassage.Chapter, option.Number);
        if (index < 0)
            return;

        if (PreviewBeforeProject)
        {
            ShowBeforeProjecting(index);
            return;
        }

        MarkVerseSelected(Slides[index].Verses);
        GoLiveSlide(index);
        RememberLiveVerse(index);
    }

    private void MarkVerseSelected(VerseGroup? group)
    {
        foreach (var option in BibleVerses)
            option.IsSelected = group is not null && group.Contains(option.Number);
    }

    [RelayCommand]
    private void SelectChapter(ChapterOption? option)
    {
        if (option is null || SelectedBibleBook is null)
            return;

        // Browsing and typing a reference are two paths to the same grid;
        // clear the search box so they don't fight visually.
        BibleQuery = string.Empty;
        LoadBiblePassage(new BibleReference(SelectedBibleBook.Number, option.Number, null, null));
    }

    private void MarkChapterSelected(int? chapter)
    {
        foreach (var option in BibleChapters)
            option.IsSelected = option.Number == chapter;
    }

    /// <summary>Which of the three views (books / chapters / results) the Bible tab shows.</summary>
    private void UpdateBibleViewState()
    {
        ShowBibleResults = BibleSearchResults.Count > 0;
        ShowBibleGrid = IsBibleGridView && !ShowBibleResults;
        ShowChaptersView = !ShowBibleResults && !IsBibleGridView && SelectedBibleBook is not null;
        ShowBooksList = !ShowBibleResults && !IsBibleGridView && !ShowChaptersView;
    }

    partial void OnBibleQueryChanged(string value)
    {
        // The text changed, so the arrows are for editing it again.
        ArrowsDriveSlidesFromSearch = false;
        RunBibleQuery();
    }

    private void RunBibleQuery()
    {
        BibleSearchResults.Clear();

        if (PrimaryVersion is null)
        {
            BibleStatusText = Textos.Biblia_Estado_Importa;
            UpdateBibleViewState();
            return;
        }

        if (string.IsNullOrWhiteSpace(BibleQuery))
        {
            FilterBooks(null);
            BibleStatusText = Keys(BibleHint);
            UpdateBibleViewState();
            return;
        }

        // "?" asks for the words inside the verses. Everything else is taken
        // as a book, chapter and verse: that is what gets typed nine times
        // out of ten, and searching the text for "Juan" was never the point.
        var query = BibleQuery.Trim();
        if (query.StartsWith('?'))
        {
            FilterBooks(null);
            SearchBibleText(query[1..].Trim());
            UpdateBibleViewState();
            return;
        }

        var reference = ParseReference(BibleQuery);
        if (reference is not null)
        {
            FilterBooks(null);
            UpdateBibleViewState();

            // Park the left panel on the referenced book (chapter grid view).
            if (SelectedBibleBook?.Number != reference.BookNumber)
                SelectedBibleBook = BibleBooksAvailable.FirstOrDefault(b => b.Number == reference.BookNumber);

            // Always load the whole chapter; the referenced verse becomes
            // the "next up" selection, projected with Enter.
            LoadBiblePassage(new BibleReference(reference.BookNumber, reference.Chapter, null, null));

            if (reference.VerseStart is int verse)
            {
                var index = FindVerseSlide(reference.Chapter, verse);
                SetPreviewIndex(index);
                if (index >= 0)
                    BibleStatusText = string.Format(Textos.Biblia_Estado_Seleccionado, verse);
            }
            else
            {
                SetPreviewIndex(Slides.FirstOrDefault(s => s.JumpTarget is null)?.Index ?? -1);
            }
            return;
        }

        // Halfway through a reference ("juan 3:" before the verse): leave the
        // chapter grid and the slides as they are, the next key finishes it.
        if (System.Text.RegularExpressions.Regex.IsMatch(query, @"\p{L}.*\d"))
        {
            var bookPart = System.Text.RegularExpressions.Regex.Match(query, @"^\s*(\d\s*)?\p{L}[\p{L}\s.]*").Value;
            BibleStatusText = BibleBookLanguages.Find(bookPart, UiLanguage.Current) is null
                    && BibleBookCatalog.FindByName(bookPart, BibleBooksAvailable) is null
                ? string.Format(Textos.Biblia_Estado_LibroDesconocido, bookPart.Trim())
                : Textos.Biblia_Estado_SegiEscribiendo;
            UpdateBibleViewState();
            return;
        }

        // Not a full reference yet: narrow the book list to what fits. A
        // single fit opens its chapters straight away, so "juan" already
        // shows Juan's chapters before the number is typed.
        var fits = FilterBooks(query);
        if (fits.Count == 1)
        {
            if (SelectedBibleBook?.Number != fits[0].Number)
                SelectedBibleBook = fits[0];
            BibleStatusText = string.Format(Textos.Biblia_Estado_EscribiCapitulo, fits[0].Name, fits[0].Name);
        }
        else
        {
            SelectedBibleBook = null;
            BibleStatusText = fits.Count == 0
                ? string.Format(Textos.Biblia_Estado_NingunLibro, query, query, Keys(Textos.Biblia_Estado_BuscaEnTodo))
                : string.Format(Textos.Biblia_Estado_Libros, fits.Count, fits[0].Name);
        }

        UpdateBibleViewState();
    }

    private static string BibleHint =>
        Textos.Biblia_Estado_Ayuda;

    private void SearchBibleText(string words)
    {
        if (PrimaryVersion is null)
            return;

        if (words.Length < 3)
        {
            BibleStatusText = Textos.Biblia_Estado_TresLetras;
            return;
        }

        foreach (var result in BibleTextCleaner.ForList(_bibles.SearchText(PrimaryVersion.Id, words), ShowSelahAndTitles))
            BibleSearchResults.Add(Shown(result));

        BibleStatusText = BibleSearchResults.Count == 0
            ? string.Format(Textos.Biblia_Estado_NingunVersiculo, words)
            : string.Format(Textos.Biblia_Estado_Encontrados, BibleSearchResults.Count, words);
    }

    /// <summary>
    /// Shows only the books that the typed text could be the start of; null
    /// shows them all again. Returns the books that fit, in biblical order.
    /// </summary>
    private List<BibleBookInfo> FilterBooks(string? typed)
    {
        if (string.IsNullOrWhiteSpace(typed))
        {
            _listFilter.Apply(BibleBooksAvailable, null);
            return BibleBooksAvailable.ToList();
        }

        _listFilter.Apply(BibleBooksAvailable, book => BibleBookCatalog.StartsWith(book, typed));
        return BibleBooksAvailable.Where(b => BibleBookCatalog.StartsWith(b, typed)).ToList();
    }

    private void LoadBiblePassage(BibleReference reference)
    {
        var primary = PrimaryVersion;
        if (primary is null)
            return;

        NoteAction(string.Format(Textos.Biblia_Accion_AbrirCapitulo, BookName(reference.BookNumber), reference.Chapter, primary.Abbreviation));
        var showSelah = ShowSelahAndTitles;
        var verses = BibleTextCleaner.WithoutHiddenTitles(_bibles.GetPassage(primary.Id, reference), showSelah);
        if (verses.Count == 0)
        {
            BibleStatusText = Textos.Biblia_Estado_SinReferencia;
            return;
        }

        var secondary = SecondaryVersion;
        Dictionary<(int Chapter, int Verse), string>? secondaryTexts = null;
        if (secondary is not null)
        {
            secondaryTexts = BibleTextCleaner.WithoutHiddenTitles(_bibles.GetPassage(secondary.Id, reference), showSelah)
                .ToDictionary(v => (v.Chapter, v.Verse), v => v.Text);
        }

        // The grid stops showing the song, so the song list stops pointing at
        // it: otherwise clicking that same song again changes nothing and the
        // chapter stays on screen.
        if (SelectedSong is not null)
        {
            _lastOpenSongId = SelectedSong.Id;
            SelectedSong = null;
        }

        _currentPassage = reference;
        _lastOpenPassage = reference;
        _slidesBatch = true;
        try
        {
            FillBibleSlides(reference, primary, secondary, verses, secondaryTexts, showSelah);
        }
        finally
        {
            _slidesBatch = false;
            RefreshSlideFlags();
        }

        FinishBiblePassage(reference, verses);
    }

    private void FillBibleSlides(
        BibleReference reference,
        BibleVersionInfo primary,
        BibleVersionInfo? secondary,
        IReadOnlyList<BibleVerseResult> verses,
        Dictionary<(int Chapter, int Verse), string>? secondaryTexts,
        bool showSelah)
    {
        Slides.Clear();
        LiveSlideIndex = -1;
        PreviewSlideIndex = -1;

        // Loading a passage by hand steps out of the service order, the same
        // way choosing a song does. Otherwise the end of the playlist's verse
        // range kept jumping to the next item while the operator was just
        // reading through the chapter on their own.
        if (!_openingPlaylistItem)
            _currentPlaylistIndex = -1;

        // With the Bible's own colour or gradient, if it has one (tanda R).
        var theme = ShownBibleTheme;
        SyncBibleSplit();

        // Opening card: jump back to the previous chapter (crossing into the
        // previous book's last chapter when needed). Never projected as-is.
        if (GetPreviousChapter(reference) is var (prevBook, prevChapter, prevName))
        {
            Slides.Add(new SlideItemViewModel(
                _images,
                Slides.Count,
                Textos.Biblia_Grilla_Anterior,
                new SlideContent($"◀  {prevName} {prevChapter}", Textos.Biblia_Grilla_VolverCapitulo, Theme: theme),
                new BibleReference(prevBook, prevChapter, null, null),
                jumpToEnd: true));
        }

        var bookName = verses[0].BookName;
        IsWebPanelOpen = false;
        PreviewMedia = null;
        LeavePresentation();
        // The title is of the interface; the cards below are what gets projected.
        var shownName = BibleBookLanguages.Has(UiLanguage.Current) ? BookName(reference.BookNumber) : bookName;
        GridTitle = secondary is null
            ? $"{shownName} {reference.Chapter} · {primary.Abbreviation}"
            : $"{shownName} {reference.Chapter} · {primary.Abbreviation} + {secondary.Abbreviation}";

        foreach (var stored in VerseGrouping.Group(verses, secondaryTexts))
        {
            // Grouping compares the stored texts; only what reaches the
            // screen is cleaned, so the database and the search stay as they were.
            var group = stored with
            {
                Text = BibleTextCleaner.Clean(stored.Text, showSelah),
                SecondaryText = stored.SecondaryText is null ? null : BibleTextCleaner.Clean(stored.SecondaryText, showSelah),
            };
            var verseReference = $"{bookName} {group.Chapter}:{group.Numbers}";

            // Two versions: label each text inline with its abbreviation (like
            // BibleShow) and drop the version(s) from the reference.
            Func<string, string> label = text => text;
            Func<string, string> secondaryLabel = text => text;
            if (secondary is not null)
            {
                label = text => $"[{primary.Abbreviation}] {text}";
                secondaryLabel = text => $"[{secondary.Abbreviation}] {text}";
            }

            string Caption(string reference) => secondary is null && theme.ShowVersionName
                ? $"{reference} · {primary.Abbreviation}"
                : reference;

            // With «Dividir versículos largos» the reference says which part
            // it is, so it is measured with room for that.
            var splits = theme.VerseSplitMaxChars > 0;
            var measured = Caption(splits ? $"{verseReference} (9/9)" : verseReference);

            // First the theme's limit of characters, if it has one. Then,
            // as always, a part too long to read in one slide goes over
            // several, rather than shrinking past the theme's minimum.
            var parts = VerseSplitter.Split(group.Text, group.SecondaryText, theme.VerseSplitMaxChars)
                .SelectMany((piece, i) => _textMeasurer.SplitToFit(
                    new SlideContent(
                        i == 0 && theme.ShowVerseNumbers ? $"{group.Numbers}  {piece.Main}" : piece.Main,
                        measured, piece.Secondary, theme),
                    label, secondaryLabel, canvas: Services.OutputCanvas.Main.Current))
                .ToList();

            for (var part = 0; part < parts.Count; part++)
            {
                var slideLabel = $"{group.Chapter}:{group.Numbers}";
                if (parts.Count > 1)
                    slideLabel += $" ({part + 1}/{parts.Count})";

                var shownReference = splits && parts.Count > 1
                    ? $"{verseReference} ({part + 1}/{parts.Count})"
                    : verseReference;

                Slides.Add(new SlideItemViewModel(
                    _images,
                    Slides.Count,
                    slideLabel,
                    new SlideContent(parts[part].Main, Caption(shownReference), parts[part].Secondary, theme))
                {
                    Verses = group,
                });
            }
        }

        // Closing card: jump to the next chapter (crossing into the next
        // book when this was the last one). Never projected as-is.
        if (GetNextChapter(reference) is var (nextBook, nextChapter, nextName))
        {
            Slides.Add(new SlideItemViewModel(
                _images,
                Slides.Count,
                Textos.Biblia_Grilla_Siguiente,
                new SlideContent($"▶  {nextName} {nextChapter}", Textos.Biblia_Grilla_PasarCapitulo, Theme: theme),
                new BibleReference(nextBook, nextChapter, null, null)));
        }
    }

    private void FinishBiblePassage(BibleReference reference, IReadOnlyList<BibleVerseResult> verses)
    {
        if (SelectedBibleBook?.Number == reference.BookNumber)
        {
            MarkChapterSelected(reference.Chapter);
            BibleVerses.Clear();
            foreach (var number in verses.Where(v => v.Chapter == reference.Chapter).Select(v => v.Verse).Distinct().Order())
                BibleVerses.Add(new VerseOption(number));
        }

        PreviewSlide = Slides.FirstOrDefault(s => s.JumpTarget is null)?.Slide;
        BibleStatusText = PreviewBeforeProject
            ? string.Format(Textos.Biblia_Versiculos_ConPreview, verses.Count)
            : string.Format(Textos.Biblia_Versiculos_SinPreview, verses.Count);
    }

    /// <summary>A book's name in the version in use («Giovanni» in an Italian Bible).</summary>
    private string BookName(int number) =>
        BibleBooksAvailable.FirstOrDefault(b => b.Number == number)?.Name
        ?? BibleBookCatalog.FindByNumber(number)?.Name
        ?? string.Format(Textos.Biblia_LibroNumero, number);

    /// <summary>
    /// The books in the language of the program; with none from the version
    /// (no longer installed), all of them, so the name is still in that language.
    /// </summary>
    private static IReadOnlyList<BibleBookInfo> BooksToShow(IReadOnlyList<BibleBookInfo> books) =>
        BibleBookLanguages.Localize(
            books.Count == 0 && BibleBookLanguages.Has(UiLanguage.Current) ? BibleBookCatalog.Books : books,
            UiLanguage.Current);

    /// <summary>A verse found, as the lists of the interface name it.</summary>
    private BibleVerseResult Shown(BibleVerseResult verse) => BibleBookLanguages.Has(UiLanguage.Current)
        ? verse with { BookName = BookName(verse.BookNumber), VerseSeparator = BibleBookLanguages.Separator(UiLanguage.Current) }
        : verse;

    /// <summary>The books of the version in use with its own names: what is saved.</summary>
    private IReadOnlyList<BibleBookInfo> _versionBooks = [];

    /// <summary>A typed reference, read with the names of the version in use as well as the Spanish ones.</summary>
    private BibleReference? ParseReference(string? text) =>
        BibleReferenceParser.TryParse(text, BibleBooksAvailable, UiLanguage.Current);

    /// <summary>A reference written with the names of the version in use.</summary>
    private string FormatReference(BibleReference reference) =>
        BibleReferenceFormatter.Format(reference, BibleBooksAvailable, BibleBookLanguages.Separator(UiLanguage.Current));

    /// <summary>Previous chapter before a reference: within the book, or the previous book's last chapter.</summary>
    private (int Book, int Chapter, string Name)? GetPreviousChapter(BibleReference current)
    {
        var primary = PrimaryVersion;
        if (primary is null)
            return null;

        var previousInBook = _bibles.GetChapterNumbers(primary.Id, current.BookNumber)
            .Where(c => c < current.Chapter)
            .Cast<int?>()
            .LastOrDefault();
        if (previousInBook is int chapter)
            return (current.BookNumber, chapter, BookName(current.BookNumber));

        var previousBook = _bibles.GetAvailableBookNumbers(primary.Id)
            .Where(n => n < current.BookNumber)
            .Cast<int?>()
            .LastOrDefault();
        if (previousBook is int book)
        {
            var lastChapter = _bibles.GetChapterNumbers(primary.Id, book).Cast<int?>().LastOrDefault();
            if (lastChapter is int last)
                return (book, last, BookName(book));
        }

        return null;
    }

    /// <summary>Next chapter after a reference: within the book, or the next book's first chapter.</summary>
    private (int Book, int Chapter, string Name)? GetNextChapter(BibleReference current)
    {
        var primary = PrimaryVersion;
        if (primary is null)
            return null;

        var nextInBook = _bibles.GetChapterNumbers(primary.Id, current.BookNumber)
            .Where(c => c > current.Chapter)
            .Cast<int?>()
            .FirstOrDefault();
        if (nextInBook is int chapter)
            return (current.BookNumber, chapter, BookName(current.BookNumber));

        var nextBook = _bibles.GetAvailableBookNumbers(primary.Id)
            .Where(n => n > current.BookNumber)
            .Cast<int?>()
            .FirstOrDefault();
        if (nextBook is int book)
        {
            var firstChapter = _bibles.GetChapterNumbers(primary.Id, book).Cast<int?>().FirstOrDefault();
            if (firstChapter is int first)
                return (book, first, BookName(book));
        }

        return null;
    }

    /// <summary>Marks a slide as "next up": accent border, preview box, and scroll-into-view.</summary>
    private void SetPreviewIndex(int index)
    {
        foreach (var slide in Slides)
            slide.IsPreviewed = slide.Index == index;

        PreviewSlideIndex = index;
        if (index >= 0 && index < Slides.Count)
        {
            // A page of a presentation is a picture: it goes behind, with no words over it.
            PreviewPageMedia = Slides[index].Page;
            PreviewSlide = Slides[index].Page is null ? Slides[index].Slide : null;
        }
        MarkVerseSelected(index >= 0 && index < Slides.Count ? Slides[index].Verses : null);
    }

    /// <summary>Projects the verse a typed reference points to (Enter in the search box).</summary>
    [RelayCommand]
    private void ProjectReference()
    {
        var projected = ProjectReferenceCore();

        // "?words" remembers its verse in ProjectBibleResult.
        if (projected && !(BibleQuery ?? string.Empty).TrimStart().StartsWith('?'))
            RememberProjectedVerse();

        // Set after the whole thing: the book name written into the box above
        // fires OnBibleQueryChanged, which turns it off.
        ArrowsDriveSlidesFromSearch = projected && LiveSlideIndex >= 0;
    }

    /// <summary>
    /// A key typed in the box of the Bible (see <see cref="BibleSearchKeys"/>).
    /// Enter projects here; opening the history is the window's, so it is
    /// returned for the window to do.
    /// </summary>
    public BibleBoxAction PressBibleQueryKey(BibleBoxKey key, bool withoutModifiers)
    {
        var action = BibleSearchKeys.ForBox(
            key, withoutModifiers, string.IsNullOrEmpty(BibleQuery), BibleHistory.Count > 0);
        if (action == BibleBoxAction.Project)
            ProjectReferenceCommand.Execute(null);
        return action;
    }

    /// <summary>
    /// True while the arrows belong to the slides even though the focus is
    /// still in the search box: right after Enter projected a verse, the next
    /// verse is one arrow away (as in BibleShow). Typing, or clicking the box,
    /// gives the arrows back to the text.
    /// </summary>
    public bool ArrowsDriveSlidesFromSearch { get; set; }

    /// <summary>True when something went live.</summary>
    private bool ProjectReferenceCore()
    {
        var query = (BibleQuery ?? string.Empty).Trim();

        // "?words": Enter projects the first verse that says them.
        if (query.StartsWith('?'))
        {
            if (BibleSearchResults.FirstOrDefault() is not { } firstResult)
                return false;

            ProjectBibleResult(firstResult);
            return true;
        }

        // Only part of a book typed ("ju"): Enter opens the first book that
        // fits and leaves its name in the box, ready for the chapter number.
        if (query.Length > 0 && ParseReference(query) is null)
        {
            var book = BibleBooksAvailable.FirstOrDefault(b => BibleBookCatalog.StartsWith(b, query));
            if (book is not null)
                BibleQuery = book.Name + " ";
            return false;
        }

        // The box can still hold a reference while the grid shows a song the
        // operator went to since. Typing the same text again doesn't reload
        // it, so Enter would have projected a slide of the song.
        if (ParseReference(BibleQuery ?? string.Empty) is { } typed
            && (_currentPassage is null
                || _currentPassage.BookNumber != typed.BookNumber
                || _currentPassage.Chapter != typed.Chapter))
            RunBibleQuery();

        if (PreviewSlideIndex >= 0)
        {
            GoLiveSlide(PreviewSlideIndex);
            return true;
        }

        // Going live consumed the preview, so a second Enter lands here.
        // Re-derive the verse from the typed reference: without this it fell
        // back to the chapter's first verse (Enter, Enter projected 3:1).
        var reference = ParseReference(BibleQuery ?? string.Empty);
        if (reference?.VerseStart is int verse)
        {
            var index = FindVerseSlide(reference.Chapter, verse);
            if (index >= 0)
            {
                GoLiveSlide(index);
                return true;
            }
        }

        if (Slides.FirstOrDefault(s => s.JumpTarget is null) is not { } first)
            return false;

        GoLiveSlide(first.Index);
        return true;
    }

    // ── Resaltado en vivo ────────────────────────────────────────

    /// <summary>The box holds the terms, split by «;»; the appearances pointed at on the Live panel stay.</summary>
    partial void OnHighlightTextChanged(string value) =>
        _presentation.SetHighlight(_presentation.Highlight.WithTerms(HighlightSet.SplitTerms(value)));

    /// <summary>
    /// The operator pointed at words on the Live panel (positions in the main
    /// text of the live slide). Only that appearance is marked, not every one
    /// of the same word; Shift adds it to the earlier marks, and pointing at
    /// something already marked takes it off.
    /// </summary>
    public void MarkOnLive(TextSpan mark, bool addToOthers)
    {
        var text = _presentation.CurrentSlide?.MainText;
        if (string.IsNullOrEmpty(text) || mark.End > text.Length)
            return;

        var before = _presentation.Highlight;
        var after = before.Point(mark, text, addToOthers);
        _presentation.SetHighlight(after);

        // Pointing at a typed word took it off the Resaltar box as well.
        if (after.Terms.Count != before.Terms.Count)
            HighlightText = HighlightSet.JoinTerms(after.Terms);
    }

    [RelayCommand]
    private void ClearHighlight()
    {
        HighlightText = string.Empty;
        // The marks pointed at on the Live panel are not in the box.
        _presentation.SetHighlight(HighlightSet.None);
    }

    /// <summary>
    /// A new slide on screen drops the highlight (the presentation does it),
    /// so the box in the Resaltar tab empties too instead of showing a word
    /// that is no longer marked anywhere.
    /// </summary>
    private void SyncHighlightBox()
    {
        if (_presentation.Highlight.Terms.Count == 0 && HighlightText.Length > 0)
            HighlightText = string.Empty;
    }

    [RelayCommand]
    private void ProjectBibleResult(BibleVerseResult? result)
    {
        if (result is null)
            return;

        LoadBiblePassage(new BibleReference(result.BookNumber, result.Chapter, null, null));
        var index = FindVerseSlide(result.Chapter, result.Verse);
        if (index < 0)
            return;

        GoLiveSlide(index);
        if (LiveSlideIndex == index)
            RememberVerse(new BibleReference(result.BookNumber, result.Chapter, result.Verse, null));
    }

    // ── Historial de versículos buscados ─────────────────────────

    private void LoadBibleHistory()
    {
        ShowBibleHistory(BibleHistoryList.Parse(_settings.Get(BibleHistoryKey)));
    }

    /// <summary>The history with each book named in its own version's language («Giovanni 3:16 · NR06»).</summary>
    private void ShowBibleHistory(IEnumerable<BibleHistoryEntry> entries)
    {
        var named = BibleHistoryList.WithBookNames(
            entries, id => BooksToShow(BibleBookNames.ForVersion(_bibles.GetBookNames(id))),
            BibleBookLanguages.Separator(UiLanguage.Current));
        BibleHistory.Clear();
        foreach (var entry in named)
            BibleHistory.Add(entry);
    }

    /// <summary>
    /// The verse that just went live from the search box: what was typed when
    /// it points at the live slide, otherwise the verses the slide shows (a
    /// paragraph of the TLA, or the chapter's first verse after a bare Enter).
    /// </summary>
    private void RememberProjectedVerse()
    {
        if (_currentPassage is null
            || LiveSlideIndex < 0 || LiveSlideIndex >= Slides.Count
            || Slides[LiveSlideIndex].Verses is not { } group)
            return;

        var typed = ParseReference(BibleQuery ?? string.Empty);
        if (typed is { VerseStart: int start }
            && typed.BookNumber == _currentPassage.BookNumber
            && typed.Chapter == group.Chapter
            && group.Contains(start))
            RememberVerse(typed);
        else
            RememberVerse(new BibleReference(_currentPassage.BookNumber, group.Chapter, group.FirstVerse, group.LastVerse));
    }

    /// <summary>A verse the operator picked (a card, a verse button, the phone) enters the history at once.</summary>
    private void RememberLiveVerse(int index)
    {
        if (_currentPassage is not null && LiveSlideIndex == index && index >= 0 && index < Slides.Count
            && Slides[index].Verses is { } group)
            RememberVerse(new BibleReference(_currentPassage.BookNumber, group.Chapter, group.FirstVerse, group.LastVerse));
    }

    private static readonly TimeSpan VerseDwell = TimeSpan.FromSeconds(5);
    private IUiTimer? _verseDwellTimer;
    private Action? _rememberDwelledVerse;

    /// <summary>
    /// A verse reached with the arrows enters the history only if it stays on
    /// screen for a while: the ones passed on the way do not.
    /// </summary>
    private void RememberLiveVerseAfterDwell()
    {
        if (_currentPassage is null || LiveSlideIndex < 0 || LiveSlideIndex >= Slides.Count
            || Slides[LiveSlideIndex] is not { Verses: { } group, Slide: var slide })
            return;

        var reference = new BibleReference(_currentPassage.BookNumber, group.Chapter, group.FirstVerse, group.LastVerse);
        _rememberDwelledVerse = () =>
        {
            // Still what the congregation sees: not covered, off or replaced.
            if (IsProjecting && _presentation.State == OutputState.Content
                && ReferenceEquals(_presentation.CurrentSlide, slide))
                RememberVerse(reference);
        };

        if (_verseDwellTimer is null)
        {
            _verseDwellTimer = _timers.Create(VerseDwell);
            _verseDwellTimer.Tick += (_, _) =>
            {
                _verseDwellTimer.Stop();
                _rememberDwelledVerse?.Invoke();
            };
        }

        _verseDwellTimer.Stop();
        _verseDwellTimer.Start();
    }

    /// <summary>Puts a projected verse on top of the history.</summary>
    private void RememberVerse(BibleReference reference)
    {
        if (reference.VerseStart is not int start)
            return;

        var primary = PrimaryVersion;
        var entry = new BibleHistoryEntry(
            reference.BookNumber, reference.Chapter, start,
            reference.VerseEnd is int end && end != start ? end : null,
            primary?.Id, primary?.Abbreviation ?? string.Empty,
            SecondaryVersion?.Id, DateTimeOffset.Now);

        ShowBibleHistory(BibleHistoryList.Add(BibleHistory, entry));

        _settings.Set(BibleHistoryKey, BibleHistoryList.Serialize(BibleHistory));
    }

    /// <summary>
    /// Brings a history entry back: its versions when they are installed, the
    /// chapter loaded and the verse marked. Projecting is a separate step.
    /// </summary>
    [RelayCommand]
    private void OpenHistoryEntry(BibleHistoryEntry? entry)
    {
        if (entry is null)
            return;

        RestoreHistoryVersions(entry);

        // Typing the same text again would not reload anything.
        var text = FormatReference(entry.ToReference());
        if (BibleQuery == text)
            RunBibleQuery();
        else
            BibleQuery = text;
    }

    [RelayCommand]
    private void ProjectHistoryEntry(BibleHistoryEntry? entry)
    {
        if (entry is null)
            return;

        OpenHistoryEntry(entry);
        ProjectReference();
    }

    [RelayCommand]
    private void ClearBibleHistory()
    {
        BibleHistory.Clear();
        _settings.Set(BibleHistoryKey, BibleHistoryList.Serialize(BibleHistory));
        StatusText = Textos.Biblia_Estado_HistorialBorrado;
    }

    /// <summary>
    /// The version the verse was read in becomes the main one, and the second
    /// version comes back too, as long as they are still installed. When the
    /// main one is already right and the entry had no second, nothing moves.
    /// </summary>
    private void RestoreHistoryVersions(BibleHistoryEntry entry)
    {
        var primary = entry.VersionId is int primaryId
            ? BibleVersionOptions.FirstOrDefault(o => o.Info.Id == primaryId)
            : null;
        var secondary = entry.SecondaryVersionId is int secondaryId
            ? BibleVersionOptions.FirstOrDefault(o => o.Info.Id == secondaryId)
            : null;

        if (primary is not null && PrimaryVersion?.Id != primary.Info.Id)
            SelectSoloVersion(primary);

        if (secondary is not null && secondary.Info.Id != PrimaryVersion?.Id && SecondaryVersion?.Id != secondary.Info.Id)
            secondary.IsSelected = true;
    }

    private void LoadBibleVersions()
    {
        if (_checkedVersionIds.Count == 0)
            RestoreCheckedVersions();

        _suppressVersionEvents = true;

        var keepSelectedId = SelectedBibleVersionOption?.Info.Id;
        foreach (var option in BibleVersionOptions)
            option.PropertyChanged -= OnVersionOptionChanged;
        BibleVersionOptions.Clear();

        foreach (var version in _bibles.GetVersions())
        {
            var option = new BibleVersionOption(version)
            {
                IsSelected = _checkedVersionIds.Contains(version.Id),
            };
            option.PropertyChanged += OnVersionOptionChanged;
            BibleVersionOptions.Add(option);
        }

        // Drop checked ids whose version no longer exists.
        _checkedVersionIds.RemoveAll(id => BibleVersionOptions.All(o => o.Info.Id != id));

        // Something must be projectable: default to the first version.
        if (_checkedVersionIds.Count == 0 && BibleVersionOptions.Count > 0)
        {
            BibleVersionOptions[0].IsSelected = true;
            _checkedVersionIds.Add(BibleVersionOptions[0].Info.Id);
        }

        SelectedBibleVersionOption =
            BibleVersionOptions.FirstOrDefault(o => o.Info.Id == keepSelectedId)
            ?? BibleVersionOptions.FirstOrDefault();

        _suppressVersionEvents = false;
        UpdateVersionBadges();
        LoadBibleBooksAvailable();

        // A version installed or removed changes how its history entries are named.
        if (BibleHistory.Count > 0)
            ShowBibleHistory(BibleHistory.ToList());
    }

    /// <summary>Added to the messages of an import that did not work: where the formats are explained.</summary>
    private static string HelpHint =>
        Textos.Biblia_Importar_HayEjemplo;

    /// <summary>
    /// «Cómo preparar una Biblia para importar…»: the two formats, an example of
    /// each and the instructions for an AI. It can lead straight into the import.
    /// </summary>
    [RelayCommand]
    private void ShowBibleFormatHelp()
    {
        if (_bibleFormatHelp.Show())
            ImportBible();
    }

    [RelayCommand]
    private void ImportBible()
    {
        var file = _dialogs.OpenFile(new OpenFileRequest(Textos.Biblia_Importar_Titulo,
        [
            new FileFilter(Textos.Biblia_Importar_Filtro, ["*.json", "*.xml"]),
            new FileFilter("JSON", ["*.json"]),
            new FileFilter(Textos.Biblia_Importar_FiltroXml, ["*.xml"]),
        ]));
        if (file is null)
            return;

        ParsedBible parsed;
        try
        {
            var content = ReadTextFile(file);
            parsed = Path.GetExtension(file).ToLowerInvariant() == ".xml"
                ? XmlBibleImporter.Parse(content)
                : JsonBibleImporter.Parse(content);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Falló el análisis de la Biblia {Path}", file);
            Notice.Show(ex.Message + HelpHint, Textos.Biblia_Importar_NoSeLeyo, NoticeKind.Error);
            return;
        }

        if (parsed.VerseCount == 0)
        {
            Notice.Show(
                Textos.Biblia_Importar_SinVersiculos
                + HelpHint,
                kind: NoticeKind.Warning);
            return;
        }

        var suggestion = Path.GetFileNameWithoutExtension(file);
        var metadata = _bibleImportDialog.Prompt(suggestion);
        if (metadata is null)
            return;

        // One the library already has: asked first, and the new copy takes its place.
        var entry = new BiblePackageEntry(string.Empty, metadata.Name, metadata.Abbreviation, metadata.Language);
        var plan = ConfirmReplacing([entry], e => e, "importar");
        if (plan is null || plan.Count == 0)
            return;

        var saved = _bibles.Import(metadata.Name, metadata.Abbreviation, metadata.Language, parsed);
        ReplaceOldCopies(plan[0].Replaces, saved.Id);
        var activeReplaced = KeepActiveAfterReplacing([(plan[0].Replaces, saved.Id)]);
        LoadBibleVersions();
        if (activeReplaced)
            RefreshAfterVersionChange();

        // Leave the freshly imported version active for projection.
        var imported = BibleVersionOptions.FirstOrDefault(o => o.Info.Id == saved.Id);
        if (imported is not null)
        {
            SelectedBibleVersionOption = imported;
            if (!imported.IsSelected)
                imported.IsSelected = true;
        }

        var message = string.Format(Textos.Biblia_Importar_Importada, saved.Name, parsed.VerseCount);
        if (parsed.MissingBookNumbers.Count > 0)
            message += string.Format(Textos.Biblia_Importar_Faltan, parsed.MissingBookNumbers.Count);
        BibleStatusText = message;
        Log.Information(
            "Biblia importada: {Name} ({Abbreviation}), {Verses} versículos, {Missing} libros faltantes",
            saved.Name, saved.Abbreviation, parsed.VerseCount, parsed.MissingBookNumbers.Count);
    }

    [RelayCommand]
    private void RenameBibleVersion(BibleVersionOption? option)
    {
        var target = (option ?? SelectedBibleVersionOption)?.Info;
        if (target is null)
            return;

        var answer = _textPrompt.AskTwo(
            Textos.Biblia_Version_Editar,
            Textos.Sermones_Renombrar_Nombre, target.Name,
            Textos.Biblia_Version_Abreviatura, target.Abbreviation);
        if (answer is not var (name, abbreviation))
            return;

        name = string.IsNullOrWhiteSpace(name) ? target.Name : name;
        abbreviation = string.IsNullOrWhiteSpace(abbreviation) ? target.Abbreviation : abbreviation;
        if (name == target.Name && abbreviation == target.Abbreviation)
            return;

        _bibles.UpdateVersion(target.Id, name, abbreviation);
        LoadBibleVersions();

        // The playlist captions carry the abbreviation, and the slides on the
        // grid show it in their reference: both are read again.
        if (abbreviation != target.Abbreviation)
        {
            LoadPlaylists(null);
            if (_currentPassage is not null)
                RebuildSlidesPreservingLive(() => LoadBiblePassage(_currentPassage));
        }

        BibleStatusText = Textos.Biblia_Version_Actualizada;
    }

    [RelayCommand]
    private void DeleteBibleVersion(BibleVersionOption? option)
    {
        var target = (option ?? SelectedBibleVersionOption)?.Info;
        if (target is null)
            return;

        var confirm = Notice.Confirm(
            string.Format(Textos.Biblia_Version_Eliminar, target.Name, target.VerseCount),
            Textos.Biblioteca_Sermones_MenuEliminar, destructive: true);
        if (!confirm)
            return;

        var wasActive = _checkedVersionIds.Contains(target.Id);
        _bibles.DeleteVersion(target.Id);
        SelectedBibleVersionOption = null;
        LoadBibleVersions();
        // The text on the grid came from the version that is gone.
        if (wasActive)
            RefreshAfterVersionChange();
        BibleStatusText = Textos.Biblia_Version_Eliminada;
    }

    /// <summary>
    /// Saves a version to a file this same program can import again (the JSON
    /// of <see cref="JsonBibleImporter"/>), to move it to another computer.
    /// </summary>
    [RelayCommand]
    private void ExportBibleVersion(BibleVersionOption? option)
    {
        var target = (option ?? SelectedBibleVersionOption)?.Info;
        if (target is null)
            return;

        var invalid = Path.GetInvalidFileNameChars();
        var fileName = new string(target.Name.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        var path = _dialogs.SaveFile(new SaveFileRequest(Textos.Biblia_Exportar_Titulo,
            [new FileFilter(Textos.Biblia_Exportar_Filtro, ["*.json"])])
        {
            FileName = fileName + ".json",
            AddExtension = true,
            DefaultExtension = ".json",
        });
        if (path is null)
            return;

        try
        {
            var json = JsonBibleExporter.ToJson(_bibles.ReadVersion(target.Id));
            File.WriteAllText(path, json, new UTF8Encoding(false));
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Falló la exportación de la Biblia {Name}", target.Name);
            Notice.Show(ex.Message, Textos.Biblia_Exportar_NoSeGuardo, NoticeKind.Error);
            return;
        }

        BibleStatusText = string.Format(Textos.Biblia_Exportar_Exportada, target.Name);
        Log.Information("Biblia exportada: {Name} a {Path}", target.Name, path);
    }
}
