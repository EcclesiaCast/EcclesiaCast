using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// Where each part of the operator window sits, and which parts are folded
/// away: <see cref="MainLayout"/> decides it (the same as in Windows); this
/// window keeps one and puts its plan on the grids. The rows of Ver move the
/// blocks even while their places are still empty (batches 20 and 21).
/// </summary>
public sealed partial class MainWindow
{
    private readonly MainLayout _layout = new();

    /// <summary>The rows of Ver and the choice or fold each one turns.</summary>
    private static readonly IReadOnlyDictionary<MenuRequest, string> ViewRows = new Dictionary<MenuRequest, string>
    {
        [MenuRequest.LibraryRight] = MainWindowSettings.MirroredKey,
        [MenuRequest.PlaylistTop] = MainWindowSettings.PlaylistTopKey,
        [MenuRequest.MediaTop] = MainWindowSettings.MediaTopKey,
        [MenuRequest.SplitOutput] = MainWindowSettings.OutputSplitKey,
        [MenuRequest.LiveBottom] = MainWindowSettings.LiveBottomKey,
        [MenuRequest.LibraryCollapsed] = MainWindowSettings.LibraryCollapsedKey,
        [MenuRequest.PlaylistCollapsed] = MainWindowSettings.PlaylistCollapsedKey,
        [MenuRequest.MediaCollapsed] = MainWindowSettings.MediaCollapsedKey,
        [MenuRequest.TopBarCompact] = MainWindowSettings.TopBarCompactKey,
        [MenuRequest.ToolsCollapsed] = MainWindowSettings.ToolsCollapsedKey,
        [MenuRequest.AudioListCollapsed] = MainWindowSettings.AudioListCollapsedKey,
        [MenuRequest.LeftRail] = MainWindowSettings.LeftRailKey,
    };

    /// <summary>The layout of the window, for the tests.</summary>
    internal MainLayout Layout => _layout;

    /// <summary>
    /// The library is showing the Bible as a grid, or the Bible in its own
    /// section (and not the songs, or the Bible as a list): both want the wide column.
    /// </summary>
    private bool LibraryWantsGrid => _vm is { IsBibleTabActive: true } vm && (vm.IsBibleGridView || vm.IsBibleSection);

    private void SyncLibraryWidth()
    {
        if (LibraryWantsGrid == _layout.LibraryShowsGrid)
            return;

        CaptureSizes();
        _layout.ShowGrid(LibraryWantsGrid);
        ApplyLayout();
        SaveLayoutOptions();
    }

    private void OnMenuRequested(object? sender, MenuRequest request)
    {
        if (ViewRows.TryGetValue(request, out var key))
        {
            Toggle(key);
            return;
        }

        switch (request)
        {
            case MenuRequest.ViewMenuOpening:
                foreach (var (row, rowKey) in ViewRows)
                {
                    OperatorMenu.SetChecked(row, _layout.IsOn(rowKey));
                    if (OperatorMenu.Row(row) is { } item)
                        item.IsEnabled = _layout.IsEnabled(rowKey);
                }
                TickUiMode();
                break;
            case MenuRequest.ResetLayout:
                ResetLayout();
                break;
            default:
                OnMenuRow(request);
                break;
        }
    }

    private void Toggle(string key) => ChangeLayout(() => _layout.Toggle(key));

    private void RestoreLayoutOptions()
    {
        _layout.RestoreOptions(_settings, LibraryWantsGrid);
        ApplyLayout();
    }

    private void SaveLayoutOptions()
    {
        if (_settings is not null)
            _layout.SaveOptions(_settings);
    }

    private void CaptureSizes()
    {
        _layout.Capture(
            i => MainArea.ColumnDefinitions[i].ActualWidth,
            i => MainArea.RowDefinitions[i].ActualHeight,
            i => LeftPanel.RowDefinitions[i].ActualHeight);
        CaptureOutputHeights();
    }

    private void ChangeLayout(Action change)
    {
        CaptureSizes();
        change();
        ApplyLayout();
        SaveLayoutOptions();
    }

    /// <summary>Everything back where it comes out of the box, and the learning layout too.</summary>
    private void ResetLayout()
    {
        _layout.Reset();
        ApplyLayout();
        SaveLayoutOptions();
        SaveOutputHeights();
        SetUiMode(advanced: false);
    }

