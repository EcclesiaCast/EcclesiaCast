using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using EcclesiaCast.App.Services;

namespace EcclesiaCast.App;

/// <summary>
/// Where each part of the operator window sits, and which parts are folded
/// away. Every church sets up its desk differently, so the big blocks can
/// trade places (Ver menu) and the library and the playlist fold down to
/// their title (the media bar and the text tools too, and the library and the
/// playlist can shrink together to a rail of icons); all of it is remembered
/// for the next service. The blocks move
/// between fixed slots instead of floating free: floating windows get lost
/// behind the projector mid-service, and the usual docking library (MS-PL)
/// can't be combined with the GPL.
/// </summary>
public partial class MainWindow
{
    private const string MirroredKey = "layout.mirrored";
    private const string PlaylistTopKey = "layout.playlist.top";
    private const string MediaTopKey = "layout.media.top";
    private const string LiveBottomKey = "layout.live.bottom";
    private const string OutputSplitKey = "layout.output.split";
    private const string LibraryCollapsedKey = "layout.library.collapsed";
    private const string PlaylistCollapsedKey = "layout.playlist.collapsed";
    private const string MediaCollapsedKey = "layout.media.collapsed";
    private const string ToolsCollapsedKey = "layout.tools.collapsed";
    private const string LeftRailKey = "layout.left.rail";
    private const string AudioListCollapsedKey = "layout.audiolist.collapsed";
    private const string TopBarCompactKey = "layout.topbar.compact";
    private const string PlaylistKeepOpenKey = "layout.playlist.keepopen";

    private const double LibraryMinWidth = 200;
    private const double RightMinWidth = 260;
    private const double PlaylistMinHeight = 120;
    private const double MediaMinHeight = 86;
    private const double ToolsMinHeight = 130;

    /// <summary>Wide enough for the 36 px buttons of the rail plus its border.</summary>
    private const double RailWidth = 44;

    /// <summary>Library and playlist on the right, live and preview on the left.</summary>
    private bool _mirrored;

    /// <summary>Playlist above the song and Bible library instead of below it.</summary>
    private bool _playlistOnTop;

    /// <summary>Media bar above the slide grid instead of below it.</summary>
    private bool _mediaOnTop;

    /// <summary>Preview above Live instead of below it.</summary>
    private bool _liveAtBottom;

    /// <summary>
    /// LIVE and PREVIEW as two boxes. Off (the default) they, and the stage
    /// view, are the tabs of a single box: the right column is narrow, and one
    /// box leaves the rest of it to the text panels under it.
    /// </summary>
    private bool _outputSplit;

    // The sections that fold down: see Folds.
    private bool _libraryCollapsed;
    private bool _playlistCollapsed;

    /// <summary>Only the header (title and buttons) of the media bar is left.</summary>
    private bool _mediaCollapsed;

    /// <summary>The text tools (quick text, footer notice...) as a strip of icons.</summary>
    private bool _toolsCollapsed;

    /// <summary>Library and playlist shrunk to a narrow column of icons.</summary>
    private bool _leftRail;

    /// <summary>The Music tab without its list of audios: only the players are left.</summary>
    private bool _audioListCollapsed;

    /// <summary>The top bar as a thin strip: the same buttons, smaller.</summary>
    private bool _topBarCompact;

    // Sizes of the blocks themselves, whichever slot they sit in.
    private double _libraryWidth = 270;
    private double _rightWidth = 320;

    /// <summary>
    /// The library's width while the Bible shows its grid: the coloured tiles
    /// want more room than the lists, and widening the column for them must
    /// not leave the songs (or the Bible as a list) that wide too.
    /// </summary>
    private double _bibleGridWidth = DefaultBibleGridWidth;

    /// <summary>Six book tiles a row, with the scroll bar.</summary>
    private const double DefaultBibleGridWidth = 420;

    /// <summary>Which of the two widths the library column holds right now.</summary>
    private bool _libraryShowsGrid;

