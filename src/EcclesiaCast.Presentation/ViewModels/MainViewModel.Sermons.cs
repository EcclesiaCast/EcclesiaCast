using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// «Sermones»: presentations made in the design editor. They are songs with
/// <see cref="Song.IsSermon"/> set, listed in their own tab of the library.
/// </summary>
public sealed partial class MainViewModel
{
    /// <summary>The library shows the sermons instead of the songs.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSongsTabChecked), nameof(IsSermonTabChecked), nameof(LibraryTitle))]
    private bool _isSermonTab;

    [ObservableProperty]
    private bool _isSermonLibraryEmpty;

    /// <summary>The lines-per-slide choice: songs only.</summary>
    [ObservableProperty]
    private bool _showSongLines;

    private int? _lastOpenSermonId;

    public string LibraryTitle => IsSermonTab ? Textos.Biblioteca_Titulo_Sermones : Textos.Biblioteca_Titulo_Canciones;

    // The tab buttons only report being chosen; being unchosen is the other button's job.
    public bool IsSongsTabChecked
    {
        get => !IsBibleTabActive && !IsSermonTab;
        set
        {
            if (value)
                ChooseLibraryTab(sermons: false);
        }
    }

    public bool IsSermonTabChecked
    {
        get => !IsBibleTabActive && IsSermonTab;
        set
        {
            if (value)
                ChooseLibraryTab(sermons: true);
        }
    }

    /// <summary>The «Canciones» and «Sermones» tab buttons of the Avalonia window (WPF's set the two properties above).</summary>
    [RelayCommand]
    private void ChooseSongsTab() => ChooseLibraryTab(sermons: false);

    [RelayCommand]
    private void ChooseSermonsTab() => ChooseLibraryTab(sermons: true);

    private void ChooseLibraryTab(bool sermons)
    {
        var fromBible = IsBibleTabActive;
        var changed = IsSermonTab != sermons;
        IsSermonTab = sermons;
        IsBibleTabActive = false;

        // Coming from the Bible, OnIsBibleTabActiveChanged already brought the centre back.
        if (changed && !fromBible)
            ShowCenterOfTab(false);
    }

    partial void OnIsSermonTabChanged(bool value)
    {
        SearchText = string.Empty;
        LoadSongs();
    }

    /// <summary>A song or sermon by id, switching to its tab and dropping the search so it is in the list.</summary>
    private Song? FindInLibrary(int id)
    {
        if (Songs.FirstOrDefault(s => s.Id == id) is { } listed)
            return listed;
        if (_songs.Get(id) is not { } stored)
            return null;

        IsSermonTab = stored.IsSermon;
        if (!string.IsNullOrEmpty(SearchText))
            SearchText = string.Empty;
        return Songs.FirstOrDefault(s => s.Id == id);
    }

    /// <summary>Asks for a name and goes straight to the design editor.</summary>
    [RelayCommand]
    private void NewSermon()
    {
        var name = _textPrompt.Ask(Textos.Sermones_Nuevo_Titulo, Textos.Sermones_Nuevo_Pregunta)?.Trim();
        if (string.IsNullOrEmpty(name))
            return;

        // Saved before the editor opens, so closing it never loses the name.
        // The first slide is the title.
        NoteAction(string.Format(Textos.Formato_GuardarSermon, name));
        var sermon = new Song { Title = name, IsSermon = true };
        sermon.Sections = [SermonSlides.Create(SermonFormat.Title, ResolveSongTheme(sermon).TextColor, name)];
        var saved = _songs.Save(sermon);

        ShowSermon(saved.Id);
        EditSongDesign(null);
    }

