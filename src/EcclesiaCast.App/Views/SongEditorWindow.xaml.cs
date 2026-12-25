using System.Windows;
using System.Windows.Input;
using EcclesiaCast.Core.Presentation;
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
    /// «Destacar» (Ctrl+B): the chosen words go between asterisks, which
    /// project them in the theme's second letter; pressed again, they come
    /// out. Only the part that changes is replaced, so Ctrl+Z takes it back.
    /// </summary>
    private void Emphasis_Click(object sender, RoutedEventArgs e) => ToggleEmphasis();

    private void Lyrics_PreviewKeyDown(object sender, KeyEventArgs e)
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
        var (after, start, length) = EmphasisText.ToggleGroups(before, LyricsBox.SelectionStart, LyricsBox.SelectionLength);
        LyricsBox.Focus();
        if (after == before)
            return;

        var same = 0;
        while (same < before.Length && same < after.Length && before[same] == after[same])
            same++;
        var tail = 0;
        while (tail < before.Length - same && tail < after.Length - same
               && before[before.Length - 1 - tail] == after[after.Length - 1 - tail])
            tail++;

        LyricsBox.Select(same, before.Length - same - tail);
        LyricsBox.SelectedText = after.Substring(same, after.Length - same - tail);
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

        // Los diseños por diapositiva siguen a sus palabras, y las que sólo
        // tienen imagen (la letra no las muestra) quedan en su lugar. Una
        // canción sólo de imágenes no tiene letra que pedir.
        var sections = SongDesigns.Keep(_existingSections, LyricsParser.Parse(LyricsBox.Text));
        if (sections.TrueForAll(s => string.IsNullOrWhiteSpace(s.Text))
            && (sections.Count == 0 || _existingSections.Exists(s => !string.IsNullOrWhiteSpace(s.Text))))
        {
            ErrorText.Text = "La letra está vacía.";
            LyricsBox.Focus();
            return;
        }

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
