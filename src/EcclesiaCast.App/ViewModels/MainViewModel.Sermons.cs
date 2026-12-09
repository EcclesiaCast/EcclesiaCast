using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.App.ViewModels;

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

    public string LibraryTitle => IsSermonTab ? "SERMONES" : "CANCIONES";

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
        var name = _textPrompt.Ask("Nueva presentación o sermón", "¿Qué nombre le ponemos?")?.Trim();
        if (string.IsNullOrEmpty(name))
            return;

        // Saved before the editor opens, so closing it never loses the name.
        // The first slide is the title.
        NoteAction($"Guardar el sermón «{name}»");
        var sermon = new Song { Title = name, IsSermon = true };
        sermon.Sections = [SermonSlides.Create(SermonFormat.Title, ResolveSongTheme(sermon).TextColor, name)];
        var saved = _songs.Save(sermon);

        ShowSermon(saved.Id);
        EditSongDesign(null);
    }

    [RelayCommand]
    private void RenameSermon(Song? song)
    {
        if (song is null || _songs.Get(song.Id) is not { } stored)
            return;

        var name = _textPrompt.Ask("Cambiar el nombre", "Nombre:", stored.Title)?.Trim();
        if (string.IsNullOrEmpty(name) || name == stored.Title)
            return;

        stored.Title = name;
        NoteAction($"Guardar el sermón «{name}»");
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

        var theme = ResolveSongTheme(song);
        var before = SongSnapshot.Of(song);
        var previous = song.Sections.ToList();
        var at = SectionOf(after) is { } section
            ? song.Sections.FindIndex(s => s.Id == section.Id) + 1
            : song.Sections.Count;
        at = Math.Clamp(at, 0, song.Sections.Count);
        song.Sections.Insert(at, SermonSlides.Create(format, theme.TextColor, design: DesignOf(song)));

        if (!_songDesigner.Edit(song, theme, at))
        {
            song.Sections = previous;
            return;
        }

        RememberSongChange(before, "agregar una diapositiva nueva");
        NoteAction($"Guardar el sermón «{song.Title}»");
        var saved = _songs.Save(song);
        ReloadSongKeepingPlace(saved.Id);
        StatusText = "Sermón guardado.";
    }

    /// <summary>The design the open sermon is wearing, so the slides added to it match.</summary>
    private SermonDesign? DesignOf(Song song) => SermonDesign.Of(ResolveSongTheme(song));

    /// <summary>
    /// One point of a slide as a slide of its own, a title, right after it. The
    /// point stays where it was: the operator takes it out of the list if
    /// it should not be repeated.
    /// </summary>
    public void SeparatePointAsTitle(SlideItemViewModel slide, string point)
    {
        if (SelectedSong is not { IsSermon: true } song)
            return;

        var theme = ResolveSongTheme(song);
        InsertSermonSlides(song, slide, [SermonSlides.PointAsTitle(point, theme.TextColor, DesignOf(song))],
            "separar un punto como título");
        StatusText = $"«{point}» quedó como diapositiva de título.";
    }

    /// <summary>
    /// Asks for a passage («Juan 2:3-7») and how many verses go on each slide,
    /// and adds the slides after <paramref name="after"/> (or at the end).
    /// </summary>
    public void AddVersesFromBible(SlideItemViewModel? after)
    {
        if (SelectedSong is not { IsSermon: true } song)
            return;
        if (PrimaryVersion is null)
        {
            StatusText = "No hay una Biblia instalada.";
            return;
        }

        var asked = _textPrompt.AskTwo("Versículos de la Biblia", "Pasaje (por ejemplo Juan 2:3-7 o Salmo 23):", string.Empty,
            "Versículos por diapositiva (1 = una por versículo, 2 = de a dos…):", "1");
        if (asked is not { } answer || string.IsNullOrWhiteSpace(answer.First))
            return;

        if (ParseReference(answer.First) is not { } reference)
        {
            StatusText = "No entendí ese pasaje. Escribilo como «Juan 2:3-7».";
            return;
        }

        var verses = BibleTextCleaner.WithoutHiddenTitles(_bibles.GetPassage(PrimaryVersion.Id, reference), ShowSelahAndTitles);
        if (verses.Count == 0)
        {
            StatusText = "No se encontraron versículos para ese pasaje.";
            return;
        }

        var perSlide = int.TryParse(answer.Second.Trim(), out var n) ? n : 1;
        var theme = ResolveSongTheme(song);
        var slides = SermonSlides.FromVerses(verses, perSlide, theme.TextColor, DesignOf(song));
        InsertSermonSlides(song, after, slides, "agregar versículos de la Biblia");
        StatusText = slides.Count == 1
            ? "Se agregó 1 diapositiva con el versículo."
            : $"Se agregaron {slides.Count} diapositivas con los versículos.";
    }

    /// <summary>Puts ready-made slides after one (or at the end) and saves the sermon.</summary>
    private void InsertSermonSlides(Song song, SlideItemViewModel? after, IReadOnlyList<SongSection> added, string what)
    {
        var before = SongSnapshot.Of(song);
        var at = SectionOf(after) is { } section
            ? song.Sections.FindIndex(s => s.Id == section.Id) + 1
            : song.Sections.Count;
        song.Sections.InsertRange(Math.Clamp(at, 0, song.Sections.Count), added);

        RememberSongChange(before, what);
        NoteAction($"Guardar el sermón «{song.Title}»");
        var saved = _songs.Save(song);
        ReloadSongKeepingPlace(saved.Id);
    }

    /// <summary>Right click on a sermon → «Diseño del sermón…»: one of the ready-made looks.</summary>
    [RelayCommand]
    private void DesignSermonFor(Song? song)
    {
        if (song is null || _songs.Get(song.Id) is not { IsSermon: true } stored)
            return;

        var names = SermonDesigns.All.Select(d => d.Name).ToList();
        var message = "Cambia los colores y la letra del sermón, y dónde van los títulos. "
                      + "Lo que escribiste no se toca.\n\n"
                      + string.Join('\n', SermonDesigns.All.Select(d => $"• {d.Name}: {d.Description}"));
        var picked = _textPrompt.Choose("Diseño del sermón", message, names);
        if (picked < 0)
            return;

        var design = SermonDesigns.All[picked];
        NoteAction($"Cambiar el diseño del sermón «{stored.Title}»");
        new SongThemes(_themes, _songs).SaveOwn(stored, design.ApplyTo(ResolveSongTheme(stored)));

        foreach (var section in stored.Sections)
            section.SetOverride(SermonSlides.Recolor(section.GetOverride(), design));

        var saved = _songs.Save(stored);
        ShowSermon(saved.Id);
        StatusText = $"«{stored.Title}» tiene ahora el diseño «{design.Name}».";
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