    /// <summary>
    /// «Anuncio con QR…»: a new sermon with that one slide, named after its
    /// title and already in a design made for it, ready to project.
    /// </summary>
    [RelayCommand]
    private void NewQrAnnouncement()
    {
        if (_qrAnnouncement.Ask() is not { } asked)
            return;

        var design = SermonDesigns.ForQr[0];
        NoteAction(string.Format(Textos.Formato_GuardarSermon, asked.Title));
        var sermon = new Song { Title = asked.Title, IsSermon = true };
        var color = ResolveSongTheme(sermon).TextColor;
        sermon.Sections = [SermonSlides.QrAnnouncement(asked.Title, asked.Text, asked.Content, color, design)];
        var saved = _songs.Save(sermon);
        new SongThemes(_themes, _songs).SaveOwn(saved, design.ApplyTo(ResolveSongTheme(saved)));

        ShowSermon(saved.Id);
        StatusText = Textos.Qr_AnuncioListo;
    }

    [RelayCommand]
    private void RenameSermon(Song? song)
    {
        if (song is null || _songs.Get(song.Id) is not { } stored)
            return;

        var name = _textPrompt.Ask(Textos.Sermones_Renombrar_Titulo, Textos.Sermones_Renombrar_Nombre, stored.Title)?.Trim();
        if (string.IsNullOrEmpty(name) || name == stored.Title)
            return;

        stored.Title = name;
        NoteAction(string.Format(Textos.Formato_GuardarSermon, name));
        _songs.Save(stored);
        ShowSermon(stored.Id);
    }

    /// <summary>
    /// A new slide of the chosen format after <paramref name="after"/> (or at
    /// the end), opened in the editor to write on it. «Cancelar» takes it back.
    /// </summary>
    public void NewSermonSlide(SermonFormat format, SlideItemViewModel? after)
    {
        if (SelectedSong is not { IsSermon: true } song)
            return;

        // «Versículos de la Biblia…» asks for the passage and brings its
        // verses. Only with no Bible installed is it a slide to write by hand.
        if (format == SermonFormat.Verse && PrimaryVersion is not null)
        {
            AddVersesFromBible(after);
            return;
        }

        if (format == SermonFormat.QrAnnouncement)
        {
            if (_qrAnnouncement.Ask() is not { } asked)
                return;
            var slide = SermonSlides.QrAnnouncement(
                asked.Title, asked.Text, asked.Content, ResolveSongTheme(song).TextColor, DesignOf(song));
            InsertSermonSlides(song, after, [slide], Textos.Qr_Deshacer);
            StatusText = Textos.Qr_AnuncioAgregado;
            return;
        }

        var theme = ResolveSongTheme(song);
        var before = SongSnapshot.Of(song);
        var previous = song.Sections.ToList();
        var at = SectionOf(after) is { } section
            ? song.Sections.FindIndex(s => s.Id == section.Id) + 1
            : song.Sections.Count;
        at = Math.Clamp(at, 0, song.Sections.Count);
        song.Sections.Insert(at, SermonSlides.Create(format, theme.TextColor, design: DesignOf(song)));

        var look = SermonLookFor(song);
        if (!_songDesigner.Edit(song, theme, at, look))
        {
            song.Sections = previous;
            if (look?.ThemeChanged == true)
                ReloadSongKeepingPlace(song.Id);
            return;
        }

        RememberSongChange(before, Textos.Sermones_Deshacer_Nueva);
        SaveChosenLook(song, look.PendingChoice);
        NoteAction(string.Format(Textos.Formato_GuardarSermon, song.Title));
        var saved = _songs.Save(song);
        ReloadSongKeepingPlace(saved.Id);
        StatusText = Textos.Sermones_Guardado;
    }

    /// <summary>The design the open sermon is wearing, so the slides added to it match.</summary>
    private SermonDesign? DesignOf(Song song) => SermonDesign.Of(ResolveSongTheme(song));