    private static GridLength ToGrid(LayoutLength length) => length.Kind switch
    {
        LengthKind.Auto => GridLength.Auto,
        LengthKind.Fill => new GridLength(length.Value, GridUnitType.Star),
        _ => new GridLength(length.Value),
    };

    private void ApplyLayout()
    {
        var plan = _layout.Plan();

        // ── Columns: library block | slides | live block ──
        var columns = MainArea.ColumnDefinitions;
        columns[plan.LeftColumn].Width = new GridLength(plan.LeftWidth);
        columns[plan.LeftColumn].MinWidth = plan.LeftMinWidth;
        columns[plan.RightColumn].Width = new GridLength(plan.RightWidth);
        columns[plan.RightColumn].MinWidth = plan.RightMinWidth;

        Grid.SetColumn(LeftPanel, plan.LeftColumn);
        Grid.SetColumn(LeftRail, plan.LeftColumn);
        Grid.SetColumn(RightPanel, plan.RightColumn);

        // ── Rows: slides and media; the live block runs the full height ──
        var rows = MainArea.RowDefinitions;
        rows[plan.ContentRow].Height = new GridLength(1, GridUnitType.Star);
        rows[plan.ContentRow].MinHeight = 0;
        rows[plan.MediaRow].Height = ToGrid(plan.MediaHeight);
        rows[plan.MediaRow].MinHeight = plan.MediaMinHeight;

        Grid.SetRow(LeftPanel, plan.ContentRow);
        Grid.SetRow(LeftRail, plan.ContentRow);
        Grid.SetRow(SlidesPanel, plan.ContentRow);
        Grid.SetRow(MediaPanel, plan.MediaRow);

        MediaBody.IsVisible = plan.MediaOpen;
        MediaNewTabButton.IsVisible = plan.MediaOpen;
        MediaContinuousCheck.IsVisible = plan.MediaOpen;
        MediaRandomCheck.IsVisible = plan.MediaOpen;
        MediaStreamCheck.IsVisible = plan.MediaOpen;
        MediaSplitter.IsVisible = plan.MediaOpen;
        MediaTitle.Text = plan.MediaTitle;
        Grid.SetColumn(MediaPanel, plan.MediaColumn);
        Grid.SetColumn(MediaSplitter, plan.MediaColumn);

        // ── The text tools: a strip of icons, or the tabs with their bodies ──
        var toolsRow = RightPanel.RowDefinitions[4];
        toolsRow.Height = ToGrid(plan.ToolsHeight);
        toolsRow.MinHeight = plan.ToolsMinHeight;
        ToolsBody.IsVisible = plan.ToolsOpen;
        ToolsCollapseButton.Content = plan.ToolsFoldSign;
        foreach (var (tab, sign) in ToolTabIcons())
        {
            // The name stays reachable (screen readers and the tooltip). The
            // icon goes drawn: written, the Mac paints it as a coloured emoji.
            tab.Content = plan.ToolsOpen
                ? AutomationProperties.GetName(tab)
                : new PathIcon
                {
                    Data = (Geometry)this.FindResource(sign)!,
                    Width = MainLayout.ToolTabIconSize,
                    Height = MainLayout.ToolTabIconSize,
                };
        }

        // ── Music tab: the list of audios folds to its title ──
        MusicBody.ShowList(plan.AudioListOpen, plan.AudioTitle);

        var fullSplitter = plan.LeftSplitterFull ? LeftSplitter : RightSplitter;
        var shortSplitter = plan.LeftSplitterFull ? RightSplitter : LeftSplitter;
        Grid.SetRow(fullSplitter, 0);
        Grid.SetRowSpan(fullSplitter, 3);
        Grid.SetRow(shortSplitter, plan.ContentRow);
        Grid.SetRowSpan(shortSplitter, 1);
        LeftSplitter.IsEnabled = plan.LeftSplitterEnabled;
        RightSplitter.IsEnabled = plan.RightSplitterEnabled;

        // ── The rail of icons stands in for the library and the playlist ──
        LeftPanel.IsVisible = plan.LeftPanelVisible;
        LeftRail.IsVisible = plan.RailVisible;

        // ── Library and playlist, stacked ──
        Grid.SetRow(LibraryPanel, plan.LibraryRow);
        Grid.SetRow(PlaylistPanel, plan.PlaylistRow);
        var libraryRow = LeftPanel.RowDefinitions[plan.LibraryRow];
        var playlistRow = LeftPanel.RowDefinitions[plan.PlaylistRow];
        libraryRow.Height = ToGrid(plan.LibraryHeight);
        libraryRow.MinHeight = 0;
        playlistRow.Height = ToGrid(plan.PlaylistHeight);
        playlistRow.MinHeight = plan.PlaylistMinHeight;

        LibraryBody.IsVisible = plan.LibraryOpen;
        LibraryCollapseButton.Content = plan.LibraryFoldSign;
        PlaylistBody.IsVisible = plan.PlaylistOpen;
        PlaylistTitle.Text = plan.PlaylistTitle;
        PlaylistSplitter.IsVisible = plan.PlaylistSplitterVisible;

        // ── The top bar: the same buttons in a thinner strip ──
        // Shrunk as a whole, so each one stays where the hand expects it.
        // The numbers are those of the WPF window (MainWindow.Layout.cs).
        ITransform? shrink = plan.TopBarCompact ? new ScaleTransform(TopBarShrink, TopBarShrink) : null;
        ScreenButtonsFrame.LayoutTransform = shrink;
        OutputControlsFrame.LayoutTransform = shrink;
        ScreenButtonsFrame.Margin = new Thickness(plan.TopBarCompact ? 4 : 24, 0, 0, 0);
        TopBar.Padding = new Thickness(14, plan.TopBarCompact ? 2 : 9, 14, plan.TopBarCompact ? 2 : 9);
        TopBarTitle.IsVisible = !plan.TopBarCompact;
        TopBarCompactButton.Content = plan.TopBarCompact ? "▾" : "▴";

        // ── Live and preview ──
        // Split, the first box sits in row 0 and the second in row 2, with a
        // divider between them. Merged, both sit in row 2 (only one is visible
        // at a time, the view model decides which) and rows 0 and 1 go. The
        // divider in row 3 shares the height with the tabs under them. A box
        // nobody has sized follows its picture, as always.
        var rightRows = RightPanel.RowDefinitions;
        if (_layout.OutputSplit)
        {
            var (first, second) = SplitBoxes;
            Grid.SetRow(first, 0);
            Grid.SetRow(second, 2);
            rightRows[1].Height = new GridLength(10);
        }
        else
        {
            Grid.SetRow(LivePanel, 2);
            Grid.SetRow(PreviewPanel, 2);
            rightRows[1].Height = new GridLength(0);
        }

        rightRows[3].Height = new GridLength(10);
        SetBoxRows(fit: FitFor(ChosenHeights));
        OutputBoxesSplitter.IsVisible = _layout.OutputSplit;
        // Folded, the tabs are a strip of icons: nothing to share with them.
        OutputToolsSplitter.IsVisible = plan.ToolsOpen;

        if (_vm is not null)
            _vm.IsOutputMerged = plan.OutputMerged;
    }