    /// <summary>
    /// The library is showing the Bible as a grid, or the Bible in its own
    /// section (tanda 10): both want the wide column, not the songs' one.
    /// </summary>
    private bool LibraryWantsGrid =>
        DataContext is ViewModels.MainViewModel { IsBibleTabActive: true } vm
        && (vm.IsBibleGridView || vm.IsBibleSection);

    /// <summary>
    /// Switches the library column to the width of what it shows now: the
    /// width dragged so far is kept for the view being left.
    /// </summary>
    private void SyncLibraryWidth()
    {
        if (LibraryWantsGrid == _libraryShowsGrid)
            return;

        CaptureSizes();
        _libraryShowsGrid = LibraryWantsGrid;
        FoldPlaylistForGrid();
        ApplyLayout();
        SaveLayoutOptions();
    }

    /// <summary>
    /// True while the playlist is folded only because the Bible grid needed
    /// its height: leaving the grid opens it again. The operator folding or
    /// opening it by hand in the meantime takes that over.
    /// </summary>
    private bool _playlistFoldedByGrid;

    /// <summary>The operator opened it again with the grid up: it is never folded by itself after that.</summary>
    private bool _playlistKeepOpen;

    /// <summary>
    /// The grid wants all the height it can get: entering it folds an open
    /// playlist, and leaving it opens the playlist the grid had folded.
    /// </summary>
    private void FoldPlaylistForGrid()
    {
        if (_libraryShowsGrid)
        {
            if (!_playlistCollapsed && !_playlistKeepOpen)
            {
                _playlistCollapsed = true;
                _playlistFoldedByGrid = true;
            }
        }
        else if (_playlistFoldedByGrid)
        {
            _playlistCollapsed = false;
            _playlistFoldedByGrid = false;
        }
    }

    /// <summary>The playlist as the operator left it, without the fold the grid put on it.</summary>
    private bool PlaylistCollapsedByOperator => _playlistCollapsed && !_playlistFoldedByGrid;

    /// <summary>The width the library has for what it shows: the list or the Bible grid.</summary>
    private double LibraryWidth
    {
        get => _libraryShowsGrid ? _bibleGridWidth : _libraryWidth;
        set
        {
            if (_libraryShowsGrid)
                _bibleGridWidth = value;
            else
                _libraryWidth = value;
        }
    }
    private double _playlistHeight = 240;
    private double _mediaHeight = 170;

    /// <summary>
    /// One section that can fold away: the setting that remembers it, how to
    /// read and write its flag, and the Ver menu entry that mirrors it.
    /// Restoring, saving, ticking the menu and resetting all walk this list, so
    /// a new foldable section is one line here and its look in ApplyLayout.
    /// </summary>
    private sealed record Fold(string Key, Func<bool> Get, Action<bool> Set, Func<MenuItem> Item);

    private IReadOnlyList<Fold>? _folds;

    private IReadOnlyList<Fold> Folds => _folds ??=
    [
        new(LibraryCollapsedKey, () => _libraryCollapsed, v => _libraryCollapsed = v, () => LibraryCollapsedItem),
        new(PlaylistCollapsedKey, () => _playlistCollapsed, v => _playlistCollapsed = v, () => PlaylistCollapsedItem),
        new(MediaCollapsedKey, () => _mediaCollapsed, v => _mediaCollapsed = v, () => MediaCollapsedItem),
        new(ToolsCollapsedKey, () => _toolsCollapsed, v => _toolsCollapsed = v, () => ToolsCollapsedItem),
        new(LeftRailKey, () => _leftRail, v => _leftRail = v, () => LeftRailItem),
        new(AudioListCollapsedKey, () => _audioListCollapsed, v => _audioListCollapsed = v, () => AudioListCollapsedItem),
        new(TopBarCompactKey, () => _topBarCompact, v => _topBarCompact = v, () => TopBarCompactItem),
    ];

