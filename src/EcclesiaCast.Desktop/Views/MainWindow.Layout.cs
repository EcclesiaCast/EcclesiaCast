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

    private void CaptureSizes() =>
        _layout.Capture(
            i => MainArea.ColumnDefinitions[i].ActualWidth,
            i => MainArea.RowDefinitions[i].ActualHeight,
            i => LeftPanel.RowDefinitions[i].ActualHeight);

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

        // ── Live and preview ──
        RightPanel.RowDefinitions[3].Height = new GridLength(plan.OutputGap);
        Grid.SetRow(LivePanel, plan.LiveRow);
        Grid.SetRow(PreviewPanel, plan.PreviewRow);
        if (_vm is not null)
            _vm.IsOutputMerged = plan.OutputMerged;
    }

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