    /// <summary>
    /// One point of a slide as a slide of its own, a title, after it and after
    /// the points before it already separated, so they follow the order of the
    /// points. The point stays where it was: the operator takes it out of the
    /// list if it should not be repeated.
    /// </summary>
    public void SeparatePointAsTitle(SlideItemViewModel slide, string point)
    {
        if (SelectedSong is not { IsSermon: true } song || SectionOf(slide) is not { } section)
            return;

        var theme = ResolveSongTheme(song);
        var at = SermonSlides.WhereToSeparate(song.Sections, song.Sections.FindIndex(s => s.Id == section.Id), point);
        InsertSermonSlidesAt(song, at, [SermonSlides.PointAsTitle(point, theme.TextColor, DesignOf(song))],
            Textos.Sermones_Deshacer_Separar);
        StatusText = string.Format(Textos.Sermones_PuntoComoTitulo, point);
    }

    /// <summary>
    /// Asks for a passage («Juan 2:3-7»), how many verses go on each slide and
    /// their look (the sermon's or the Bible's), and adds the slides after
    /// <paramref name="after"/> (or at the end).
    /// </summary>
    public void AddVersesFromBible(SlideItemViewModel? after)
    {
        if (SelectedSong is not { IsSermon: true } song)
            return;
        if (PrimaryVersion is null)
        {
            StatusText = Textos.Sermones_SinBiblia;
            return;
        }

        if (_textPrompt.AskVerses(Textos.Sermones_Versiculos_Titulo, Textos.Sermones_Versiculos_Pasaje, LastVersesRequest(), true, PassageProblem,
                VersionChoices())
            is not { } asked
            || ParseReference(asked.Passage) is not { } reference)
        {
            return;
        }

        RememberVersesRequest(asked);
        var theme = ResolveSongTheme(song);
        var version = string.IsNullOrWhiteSpace(asked.Version) ? PrimaryVersion.Abbreviation : asked.Version;

        // A second Bible without these verses is left out rather than shown empty.
        var secondVerses = asked.Second is { } second && second != version ? VersesIn(reference, second) : [];
        var slides = SermonSlides.FromVerses(VersesOf(reference, version), asked.PerSlide, theme.TextColor, DesignOf(song),
            asked.Look, version, secondVersion: secondVerses.Count > 0 ? asked.Second : null,
            secondVerses: secondVerses);
        InsertSermonSlides(song, after, slides, Textos.Sermones_Deshacer_Versiculos);
        StatusText = slides.Count == 1
            ? Textos.Sermones_Versiculos_Uno
            : string.Format(Textos.Sermones_Versiculos_Varios, slides.Count);
    }

    private const string VersesVersionKey = "sermon.verses.version";
    private const string VersesSecondKey = "sermon.verses.second";

    /// <summary>What the last «Versículos de la Biblia…» chose, so the next one starts there.</summary>
    private VersesRequest? _lastVersesRequest;

    /// <summary>
    /// How the next «Versículos de la Biblia…» starts: as the last one, and
    /// its version and second version also after closing the program (tanda N).
    /// A Bible no longer installed is left out.
    /// </summary>
    private VersesRequest LastVersesRequest()
    {
        var last = _lastVersesRequest ?? new VersesRequest(string.Empty,
            Version: _settings.Get(VersesVersionKey), Second: _settings.Get(VersesSecondKey));
        var installed = VersionChoices();
        return last with
        {
            Passage = string.Empty,
            Version = last.Version is { } v && installed.Contains(v) ? v : PrimaryVersion?.Abbreviation,
            Second = last.Second is { } s && installed.Contains(s) ? s : null,
        };
    }

    private void RememberVersesRequest(VersesRequest asked)
    {
        _lastVersesRequest = asked with { Passage = string.Empty };
        _settings.Set(VersesVersionKey, asked.Version ?? string.Empty);
        _settings.Set(VersesSecondKey, asked.Second ?? string.Empty);
    }

    /// <summary>Why a typed passage cannot be used in a version («Salmos tiene 150 capítulos…»), or null when it can.</summary>
    private string? PassageProblem(string passage, string? version)
    {
        if (PrimaryVersion is null)
            return Textos.Sermones_SinBiblia;
        if (ParseReference(passage) is not { } reference)
            return Textos.Sermones_PasajeNoEntendido;
        var info = InstalledVersion(version) ?? PrimaryVersion;
        return VersesOf(reference, info.Abbreviation).Count > 0 ? null : ExplainMissingPassage(info.Id, reference);
    }