    /// <summary>The tabs of the text tools and the icon each one shrinks to.</summary>
    private IEnumerable<(RadioButton Tab, string Icon)> ToolTabIcons =>
    [
        (TabQuick, "✍"),
        (TabOverlay, "📢"),
        (TabPlates, "👤"),
        (TabHighlight, "🖍"),
        (TabNotes, "📝"),
        (TabMusic, "🎵"),
        (TabTimes, "⏱"),
        (TabCountdown, "⏳"),
    ];

    /// <summary>The countdown tab shows what was chosen last time, here or in its window.</summary>
    private void TabCountdown_Checked(object sender, RoutedEventArgs e) =>
        (DataContext as ViewModels.MainViewModel)?.LoadCountdownPanel();

    private Fold FoldOf(string key) => Folds.First(f => f.Key == key);

    private void ToggleFold(string key)
    {
        var fold = FoldOf(key);
        ChangeLayout(() =>
        {
            fold.Set(!fold.Get());
            // Folded or opened by hand: from now on it stays as the operator left it.
            if (key == PlaylistCollapsedKey)
                PlaylistChosenByHand();
        });
    }

    private void PlaylistChosenByHand()
    {
        _playlistFoldedByGrid = false;
        if (_libraryShowsGrid && !_playlistCollapsed)
            _playlistKeepOpen = true;
    }

    private void RestoreLayoutOptions()
    {
        _mirrored = _settings?.Get(MirroredKey) == "1";
        _playlistOnTop = _settings?.Get(PlaylistTopKey) == "1";
        _mediaOnTop = _settings?.Get(MediaTopKey) == "1";
        _liveAtBottom = _settings?.Get(LiveBottomKey) == "1";
        _outputSplit = _settings?.Get(OutputSplitKey) == "1";
        foreach (var fold in Folds)
            fold.Set(_settings?.Get(fold.Key) == "1");
        _libraryShowsGrid = LibraryWantsGrid;
        _playlistFoldedByGrid = false;
        _playlistKeepOpen = _settings?.Get(PlaylistKeepOpenKey) == "1";
        FoldPlaylistForGrid();
        ApplyLayout();
    }

    private void SaveLayoutOptions()
    {
        if (_settings is null)
            return;

        _settings.Set(MirroredKey, _mirrored ? "1" : "0");
        _settings.Set(PlaylistTopKey, _playlistOnTop ? "1" : "0");
        _settings.Set(MediaTopKey, _mediaOnTop ? "1" : "0");
        _settings.Set(LiveBottomKey, _liveAtBottom ? "1" : "0");
        _settings.Set(OutputSplitKey, _outputSplit ? "1" : "0");
        _settings.Set(PlaylistKeepOpenKey, _playlistKeepOpen ? "1" : "0");
        foreach (var fold in Folds)
        {
            // The grid's own fold is not saved: the next session opens the
            // playlist again when it leaves the grid.
            var folded = fold.Key == PlaylistCollapsedKey ? PlaylistCollapsedByOperator : fold.Get();
            _settings.Set(fold.Key, folded ? "1" : "0");
        }
    }

    /// <summary>
    /// Reads the sizes the operator dragged the splitters to back into the
    /// blocks, before the blocks move to other slots.
    /// </summary>
    private void CaptureSizes()
    {
        var columns = MainArea.ColumnDefinitions;

        // A folded block is as big as its header (or its rail): that is not
        // the size the operator chose, so it must not overwrite it.
        if (!_leftRail)
            LibraryWidth = columns[_mirrored ? 4 : 0].ActualWidth is > 0 and var lw ? lw : LibraryWidth;
        _rightWidth = columns[_mirrored ? 0 : 4].ActualWidth is > 0 and var rw ? rw : _rightWidth;

        var mediaRow = MainArea.RowDefinitions[_mediaOnTop ? 0 : 2];
        if (!_mediaCollapsed && mediaRow.ActualHeight > 0)
            _mediaHeight = mediaRow.ActualHeight;

        // The playlist only has a size of its own while it is open and
        // sharing the column with an open library.
        if (!_leftRail && !_playlistCollapsed && !_libraryCollapsed)
        {
            var playlistRow = LeftPanel.RowDefinitions[_playlistOnTop ? 0 : 2];
            if (playlistRow.ActualHeight > 0)
                _playlistHeight = playlistRow.ActualHeight;
        }

        CaptureOutputHeights();
    }

