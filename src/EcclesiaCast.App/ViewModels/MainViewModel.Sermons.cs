using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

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
        song.Sections.Insert(at, SermonSlides.Create(format, theme.TextColor));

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

    /// <summary>One point of a slide as a name plate, with the sermon's name under it.</summary>
    public void ShowPointAsPlate(string point)
    {
        if (SelectedSong is not { IsSermon: true } song)
            return;

        if (NamePlate.Clean(point, song.Title, null, false, NamePlateStyleName) is { } plate)
            PutNamePlate(plate);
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