    /// <summary>The scale of the top bar's buttons when it is thin (the WPF window's too).</summary>
    internal const double TopBarShrink = 0.74;

    // ── Alto de LIVE, PREVIEW y las pestañas de abajo ────────────

    private double? HeightOf(Border box) => ReferenceEquals(box, LivePanel) ? _layout.LiveBoxHeight : _layout.PreviewBoxHeight;

    /// <summary>The box of row 0 and the one of row 2, with the two apart.</summary>
    private (Border First, Border Second) SplitBoxes =>
        _layout.LiveAtBottom ? (PreviewPanel, LivePanel) : (LivePanel, PreviewPanel);

    /// <summary>The heights the operator chose for row 0 and row 2 (the single box sits in row 2).</summary>
    private (double? First, double? Second) ChosenHeights =>
        _layout.OutputSplit
            ? (HeightOf(SplitBoxes.First), HeightOf(SplitBoxes.Second))
            : (null, _layout.MergedBoxHeight);

    private static void SetBoxRow(RowDefinition row, double? height)
    {
        row.Height = height is > 0 and var h ? new GridLength(h) : GridLength.Auto;
        row.MinHeight = height is > 0 ? MainLayout.OutputBoxMinHeight : 0;
    }

    /// <summary>
    /// The heights rows 0 and 2 were drawn with when the chosen ones did not
    /// fit; null while they are drawn as chosen.
    /// </summary>
    private (double? First, double? Second)? _fitted;

