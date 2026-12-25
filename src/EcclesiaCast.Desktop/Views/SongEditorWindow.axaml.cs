using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The song editor. What it starts with, what is missing when it cannot be
/// saved and the song it makes are in <see cref="SongEditorViewModel"/>; this
/// window places the texts in the boxes and moves the cursor.
/// </summary>
public sealed partial class SongEditorWindow : Window
{
    private readonly SongEditorViewModel _viewModel;

    public SongEditorWindow(Song? existing, IReadOnlyList<SlideTheme> themes)
    {
        InitializeComponent();
        ScreenFit.Open(this);
        _viewModel = new SongEditorViewModel(existing, themes) { FollowsTheWords = true };
        DataContext = _viewModel;

        Title = _viewModel.WindowTitle;
        TitleBox.Text = _viewModel.InitialTitle;
        ArtistBox.Text = _viewModel.InitialArtist;
        CopyrightBox.Text = _viewModel.InitialCopyright;
        LyricsBox.Text = _viewModel.InitialLyrics;

        // Before the box, which would otherwise take the keys for itself.
        LyricsBox.AddHandler(KeyDownEvent, Lyrics_KeyDown, RoutingStrategies.Tunnel);

        Opened += (_, _) => TitleBox.Focus();
    }

    /// <summary>The song as saved; null when the operator cancelled.</summary>
    public Song? Result => _viewModel.Result;

    /// <summary>
    /// «Coro», «Estrofa»…: writes the tag line above the paragraph the cursor
    /// is in. Done as a replacement of the selection so Ctrl+Z (⌘Z) takes it back.
    /// </summary>
    private void Tag_Click(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.Tag is not string kind)
            return;

        var change = LyricsTags.Insert(LyricsBox.Text ?? string.Empty, LyricsBox.CaretIndex, kind);
        LyricsBox.Focus();
        LyricsBox.SelectionStart = change.Start;
        LyricsBox.SelectionEnd = change.Start + change.Length;
        LyricsBox.SelectedText = change.Text;
        LyricsBox.CaretIndex = change.Caret;
        LyricsBox.SelectionStart = change.Caret;
        LyricsBox.SelectionEnd = change.Caret;
    }

    /// <summary>
    /// «Destacar» (Ctrl+B, ⌘B on a Mac): the chosen words go between asterisks,
    /// which project them in the theme's second letter; pressed again, they
    /// come out.
    /// </summary>
    private void Emphasis_Click(object? sender, RoutedEventArgs e) => ToggleEmphasis();

    private void Lyrics_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.B && e.KeyModifiers == CommandKey.Modifiers)
        {
            ToggleEmphasis();
            e.Handled = true;
        }
    }

    /// <summary>Only the part that changes is replaced, so Ctrl+Z takes it back.</summary>
    private void ToggleEmphasis()
    {
        var before = LyricsBox.Text ?? string.Empty;
        var from = Math.Min(LyricsBox.SelectionStart, LyricsBox.SelectionEnd);
        var chosen = Math.Abs(LyricsBox.SelectionEnd - LyricsBox.SelectionStart);
        var (after, start, length) = EmphasisText.ToggleGroups(before, chosen == 0 ? LyricsBox.CaretIndex : from, chosen);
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

        LyricsBox.SelectionStart = same;
        LyricsBox.SelectionEnd = before.Length - tail;
        LyricsBox.SelectedText = after.Substring(same, after.Length - same - tail);
        LyricsBox.CaretIndex = start + length;
        LyricsBox.SelectionStart = start;
        LyricsBox.SelectionEnd = start + length;
    }

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        var missing = _viewModel.TrySave(TitleBox.Text, ArtistBox.Text, CopyrightBox.Text, LyricsBox.Text);
        if (missing is { } field)
            (field == SongEditorField.Title ? TitleBox : LyricsBox).Focus();
        else
            Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();
}
