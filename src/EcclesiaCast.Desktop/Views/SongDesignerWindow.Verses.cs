using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>A line of the «Versículos» list as it is drawn: a passage, or one of its slides, indented.</summary>
public sealed class VerseItem(VerseRow row)
{
    public VerseRow Row { get; } = row;

    public string Text => Row.Text;

    public Thickness Indent => Row.IsPassage ? new Thickness(0, 4, 0, 1) : new Thickness(14, 0, 0, 0);

    public FontWeight Weight => Row.IsPassage ? FontWeight.SemiBold : FontWeight.Normal;

    public IBrush Brush => Row.IsPassage ? Brushes.White : new SolidColorBrush(Color.FromRgb(0xB9, 0xC6, 0xDE));
}

/// <summary>
/// The sermon editor's «Versículos» (WPF's SongDesignerWindow.Verses.cs): the
/// Bible passages of the sermon and their slides, to see them, take them out,
/// add another passage, edit or extend one and switch between the sermon's
/// look and the Bible's. What each does is in <see cref="SongDesignerViewModel"/>.
/// </summary>
public sealed partial class SongDesignerWindow
{
    private bool _listingVerses;

    /// <summary>The slide list is following a line chosen in «Versículos».</summary>
    private bool _followingVerses;

    /// <summary>Sets up the tab. Sermons only.</summary>
    private void SetUpVerses()
    {
        if (!_vm.IsSermon)
            return;

        AddPassageButton.IsEnabled = _vm.HasBible;
        if (!_vm.HasBible)
            ToolTip.SetTip(AddPassageButton, Textos.DisenoCancion_Versiculos_SinBiblia);

        VersesList.SelectionChanged += (_, _) => VersesList_SelectionChanged();
        VersesList.DoubleTapped += (_, _) => VersesList_DoubleTapped();
        ListVerses();
    }

    private VerseRow? ChosenRow => (VersesList.SelectedItem as VerseItem)?.Row;

    /// <summary>Fills the list again, keeping the line that was chosen when it is still there.</summary>
    private void ListVerses(string? keepKey = null, int keepSlide = -1)
    {
        if (!_vm.IsSermon)
            return;

        var list = _vm.ListVerses(Selected, ChosenRow, keepKey, keepSlide);
        var items = list.Rows.Select(r => new VerseItem(r)).ToList();

        _listingVerses = true;
        VersesList.ItemsSource = items;
        VersesList.SelectedIndex = list.Chosen is null ? -1 : list.Rows.ToList().IndexOf(list.Chosen);
        _listingVerses = false;

        UpdateVerseButtons();
    }

    private void UpdateVerseButtons()
    {
        var buttons = _vm.ButtonsFor(ChosenRow);
        RemoveVersesButton.IsEnabled = buttons.Remove;
        ChangePassageButton.IsEnabled = buttons.Change;
        OneBeforeButton.IsEnabled = buttons.OneBefore;
        OneAfterButton.IsEnabled = buttons.OneAfter;
        SermonLookRadio.IsEnabled = buttons.SermonLook;
        BibleLookRadio.IsEnabled = buttons.BibleLook;

        _listingVerses = true;
        SermonLookRadio.IsChecked = buttons.Ticked == VerseLook.Sermon;
        BibleLookRadio.IsChecked = buttons.Ticked == VerseLook.Bible;
        _listingVerses = false;
    }

    /// <summary>
    /// The «Versículos» tab is there only on a verse slide: one with its
    /// passage, or one of the format «Versículo» still waiting for it. Leaving
    /// one for another kind goes back to «Texto». On a verse, the list goes to
    /// that slide.
    /// </summary>
    private void ShowVersesTabFor(int index)
    {
        if (!_vm.IsSermon)
            return;

        var verse = _vm.ShowsVersesTab(index);
        if (!verse && VersesSectionPill.IsChecked == true)
            TextSectionPill.IsChecked = true;
        VersesSectionPill.IsVisible = verse;

        if (verse && !_listingVerses && !_followingVerses)
        {
            var (passage, slide) = _vm.VerseSlideKey(index);
            ListVerses(passage, slide);
        }
    }