    /// <summary>An installed Bible by its abbreviation, or null.</summary>
    private BibleVersionInfo? InstalledVersion(string? abbreviation) =>
        string.IsNullOrWhiteSpace(abbreviation)
            ? null
            : BibleVersionOptions.FirstOrDefault(o => o.Info.Abbreviation == abbreviation)?.Info;

    /// <summary>The verses of a passage in the Bible in use, cleaned as the Bible tab shows them.</summary>
    private IReadOnlyList<BibleVerseResult> VersesOf(BibleReference reference) =>
        PrimaryVersion is null
            ? []
            : BibleTextCleaner.WithoutHiddenTitles(_bibles.GetPassage(PrimaryVersion.Id, reference), ShowSelahAndTitles);

    /// <summary>The verses of a passage in a version (the Bible in use when it is not installed).</summary>
    private IReadOnlyList<BibleVerseResult> VersesOf(BibleReference reference, string? version) =>
        InstalledVersion(version) is { } info && info.Id != PrimaryVersion?.Id
            ? VersesIn(reference, info.Abbreviation)
            : VersesOf(reference);

    /// <summary>The verses of a passage in another installed Bible, by its abbreviation; empty when it is not there.</summary>
    private IReadOnlyList<BibleVerseResult> VersesIn(BibleReference reference, string abbreviation) =>
        InstalledVersion(abbreviation) is { } version
            ? BibleTextCleaner.WithoutHiddenTitles(_bibles.GetPassage(version.Id, reference), ShowSelahAndTitles)
            : [];

    /// <summary>The Bibles a passage can be taken from: their abbreviations, the one in use first.</summary>
    private IReadOnlyList<string> VersionChoices() =>
        BibleVersionOptions.Select(o => o.Info)
            .OrderBy(v => v.Id == PrimaryVersion?.Id ? 0 : 1)
            .Select(v => v.Abbreviation)
            .Distinct()
            .ToList();

    /// <summary>Puts ready-made slides after one (or at the end) and saves the sermon.</summary>
    private void InsertSermonSlides(Song song, SlideItemViewModel? after, IReadOnlyList<SongSection> added, string what)
    {
        var at = SectionOf(after) is { } section
            ? song.Sections.FindIndex(s => s.Id == section.Id) + 1
            : song.Sections.Count;
        InsertSermonSlidesAt(song, at, added, what);
    }

    /// <summary>Puts ready-made slides at a place of the sermon and saves it.</summary>
    private void InsertSermonSlidesAt(Song song, int at, IReadOnlyList<SongSection> added, string what)
    {
        var before = SongSnapshot.Of(song);
        song.Sections.InsertRange(Math.Clamp(at, 0, song.Sections.Count), added);

        RememberSongChange(before, what);
        NoteAction(string.Format(Textos.Formato_GuardarSermon, song.Title));
        var saved = _songs.Save(song);
        ReloadSongKeepingPlace(saved.Id);
    }

    /// <summary>
    /// Right click on a sermon (in the list or on a slide) → «Diseño del
    /// sermón…»: the gallery of designs, with the sermon drawn in each one.
    /// </summary>
    [RelayCommand]
    private void DesignSermonFor(Song? song)
    {
        if (song is null || FindInLibrary(song.Id) is not { IsSermon: true } listed)
            return;
        if (SelectedSong?.Id != listed.Id)
            SelectedSong = listed;
        if (SelectedSong is { } open)
            ChooseLookFor(open);
    }

    /// <summary>Right click on a sermon → «Retocar el diseño del sermón…»: the sermon editor, opening its design editor.</summary>
    [RelayCommand]
    private void ThemeSermonFor(Song? song) => OpenSermonEditor(song, SermonLookStart.Theme);