    private void ApplyLayout()
    {
        // ── Columns: library block | slides | live block ──
        var leftColumn = _mirrored ? 4 : 0;
        var rightColumn = _mirrored ? 0 : 4;
        var columns = MainArea.ColumnDefinitions;
        columns[leftColumn].Width = new GridLength(_leftRail ? RailWidth : LibraryWidth);
        columns[leftColumn].MinWidth = _leftRail ? RailWidth : LibraryMinWidth;
        columns[rightColumn].Width = new GridLength(_rightWidth);
        columns[rightColumn].MinWidth = RightMinWidth;

        Grid.SetColumn(LeftPanel, leftColumn);
        Grid.SetColumn(LeftRail, leftColumn);
        Grid.SetColumn(RightPanel, rightColumn);

        // ── Rows: slides and media; the live block runs the full height ──
        var contentRow = _mediaOnTop ? 2 : 0;
        var mediaRow = _mediaOnTop ? 0 : 2;
        var rows = MainArea.RowDefinitions;
        rows[contentRow].Height = new GridLength(1, GridUnitType.Star);
        rows[contentRow].MinHeight = 0;
        rows[mediaRow].Height = _mediaCollapsed ? GridLength.Auto : new GridLength(_mediaHeight);
        rows[mediaRow].MinHeight = _mediaCollapsed ? 0 : MediaMinHeight;

        Grid.SetRow(LeftPanel, contentRow);
        Grid.SetRow(LeftRail, contentRow);
        Grid.SetRow(SlidesPanel, contentRow);
        Grid.SetRow(MediaPanel, mediaRow);

        // Folded, the media bar is its header: tabs, cards, the blur bar and
        // the playback checkboxes go; the buttons stay.
        var mediaVisibility = _mediaCollapsed ? Visibility.Collapsed : Visibility.Visible;
        MediaBody.Visibility = mediaVisibility;
        MediaNewTabButton.Visibility = mediaVisibility;
        MediaContinuousCheck.Visibility = mediaVisibility;
        MediaRandomCheck.Visibility = mediaVisibility;
        MediaStreamCheck.Visibility = mediaVisibility;
        MediaSplitter.Visibility = mediaVisibility;
        MediaTitle.Text = _mediaCollapsed ? "▸  MEDIOS" : "▾  MEDIOS";

        // ── The text tools: a strip of icons, or the tabs with their bodies ──
        var toolsRow = RightPanel.RowDefinitions[4];
        toolsRow.Height = _toolsCollapsed ? GridLength.Auto : new GridLength(1, GridUnitType.Star);
        toolsRow.MinHeight = _toolsCollapsed ? 0 : ToolsMinHeight;
        ToolsBody.Visibility = _toolsCollapsed ? Visibility.Collapsed : Visibility.Visible;
        ToolsCollapseButton.Content = _toolsCollapsed ? "▸" : "▾";
        foreach (var (tab, icon) in ToolTabIcons)
        {
            // The name stays reachable (screen readers and the tooltip).
            tab.Content = _toolsCollapsed ? icon : AutomationProperties.GetName(tab);
            if (_toolsCollapsed)
                tab.FontSize = 15;
            else
                tab.ClearValue(Control.FontSizeProperty);
        }

        // ── The top bar: the same buttons in a thinner strip ──
        // Shrunk as a whole, so each one stays where the hand expects it.
        Transform shrink = _topBarCompact ? new ScaleTransform(0.74, 0.74) : Transform.Identity;
        ScreenButtons.LayoutTransform = shrink;
        OutputControls.LayoutTransform = shrink;
        ScreenButtons.Margin = new Thickness(_topBarCompact ? 4 : 24, 0, 0, 0);
        TopBar.Padding = new Thickness(14, _topBarCompact ? 2 : 9, 14, _topBarCompact ? 2 : 9);
        TopBarTitle.Visibility = _topBarCompact ? Visibility.Collapsed : Visibility.Visible;
        TopBarCompactButton.Content = _topBarCompact ? "▾" : "▴";

        // ── Music tab: the list of audios folds to its title ──
        AudioListBox.Visibility = _audioListCollapsed ? Visibility.Collapsed : Visibility.Visible;
        AudioButtons.Visibility = _audioListCollapsed ? Visibility.Collapsed : Visibility.Visible;
        AudioPlayerPanel.Visibility = _audioListCollapsed ? Visibility.Collapsed : Visibility.Visible;
        AudioTitle.Text = _audioListCollapsed ? "▸  AUDIOS" : "▾  AUDIOS";

        // The media bar sits under (or over) the library and the slides.
        var mediaStart = _mirrored ? 2 : 0;
        Grid.SetColumn(MediaPanel, mediaStart);
        Grid.SetColumn(MediaSplitter, mediaStart);

        // The splitter beside the live block runs its full height; the other
        // one only spans the row the slides are in.
        var fullSplitter = _mirrored ? LeftSplitter : RightSplitter;
        var shortSplitter = _mirrored ? RightSplitter : LeftSplitter;
        Grid.SetRow(fullSplitter, 0);
        Grid.SetRowSpan(fullSplitter, 3);
        Grid.SetRow(shortSplitter, contentRow);
        Grid.SetRowSpan(shortSplitter, 1);

        // ── The rail of icons stands in for the library and the playlist ──
        LeftPanel.Visibility = _leftRail ? Visibility.Collapsed : Visibility.Visible;
        LeftRail.Visibility = _leftRail ? Visibility.Visible : Visibility.Collapsed;

        // The splitter beside the library has nothing to drag while it is a
        // fixed rail; which one that is depends on the side it sits on.
        var libraryNeighbor = _mirrored ? RightSplitter : LeftSplitter;
        var liveNeighbor = _mirrored ? LeftSplitter : RightSplitter;
        libraryNeighbor.IsEnabled = !_leftRail;
        liveNeighbor.IsEnabled = true;

        // ── Library and playlist, stacked ──
        var libraryIndex = _playlistOnTop ? 2 : 0;
        var playlistIndex = _playlistOnTop ? 0 : 2;
        Grid.SetRow(LibraryPanel, libraryIndex);
        Grid.SetRow(PlaylistPanel, playlistIndex);

        var libraryRow = LeftPanel.RowDefinitions[libraryIndex];
        var playlistRow = LeftPanel.RowDefinitions[playlistIndex];

        libraryRow.Height = _libraryCollapsed ? GridLength.Auto : new GridLength(1, GridUnitType.Star);
        libraryRow.MinHeight = 0;
        playlistRow.Height = _playlistCollapsed
            ? GridLength.Auto
            : _libraryCollapsed
                ? new GridLength(1, GridUnitType.Star)
                : new GridLength(_playlistHeight);
        playlistRow.MinHeight = _playlistCollapsed || _libraryCollapsed ? 0 : PlaylistMinHeight;

        LibraryBody.Visibility = _libraryCollapsed ? Visibility.Collapsed : Visibility.Visible;
        LibraryCollapseButton.Content = _libraryCollapsed ? "▸" : "▾";

        PlaylistPicker.Visibility = _playlistCollapsed ? Visibility.Collapsed : Visibility.Visible;
        PlaylistBody.Visibility = _playlistCollapsed ? Visibility.Collapsed : Visibility.Visible;
        PlaylistTitle.Text = _playlistCollapsed ? "▸  PLAYLIST" : "▾  PLAYLIST";

        // Nothing to drag between them while either one is folded.
        PlaylistSplitter.Visibility = _libraryCollapsed || _playlistCollapsed
            ? Visibility.Collapsed
            : Visibility.Visible;

        // ── Live and preview ──
        // Split, the first box sits in row 0 and the second in row 2, with a
        // divider between them. Merged, both sit in row 2 (only one is visible
        // at a time, the view model decides which) and rows 0 and 1 go. The
        // divider in row 3 shares the height with the tabs under them. A box
        // nobody has sized follows its picture, as always.
        var rightRows = RightPanel.RowDefinitions;
        if (_outputSplit)
        {
            var (first, second) = _liveAtBottom ? (PreviewPanel, LivePanel) : (LivePanel, PreviewPanel);
            Grid.SetRow(first, 0);
            Grid.SetRow(second, 2);
            SetBoxRow(rightRows[0], HeightOf(first));
            SetBoxRow(rightRows[2], HeightOf(second));
            rightRows[1].Height = new GridLength(10);
        }
        else
        {
            Grid.SetRow(LivePanel, 2);
            Grid.SetRow(PreviewPanel, 2);
            rightRows[0].Height = new GridLength(0);
            rightRows[0].MinHeight = 0;
            rightRows[1].Height = new GridLength(0);
            SetBoxRow(rightRows[2], _mergedBoxHeight);
        }

        rightRows[3].Height = new GridLength(10);
        OutputBoxesSplitter.Visibility = _outputSplit ? Visibility.Visible : Visibility.Collapsed;
        // Folded, the tabs are a strip of icons: nothing to share with them.
        OutputToolsSplitter.Visibility = _toolsCollapsed ? Visibility.Collapsed : Visibility.Visible;

        if (DataContext is ViewModels.MainViewModel vm)
            vm.IsOutputMerged = !_outputSplit;
    }