    private void VersesList_SelectionChanged()
    {
        if (_listingVerses)
            return;

        UpdateVerseButtons();
        if (ChosenRow is { Slide: >= 0 } row && row.Slide < _thumbs.Count)
        {
            // The line chosen here stays chosen (a passage stays the passage).
            _followingVerses = true;
            try
            {
                SlidesList.SelectedIndex = row.Slide;
            }
            finally
            {
                _followingVerses = false;
            }

            SlidesList.ScrollIntoView(row.Slide);
        }
    }

    // ── Agregar, sacar, extender ─────────────────────────────────

    private void AddPassage_Click(object? sender, RoutedEventArgs e) => AskForPassage();

    /// <summary>
    /// «➕ Agregar pasaje…», and «Versículos de la Biblia…» of «➕ Nueva
    /// diapositiva»: asks for the passage and puts its slides after the chosen
    /// one (in its place, on a «Versículo» still without its passage). False
    /// when nothing was added.
    /// </summary>
    internal bool AskForPassage()
    {
        if (!_vm.HasBible)
            return false;
        if (_editing)
            CommitEdit();

        var change = _vm.AddPassage(Selected);
        Show(change);
        return change is not null;
    }

    /// <summary>The list of slides drawn again after a change, with the slide chosen and the passage kept chosen in its list.</summary>
    private void Show(ListChange? change)
    {
        if (change is null)
            return;

        ReloadList(change.Selected);
        ListVerses(change.PassageKey, change.PassageSlide);
    }

    /// <summary>The thumbnails made again from the view model, with <paramref name="selected"/> chosen and its panel loaded.</summary>
    private void ReloadList(int selected)
    {
        _rebuilding = true;
        _thumbs.Clear();
        for (var i = 0; i < _vm.SlideCount; i++)
            _thumbs.Add(new SongDesignerThumb(_vm.SlideLabel(i), _vm.BuildSlide(i)));
        SlidesList.SelectedIndex = _thumbs.Count == 0 ? -1 : Math.Clamp(selected, 0, _thumbs.Count - 1);
        _rebuilding = false;

        if (Selected >= 0)
        {
            SlidesList.ScrollIntoView(Selected);
            SlideChanged();
            return;
        }

        Preview.Slide = null;
        GhostLayer.Children.Clear();
    }

    private void RemoveVerses_Click(object? sender, RoutedEventArgs e)
    {
        if (ChosenRow is not { Key.Length: > 0 } row)
            return;
        if (_editing)
            CommitEdit();

        Show(_vm.RemoveVerses(Selected, row));
    }

    private void ChangePassage_Click(object? sender, RoutedEventArgs e) => EditPassage();

    private void VersesList_DoubleTapped()
    {
        if (ChosenRow is { IsPassage: true, Key.Length: > 0 })
            EditPassage();
    }

    internal void EditPassage()
    {
        if (!_vm.HasBible || _vm.PassageOf(ChosenRow) is null)
            return;
        if (_editing)
            CommitEdit();

        Show(_vm.EditPassage(Selected, ChosenRow));
    }

    private void OneBefore_Click(object? sender, RoutedEventArgs e) => Widen(after: false);

    private void OneAfter_Click(object? sender, RoutedEventArgs e) => Widen(after: true);

    private void Widen(bool after)
    {
        if (!_vm.HasBible || _vm.PassageOf(ChosenRow) is null)
            return;
        if (_editing)
            CommitEdit();

        Show(_vm.Widen(Selected, ChosenRow, after));
    }

    // ── Formato del pasaje ───────────────────────────────────────

    private void VerseLook_Checked(object? sender, RoutedEventArgs e)
    {
        if (_listingVerses || sender is not RadioButton { IsChecked: true } || ChosenRow is not { } row)
            return;

        var look = BibleLookRadio.IsChecked == true ? VerseLook.Bible : VerseLook.Sermon;
        if (_editing)
            CommitEdit();

        if (_vm.RelookPassage(row, look))
            RedrawAll();
        ListVerses(row.Key);
    }
}
