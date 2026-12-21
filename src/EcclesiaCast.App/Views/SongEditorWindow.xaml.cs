using System.Windows;
using System.Windows.Input;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.App.Views;

public partial class SongEditorWindow : Window
{
    /// <summary>An entry in the theme dropdown; null Id means "use the default theme".</summary>
    public sealed record ThemeChoice(int? Id, string Label);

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

        if (existing is not null)
        {
            _songId = existing.Id;
            _existingSections = existing.Sections;
            Title = "Editar canción";
            TitleBox.Text = existing.Title;
            ArtistBox.Text = existing.Artist;
            CopyrightBox.Text = existing.Copyright ?? string.Empty;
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

    /// <summary>
    /// «Destacar» (or Ctrl+B): puts the selected words between asterisks, so
    /// they are projected in the theme's second typeface, or takes them out.
    /// Only the changed stretch is replaced, so Ctrl+Z takes it back.
    /// </summary>
    private void Emphasis_Click(object sender, RoutedEventArgs e) => ToggleEmphasis();

    private void LyricsBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.B && Keyboard.Modifiers == ModifierKeys.Control)
        {
            ToggleEmphasis();
            e.Handled = true;
        }
    }

    private void ToggleEmphasis()
    {
        var before = LyricsBox.Text;
        var (after, start, length) = LyricEmphasis.Toggle(before, LyricsBox.SelectionStart, LyricsBox.SelectionLength);
        LyricsBox.Focus();
        if (after == before)
            return;

        var head = 0;
        while (head < before.Length && head < after.Length && before[head] == after[head])
            head++;
        var tail = 0;
        while (tail < before.Length - head && tail < after.Length - head
               && before[before.Length - 1 - tail] == after[after.Length - 1 - tail])
            tail++;

        LyricsBox.Select(head, before.Length - head - tail);
        LyricsBox.SelectedText = after.Substring(head, after.Length - head - tail);
        LyricsBox.Select(start, length);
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
            ThemeId = (ThemeCombo.SelectedItem as ThemeChoice)?.Id,
            Sections = sections,
        };
        DialogResult = true;
    }
}