    // ── Alto de LIVE, PREVIEW y las pestañas de abajo (tanda 9) ──

    private const double OutputBoxMinHeight = 90;

    /// <summary>
    /// The heights the operator gave the boxes with the dividers; null while
    /// they follow their picture. Each block keeps its own, in whichever slot
    /// it sits: the LIVE and the PREVIEW apart, and the single box when merged.
    /// </summary>
    private double? _liveBoxHeight;
    private double? _previewBoxHeight;
    private double? _mergedBoxHeight;

    private double? HeightOf(Border box) => ReferenceEquals(box, LivePanel) ? _liveBoxHeight : _previewBoxHeight;

    private static void SetBoxRow(RowDefinition row, double? height)
    {
        row.Height = height is > 0 and var h ? new GridLength(h) : GridLength.Auto;
        row.MinHeight = height is > 0 ? OutputBoxMinHeight : 0;
    }

    /// <summary>
    /// A divider turns the rows it moves into fixed heights: those are the
    /// ones the operator chose. A row still automatic keeps following its picture.
    /// </summary>
    private void CaptureOutputHeights()
    {
        var rows = RightPanel.RowDefinitions;
        static double? Chosen(RowDefinition row) =>
            row.Height.IsAbsolute && row.ActualHeight > 0 ? row.ActualHeight : null;

        if (_outputSplit)
        {
            var (first, second) = _liveAtBottom ? (PreviewPanel, LivePanel) : (LivePanel, PreviewPanel);
            Keep(first, Chosen(rows[0]));
            Keep(second, Chosen(rows[2]));
        }
        else if (Chosen(rows[2]) is double merged)
        {
            _mergedBoxHeight = merged;
        }

        void Keep(Border box, double? height)
        {
            if (height is null)
                return;
            if (ReferenceEquals(box, LivePanel))
                _liveBoxHeight = height;
            else
                _previewBoxHeight = height;
        }
    }