    private void OpenSermonEditor(Song? song, SermonLookStart start)
    {
        if (song is null || FindInLibrary(song.Id) is not { IsSermon: true } listed)
            return;
        if (SelectedSong?.Id != listed.Id)
            SelectedSong = listed;
        EditSongDesignStarting(null, start);
    }

    /// <summary>
    /// The editor's look: the gallery («🎨 Diseño…» in a sermon, «🎨 Tema…»
    /// in a song) and the theme editor. What is chosen in the gallery waits
    /// for «Guardar»; the theme editor saves on its own, as it does everywhere.
    /// A sermon's also carries the verses of the Bible.
    /// </summary>
    private SermonLook SermonLookFor(Song song, SermonLookStart start = SermonLookStart.None)
    {
        SermonLook? look = null;
        look = new SermonLook
        {
            StartWith = start,
            Choices = pending => LookChoicesFor(song, pending, look?.HasQrSlide?.Invoke() == true),
            ChooseLook = _songDesigner.ChooseLook,
            EditTheme = pending =>
            {
                // A look chosen a moment ago becomes the theme first, so the
                // theme editor starts from what the operator is looking at.
                SaveChosenLook(song, pending);
                look!.ThemeChanged = true;
                _themeManager.ShowForSong(song);
                return ResolveSongTheme(song);
            },
            EditDesign = !song.IsSermon
                ? null
                : (pending, slides) =>
                {
                    // The design chosen a moment ago is the one retouched.
                    SaveChosenLook(song, pending);
                    look!.ThemeChanged |= pending is { IsSaved: false };
                    if (EditSermonDesign(song, slides) is null)
                        return null;
                    look!.ThemeChanged = true;
                    return ResolveSongTheme(song);
                },
            Backdrop = SongBackdropFor(song),
        };

        if (song.IsSermon && PrimaryVersion is not null)
        {
            look = new SermonLook
            {
                StartWith = look.StartWith,
                Choices = look.Choices,
                ChooseLook = look.ChooseLook,
                EditTheme = look.EditTheme,
                EditDesign = look.EditDesign,
                Backdrop = look.Backdrop,
                BibleTheme = DefaultBibleTheme,
                Version = PrimaryVersion.Abbreviation,
                AskVerses = (title, message, start, withOptions) =>
                {
                    // A new passage starts with what the last one chose.
                    if (withOptions && string.IsNullOrEmpty(start.Passage))
                        start = LastVersesRequest();
                    var asked = _textPrompt.AskVerses(title, message, start, withOptions, PassageProblem, VersionChoices());
                    if (asked is not null && withOptions)
                        RememberVersesRequest(asked);
                    return asked;
                },
                ReadPassage = ParseReference,
                GetVerses = VersesOf,
                GetVersesIn = VersesIn,
            };
        }

        return look;
    }

    /// <summary>Why a passage brought no verses, with the chapters and verses this Bible has.</summary>
    private string ExplainMissingPassage(int versionId, BibleReference reference)
    {
        var chapters = _bibles.GetChapterNumbers(versionId, reference.BookNumber);
        var lastVerse = chapters.Contains(reference.Chapter)
            ? _bibles.GetPassage(versionId, reference with { VerseStart = null, VerseEnd = null })
                .Select(v => v.Verse).DefaultIfEmpty(0).Max()
            : 0;
        var name = _bibles.GetBookNames(versionId).FirstOrDefault(b => b.Number == reference.BookNumber).Name
                   ?? BookName(reference.BookNumber);
        return MissingPassage.Explain(reference, name, chapters, lastVerse);
    }

    private void ShowSermon(int id)
    {
        IsSermonTab = true;
        IsBibleTabActive = false;
        SearchText = string.Empty;
        LoadSongs();
        SelectedSong = Songs.FirstOrDefault(s => s.Id == id);
    }
}
