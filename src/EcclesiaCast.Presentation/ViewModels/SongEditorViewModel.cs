using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>An entry in the theme list of the song editor; a null Id means "use the default theme".</summary>
public sealed record SongThemeChoice(int? Id, string Label);

/// <summary>The boxes of the song editor that can be missing something.</summary>
public enum SongEditorField { Title, Lyrics }

/// <summary>
/// What the song editor decides: what its boxes and its theme list start
/// with, what is missing when it cannot be saved and the song it makes. The
/// text of the boxes belongs to the operator while they edit, so the window
/// hands it over to <see cref="TrySave"/>.
/// </summary>
public sealed partial class SongEditorViewModel : ObservableObject
{
    private readonly int _songId;
    private readonly List<SongSection> _existingSections = [];

    public SongEditorViewModel(Song? existing, IReadOnlyList<SlideTheme> themes)
    {
        var choices = new List<SongThemeChoice> { new(null, Textos.Canciones_Editor_TemaPrincipal) };
        choices.AddRange(themes.Select(t => new SongThemeChoice(t.Id, FactoryNames.Name(FactoryKind.Theme, t.Name))));

        // The song's own theme is not among the shared ones: offered apart, so
        // saving the lyrics does not take it away. Picking another one does.
        if (existing?.ThemeId is int own && choices.All(c => c.Id != own))
            choices.Insert(1, new SongThemeChoice(own, Textos.Canciones_Editor_TemaPropio));

        Themes = choices;
        SelectedTheme = choices.FirstOrDefault(c => c.Id == existing?.ThemeId) ?? choices[0];

        if (existing is not null)
        {
            _songId = existing.Id;
            _existingSections = existing.Sections;
            WindowTitle = Textos.Canciones_Editor_TituloEditar;
            InitialTitle = existing.Title;
            InitialArtist = existing.Artist;
            InitialCopyright = existing.Copyright ?? string.Empty;
            InitialLyrics = LyricsParser.ToTaggedText(existing.Sections);
        }
        else
        {
            WindowTitle = Textos.Canciones_Editor_TituloNueva;
        }
    }

    public string WindowTitle { get; }

    public string InitialTitle { get; } = string.Empty;

    public string InitialArtist { get; } = string.Empty;

    public string InitialCopyright { get; } = string.Empty;

    public string InitialLyrics { get; } = string.Empty;

    public IReadOnlyList<SongThemeChoice> Themes { get; }

    [ObservableProperty]
    private SongThemeChoice? _selectedTheme;

    /// <summary>Why the last <see cref="TrySave"/> did not save; empty before.</summary>
    [ObservableProperty]
    private string _error = string.Empty;

    /// <summary>The song as saved; null until <see cref="TrySave"/> accepts.</summary>
    public Song? Result { get; private set; }

    /// <summary>
    /// Makes the song with what the boxes hold. Returns null when it did
    /// (the song is in <see cref="Result"/>); otherwise the box that is
    /// missing something, for the window to put the cursor there, and
    /// <see cref="Error"/> says what.
    /// </summary>
    public SongEditorField? TrySave(string? titleText, string? artist, string? copyright, string? lyrics)
    {
        var title = (titleText ?? string.Empty).Trim();
        if (title.Length == 0)
        {
            Error = Textos.Canciones_Editor_FaltaTitulo;
            return SongEditorField.Title;
        }

        // The design of each slide follows its words, and the slides with only
        // a picture, which the lyrics do not show, stay in their place. A song
        // that is only pictures has no lyrics to ask for.
        var sections = SongDesigns.Keep(_existingSections, LyricsParser.Parse(lyrics ?? string.Empty));
        if (sections.TrueForAll(s => string.IsNullOrWhiteSpace(s.Text))
            && (sections.Count == 0 || _existingSections.Exists(s => !string.IsNullOrWhiteSpace(s.Text))))
        {
            Error = Textos.Canciones_Editor_LetraVacia;
            return SongEditorField.Lyrics;
        }

        Result = new Song
        {
            Id = _songId,
            Title = title,
            Artist = (artist ?? string.Empty).Trim(),
            Copyright = string.IsNullOrWhiteSpace(copyright) ? null : copyright.Trim(),
            ThemeId = SelectedTheme?.Id,
            Sections = sections,
        };
        return null;
    }
}