    /// <summary>Remembers the heights as soon as a divider is let go.</summary>
    private void RightSplitter_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
    {
        CaptureOutputHeights();
        SaveOutputHeights();
    }

    private const string LiveBoxHeightKey = "layout.live.height";
    private const string PreviewBoxHeightKey = "layout.preview.height";
    private const string MergedBoxHeightKey = "layout.output.height";

    private void RestoreOutputHeights()
    {
        _liveBoxHeight = ReadDouble(LiveBoxHeightKey);
        _previewBoxHeight = ReadDouble(PreviewBoxHeightKey);
        _mergedBoxHeight = ReadDouble(MergedBoxHeightKey);
    }

    private void SaveOutputHeights()
    {
        if (_settings is null)
            return;

        // Empty: the box follows its picture (what «Restablecer» leaves).
        static string Text(double? height) => height is > 0 and var h ? h.ToString("0") : string.Empty;
        _settings.Set(LiveBoxHeightKey, Text(_liveBoxHeight));
        _settings.Set(PreviewBoxHeightKey, Text(_previewBoxHeight));
        _settings.Set(MergedBoxHeightKey, Text(_mergedBoxHeight));
    }

    private void ChangeLayout(Action change)
    {
        CaptureSizes();
        change();
        ApplyLayout();
        SaveLayoutOptions();
    }

