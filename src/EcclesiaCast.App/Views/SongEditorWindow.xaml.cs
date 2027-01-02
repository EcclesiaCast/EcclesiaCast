using System.Windows;
using System.Globalization;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.App.Views;

public partial class SongEditorWindow : Window
{
    /// <summary>An entry in the theme dropdown; null Id means "use the default theme".</summary>
    public sealed record ThemeChoice(int? Id, string Label);

    public sealed record ModeChoice(string Value, string Label);

    private readonly int _songId;
    private readonly List<SongSection> _existingSections = [];

    public SongEditorWindow(Song? existing, IReadOnlyList<SlideTheme> themes)
    {
        InitializeComponent();

        var choices = new List<ThemeChoice> { new(null, "(Tema principal)") };
        choices.AddRange(themes.Select(t => new ThemeChoice(t.Id, t.Name)));

        // The song's own theme is not among the shared ones: offered apart, so
        // saving the lyrics does not take it away. Picking another one does.
        if (existing?.ThemeId is int own && choices.All(c => c.Id != own))
            choices.Insert(1, new ThemeChoice(own, "(Tema propio de esta canción)"));
        ThemeCombo.ItemsSource = choices;
        ThemeCombo.SelectedItem = choices.FirstOrDefault(c => c.Id == existing?.ThemeId) ?? choices[0];

        var modeChoices = new List<ModeChoice>
        {
            new(string.Empty, "(Sin modo)"),
            new(SongModes.Ionian, "Jónico"),
            new(SongModes.Dorian, "Dórico"),
            new(SongModes.Mixolydian, "Mixolidio"),
            new(SongModes.Aeolian, "Eólico"),
            new(SongModes.Pentatonic, "Pentatónico"),
        };
        ModeCombo.ItemsSource = modeChoices;
        ModeCombo.SelectedItem = modeChoices.FirstOrDefault(c =>
            c.Value.Equals(SongModes.Normalize(existing?.Mode) ?? string.Empty, StringComparison.Ordinal))
            ?? modeChoices[0];

        TimeSignatureCombo.ItemsSource = new[] { "4/4", "3/4", "6/8", "12/8", "2/4" };

        if (existing is not null)
        {
            _songId = existing.Id;
            _existingSections = existing.Sections;
            Title = "Editar canción";
            TitleBox.Text = existing.Title;
            ArtistBox.Text = existing.Artist;
            CopyrightBox.Text = existing.Copyright ?? string.Empty;
            KeyBox.Text = existing.Key ?? string.Empty;
            TimeSignatureCombo.Text = existing.TimeSignature ?? string.Empty;
            BpmBox.Text = existing.Bpm?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            BeatsPerChordBox.Text = existing.BeatsPerChord?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            LyricsBox.Text = LyricsParser.ToTaggedText(existing.Sections);
        }
        else
        {
            Title = "Nueva canción";
        }

        TitleBox.Focus();
    }

    public Song? Result { get; private set; }

    /// <summary>
    /// «Coro», «Estrofa»…: writes the tag line above the paragraph the cursor
    /// is in. Done as a replacement of the selection so Ctrl+Z takes it back.
    /// </summary>
    private void Tag_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not string kind)
            return;

        var change = LyricsTags.Insert(LyricsBox.Text, LyricsBox.CaretIndex, kind);
        LyricsBox.Focus();
        LyricsBox.Select(change.Start, change.Length);
        LyricsBox.SelectedText = change.Text;
        LyricsBox.Select(change.Caret, 0);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var title = TitleBox.Text.Trim();
        if (title.Length == 0)
        {
            ErrorText.Text = "La canción necesita un título.";
            TitleBox.Focus();
            return;
        }

        var sections = LyricsParser.Parse(LyricsBox.Text);
        if (sections.Count == 0)
        {
            ErrorText.Text = "La letra está vacía.";
            LyricsBox.Focus();
            return;
        }

        var key = SongMetadata.NormalizeKey(KeyBox.Text);
        if (!string.IsNullOrWhiteSpace(KeyBox.Text) && key is null)
        {
            ErrorText.Text = "La tonalidad debe ser una nota, por ejemplo C, Am, F# o Bbm.";
            KeyBox.Focus();
            return;
        }

        var timeSignature = SongMetadata.NormalizeTimeSignature(TimeSignatureCombo.Text);
        if (!string.IsNullOrWhiteSpace(TimeSignatureCombo.Text) && timeSignature is null)
        {
            ErrorText.Text = "El compás debe tener el formato 4/4, 6/8, 3/4...";
            TimeSignatureCombo.Focus();
            return;
        }

        var bpm = SongMetadata.NormalizeBpm(BpmBox.Text);
        if (!string.IsNullOrWhiteSpace(BpmBox.Text) && bpm is null)
        {
            ErrorText.Text = "El BPM debe estar entre 20 y 300.";
            BpmBox.Focus();
            return;
        }

        var beatsPerChord = SongMetadata.NormalizeBeatsPerChord(BeatsPerChordBox.Text);
        if (!string.IsNullOrWhiteSpace(BeatsPerChordBox.Text) && beatsPerChord is null)
        {
            ErrorText.Text = "Beats por acorde debe estar entre 1 y 16.";
            BeatsPerChordBox.Focus();
            return;
        }

        // Best effort: los diseños por diapositiva sobreviven la edición de
        // la letra emparejando por posición.
        for (var i = 0; i < sections.Count && i < _existingSections.Count; i++)
            sections[i].StyleJson = _existingSections[i].StyleJson;

        Result = new Song
        {
            Id = _songId,
            Title = title,
            Artist = ArtistBox.Text.Trim(),
            Copyright = string.IsNullOrWhiteSpace(CopyrightBox.Text) ? null : CopyrightBox.Text.Trim(),
            Key = key,
            TimeSignature = timeSignature,
            Bpm = bpm,
            Mode = (ModeCombo.SelectedItem as ModeChoice)?.Value is string mode && mode.Length > 0 ? mode : null,
            BeatsPerChord = beatsPerChord,
            ThemeId = (ThemeCombo.SelectedItem as ThemeChoice)?.Id,
            Sections = sections,
        };
        DialogResult = true;
    }
}