    /// <summary>What the last fit was worked out from: nothing is touched until one of these changes.</summary>
    private (double Room, (double? First, double? Second) Chosen)? _fitFrom;

    private void SetBoxRows((double? First, double? Second) fit)
    {
        var rows = RightPanel.RowDefinitions;
        if (_layout.OutputSplit)
        {
            SetBoxRow(rows[0], fit.First);
        }
        else
        {
            rows[0].Height = new GridLength(0);
            rows[0].MinHeight = 0;
        }

        SetBoxRow(rows[2], fit.Second);
        _fitted = fit == ChosenHeights ? null : fit;
    }

    /// <summary>
    /// The chosen heights as they fit in this window. WPF draws them as they
    /// were saved; here a library can come from a taller screen (a desktop
    /// with Windows, opened on a laptop), and boxes taller than the window
    /// would push the tabs under them out of sight, with the divider that
    /// would bring them back. What is saved stays as chosen: on a bigger
    /// window, or back in Windows, the boxes are as tall as before.
    /// </summary>
    private (double? First, double? Second) FitFor((double? First, double? Second) chosen)
    {
        var room = RoomForChosenBoxes(chosen);
        _fitFrom = (room, chosen);
        return double.IsNaN(room) ? chosen : MainLayout.FitOutputBoxes(chosen.First, chosen.Second, room);
    }

    /// <summary>
    /// The height the chosen boxes can share: the panel's, less the dividers,
    /// the tabs under them (their minimum, or the strip of icons) and a box
    /// that follows its picture. Not a number before the window is laid out.
    /// </summary>
    private double RoomForChosenBoxes((double? First, double? Second) chosen)
    {
        var height = RightPanel.Bounds.Height;
        if (height <= 0)
            return double.NaN;

        var rows = RightPanel.RowDefinitions;
        var tools = rows[4].Height.IsAuto ? rows[4].ActualHeight : rows[4].MinHeight;
        var room = height - tools - rows[3].Height.Value - rows[1].Height.Value;
        if (_layout.OutputSplit && chosen.First is null)
            room -= rows[0].ActualHeight;
        if (chosen.Second is null)
            room -= rows[2].ActualHeight;
        return room;
    }

    /// <summary>
    /// After each layout: when the room changed (the window was resized, the
    /// tabs folded, a box that follows its picture grew), the boxes are fitted again.
    /// </summary>
    private void FitOutputRowsAgain()
    {
        var chosen = ChosenHeights;
        if (chosen is (null, null))
            return;

        var room = RoomForChosenBoxes(chosen);
        if (double.IsNaN(room) || _fitFrom == (room, chosen))
            return;

        // A divider being dragged has the rows; they are read when it is let go.
        if (_outputDividerHeld)
            return;

        SetBoxRows(FitFor(chosen));
    }

    /// <summary>
    /// A divider turns the rows it moves into fixed heights: those are the
    /// ones the operator chose. A row still automatic keeps following its
    /// picture, and rows drawn smaller to fit keep the heights that were
    /// chosen unless a divider moved them.
    /// </summary>
    private void CaptureOutputHeights()
    {
        var rows = RightPanel.RowDefinitions;
        static double? Chosen(RowDefinition row) =>
            row.Height.IsAbsolute && row.ActualHeight > 0 ? row.ActualHeight : null;
        static bool Same(RowDefinition row, double? drawn) =>
            drawn is double h ? row.Height.IsAbsolute && row.Height.Value == h : !row.Height.IsAbsolute;

        if (_fitted is var (fitFirst, fitSecond) && (!_layout.OutputSplit || Same(rows[0], fitFirst)) && Same(rows[2], fitSecond))
            return;

        if (_layout.OutputSplit)
        {
            var (first, second) = SplitBoxes;
            Keep(first, Chosen(rows[0]));
            Keep(second, Chosen(rows[2]));
        }
        else if (Chosen(rows[2]) is double merged)
        {
            _layout.MergedBoxHeight = merged;
        }

        // From here on, what is drawn is what was chosen.
        _fitted = null;
        _fitFrom = null;

        void Keep(Border box, double? height)
        {
            if (height is null)
                return;
            if (ReferenceEquals(box, LivePanel))
                _layout.LiveBoxHeight = height;
            else
                _layout.PreviewBoxHeight = height;
        }
    }