    // ── Achicar secciones ────────────────────────────────────────

    private void LibraryCollapse_Click(object sender, RoutedEventArgs e) => ToggleFold(LibraryCollapsedKey);

    private void LibraryTitle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => ToggleFold(LibraryCollapsedKey);

    private void PlaylistTitle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => ToggleFold(PlaylistCollapsedKey);

    private void MediaTitle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => ToggleFold(MediaCollapsedKey);

    private void AudioTitle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => ToggleFold(AudioListCollapsedKey);

    private void AudioListCollapsedItem_Click(object sender, RoutedEventArgs e) => ToggleFold(AudioListCollapsedKey);

    private void ToolsCollapse_Click(object sender, RoutedEventArgs e) => ToggleFold(ToolsCollapsedKey);

    private void TopBarCompact_Click(object sender, RoutedEventArgs e) => ToggleFold(TopBarCompactKey);

    private void TopBarCompactItem_Click(object sender, RoutedEventArgs e) => ToggleFold(TopBarCompactKey);

    /// <summary>
    /// A click on any tab of the folded tools opens them again, on that tab:
    /// the radio button has already taken the check by the time Click arrives.
    /// </summary>
    private void ToolsTab_Click(object sender, RoutedEventArgs e)
    {
        if (_toolsCollapsed && e.OriginalSource is RadioButton)
            ToggleFold(ToolsCollapsedKey);
    }

    // ── El riel de íconos de canciones, Biblia y playlist ────────

    private void LeftRail_Enter_Click(object sender, RoutedEventArgs e) => ToggleFold(LeftRailKey);

    private void LeftRail_Exit_Click(object sender, RoutedEventArgs e) => ToggleFold(LeftRailKey);

    private void LeftRail_Songs_Click(object sender, RoutedEventArgs e) =>
        LeaveRail(() =>
        {
            _libraryCollapsed = false;
            (DataContext as ViewModels.MainViewModel)?.ShowSongsTabCommand.Execute(null);
        });

    private void LeftRail_Bible_Click(object sender, RoutedEventArgs e) =>
        LeaveRail(() =>
        {
            _libraryCollapsed = false;
            (DataContext as ViewModels.MainViewModel)?.ShowBibleTabCommand.Execute(null);
        });

    private void LeftRail_Playlist_Click(object sender, RoutedEventArgs e) =>
        LeaveRail(() =>
        {
            _playlistCollapsed = false;
            PlaylistChosenByHand();
        });

    /// <summary>
    /// Takes the panel off the rail and opens just the part whose icon was
    /// pressed; the other part stays as it was before the rail.
    /// </summary>
    private void LeaveRail(Action open) =>
        ChangeLayout(() =>
        {
            _leftRail = false;
            open();
        });

    // ── Menú Ver ─────────────────────────────────────────────────

    /// <summary>Ticks the Ver menu's entries to match the layout as it is now.</summary>
    private void ViewMenu_SubmenuOpened(object sender, RoutedEventArgs e)
    {
        LibraryRightItem.IsChecked = _mirrored;
        PlaylistTopItem.IsChecked = _playlistOnTop;
        MediaTopItem.IsChecked = _mediaOnTop;
        SplitOutputItem.IsChecked = _outputSplit;
        LiveBottomItem.IsChecked = _liveAtBottom;

        // Which of the two goes on top only means something with two boxes.
        LiveBottomItem.IsEnabled = _outputSplit;
        foreach (var fold in Folds)
            fold.Item().IsChecked = fold.Get();
    }

    private void LibraryRight_Click(object sender, RoutedEventArgs e) =>
        ChangeLayout(() => _mirrored = !_mirrored);

    private void PlaylistTop_Click(object sender, RoutedEventArgs e) =>
        ChangeLayout(() => _playlistOnTop = !_playlistOnTop);

    private void MediaTop_Click(object sender, RoutedEventArgs e) =>
        ChangeLayout(() => _mediaOnTop = !_mediaOnTop);

    private void SplitOutput_Click(object sender, RoutedEventArgs e) =>
        ChangeLayout(() => _outputSplit = !_outputSplit);

    private void LiveBottom_Click(object sender, RoutedEventArgs e) =>
        ChangeLayout(() => _liveAtBottom = !_liveAtBottom);

    private void LibraryCollapsedItem_Click(object sender, RoutedEventArgs e) => ToggleFold(LibraryCollapsedKey);

    private void PlaylistCollapsedItem_Click(object sender, RoutedEventArgs e) => ToggleFold(PlaylistCollapsedKey);

    private void MediaCollapsedItem_Click(object sender, RoutedEventArgs e) => ToggleFold(MediaCollapsedKey);

    private void ToolsCollapsedItem_Click(object sender, RoutedEventArgs e) => ToggleFold(ToolsCollapsedKey);

    private void LeftRailItem_Click(object sender, RoutedEventArgs e) => ToggleFold(LeftRailKey);

    // ── Archivo y Ayuda ──────────────────────────────────────────

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();

    private const string GuideUrl = "https://github.com/EcclesiaCast/EcclesiaCast/blob/main/docs/guia-de-uso.md";

    private void Guide_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(GuideUrl) { UseShellExecute = true });
        }
        catch
        {
            Notice.Show($"La guía está en:\n\n{GuideUrl}", "No se pudo abrir el navegador");
        }
    }

    private void Donate_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo(EcclesiaCast.App.Services.AppInfo.DonateUrl) { UseShellExecute = true });
        }
        catch
        {
            Notice.Show($"La página está en:\n\n{EcclesiaCast.App.Services.AppInfo.DonateUrl}", "No se pudo abrir el navegador");
        }
    }

    private void Feedback_Click(object sender, RoutedEventArgs e) =>
        Services.FeedbackCoordinator.ShowFromMenu(this);

    private void About_Click(object sender, RoutedEventArgs e) =>
        new Views.AboutWindow(Services.AppInfo.Version) { Owner = this }.ShowDialog();

    /// <summary>Everything back where it comes out of the box.</summary>
    private void ResetLayout_Click(object sender, RoutedEventArgs e)
    {
        _mirrored = _playlistOnTop = _mediaOnTop = _liveAtBottom = _outputSplit = false;
        foreach (var fold in Folds)
            fold.Set(false);
        _playlistFoldedByGrid = false;
        _playlistKeepOpen = false;
        FoldPlaylistForGrid();
        _libraryWidth = 270;
        _bibleGridWidth = DefaultBibleGridWidth;
        _rightWidth = 320;
        _playlistHeight = 240;
        _mediaHeight = 170;
        _liveBoxHeight = _previewBoxHeight = _mergedBoxHeight = null;
        ApplyLayout();
        SaveLayoutOptions();
        SaveOutputHeights();

        // Vuelve también al diseño de aprendizaje: es el que trae el programa.
        SetUiMode(advanced: false);
    }
}