    private void RestoreOutputHeights()
    {
        if (_settings is not null)
            _layout.RestoreOutputHeights(_settings);
    }

    private void SaveOutputHeights()
    {
        if (_settings is not null)
            _layout.SaveOutputHeights(_settings);
    }

    private bool _outputDividerHeld;

    private void RightSplitter_DragStarted(object? sender, VectorEventArgs e) => _outputDividerHeld = true;

    /// <summary>Remembers the heights as soon as a divider is let go.</summary>
    private void RightSplitter_DragCompleted(object? sender, VectorEventArgs e)
    {
        _outputDividerHeld = false;
        CaptureOutputHeights();
        SaveOutputHeights();
    }

    private void TopBarCompact_Click(object? sender, RoutedEventArgs e) => Toggle(MainWindowSettings.TopBarCompactKey);

    // ── Achicar secciones ────────────────────────────────────────

    private void LibraryCollapse_Click(object? sender, RoutedEventArgs e) => Toggle(MainWindowSettings.LibraryCollapsedKey);

    private void PlaylistTitle_PointerReleased(object? sender, PointerReleasedEventArgs e) =>
        Toggle(MainWindowSettings.PlaylistCollapsedKey);

    private void MediaTitle_PointerReleased(object? sender, PointerReleasedEventArgs e) =>
        Toggle(MainWindowSettings.MediaCollapsedKey);

    private void ToolsCollapse_Click(object? sender, RoutedEventArgs e) => Toggle(MainWindowSettings.ToolsCollapsedKey);

    /// <summary>The drawing of each icon of <see cref="MainLayout.ToolTabs"/>, in the theme.</summary>
    private static readonly IReadOnlyDictionary<string, string> ToolTabDrawings = new Dictionary<string, string>
    {
        ["✍"] = "WritingSign",
        ["📢"] = "MegaphoneSign",
        ["👤"] = "PersonSign",
        ["🖍"] = "HighlighterSign",
        ["📝"] = "MemoSign",
        ["🎵"] = "NoteSign",
        ["⏱"] = "StopwatchSign",
        ["⏳"] = "HourglassSign",
    };

    /// <summary>The tabs of the text tools and the drawing each one shrinks to.</summary>
    private IEnumerable<(RadioButton Tab, string Sign)> ToolTabIcons() =>
        // As WPF: the countdown's tab goes after those of MainLayout.
        MainLayout.ToolTabs.Append((Name: "TabCountdown", Icon: "⏳"))
            .Select(t => (this.FindControl<RadioButton>(t.Name)!, ToolTabDrawings[t.Icon]));

    /// <summary>
    /// A click on any tab of the folded tools opens them again, on that tab:
    /// the radio button has already taken the check by the time Click arrives.
    /// </summary>
    private void ToolsTab_Click(object? sender, RoutedEventArgs e)
    {
        if (_layout.ToolsCollapsed && e.Source is RadioButton)
            Toggle(MainWindowSettings.ToolsCollapsedKey);
    }

    // ── El riel de íconos de canciones, Biblia y playlist ────────

    private void LeftRail_Enter_Click(object? sender, RoutedEventArgs e) => Toggle(MainWindowSettings.LeftRailKey);

    private void LeftRail_Exit_Click(object? sender, RoutedEventArgs e) => Toggle(MainWindowSettings.LeftRailKey);

    private void LeftRail_Songs_Click(object? sender, RoutedEventArgs e) =>
        ChangeLayout(() =>
        {
            _layout.LeaveRail(RailTarget.Library);
            _vm?.ShowSongsTabCommand.Execute(null);
        });

    private void LeftRail_Bible_Click(object? sender, RoutedEventArgs e) =>
        ChangeLayout(() =>
        {
            _layout.LeaveRail(RailTarget.Library);
            _vm?.ShowBibleTabCommand.Execute(null);
        });

    private void LeftRail_Playlist_Click(object? sender, RoutedEventArgs e) =>
        ChangeLayout(() => _layout.LeaveRail(RailTarget.Playlist));
}
