using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using EcclesiaCast.App.Services;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.App;

/// <summary>
/// Where each part of the operator window sits, and which parts are folded
/// away: <see cref="MainLayout"/> decides it (it is shared with the Mac);
/// this window keeps one and puts its plan on the grids.
/// </summary>
public partial class MainWindow
{
    private readonly MainLayout _layout = new();

    /// <summary>
    /// The library is showing the Bible as a grid, or the Bible in its own
    /// section (tanda 10): both want the wide column, not the songs' one.
    /// </summary>
    private bool LibraryWantsGrid =>
        DataContext is Presentation.ViewModels.MainViewModel { IsBibleTabActive: true } vm
        && (vm.IsBibleGridView || vm.IsBibleSection);

    /// <summary>
    /// Switches the library column to the width of what it shows now: the
    /// width dragged so far is kept for the view being left.
    /// </summary>
    private void SyncLibraryWidth()
    {
        if (LibraryWantsGrid == _layout.LibraryShowsGrid)
            return;

        CaptureSizes();
        _layout.ShowGrid(LibraryWantsGrid);
        ApplyLayout();
        SaveLayoutOptions();
    }

    /// <summary>The Ver menu entry that mirrors each fold.</summary>
    private MenuItem FoldItem(string key) => key switch
    {
        MainWindowSettings.LibraryCollapsedKey => LibraryCollapsedItem,
        MainWindowSettings.PlaylistCollapsedKey => PlaylistCollapsedItem,
        MainWindowSettings.MediaCollapsedKey => MediaCollapsedItem,
        MainWindowSettings.ToolsCollapsedKey => ToolsCollapsedItem,
        MainWindowSettings.LeftRailKey => LeftRailItem,
        MainWindowSettings.TopBarCompactKey => TopBarCompactItem,
        _ => AudioListCollapsedItem,
    };

    /// <summary>
    /// The tabs of the text tools and the icon each one shrinks to: the list
    /// the Mac shares, and the countdown's tab, which the Mac does not have yet.
    /// </summary>
    private IEnumerable<(RadioButton Tab, string Icon)> ToolTabIcons =>
        MainLayout.ToolTabs.Append((Name: "TabCountdown", Icon: "⏳")).Select(t => ((RadioButton)FindName(t.Name), t.Icon));

    /// <summary>The countdown tab shows what was chosen last time, here or in its window.</summary>
    private void TabCountdown_Checked(object sender, RoutedEventArgs e) =>
        (DataContext as Presentation.ViewModels.MainViewModel)?.LoadCountdownPanel();

    private void Toggle(string key) => ChangeLayout(() => _layout.Toggle(key));

    private void RestoreLayoutOptions()
    {
        _layout.RestoreOptions(_settings, LibraryWantsGrid);
        ApplyLayout();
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

    private void SaveLayoutOptions()
    {
        if (_settings is not null)
            _layout.SaveOptions(_settings);
    }

    /// <summary>
    /// Reads the sizes the operator dragged the splitters to back into the
    /// blocks, before the blocks move to other slots.
    /// </summary>
    private void CaptureSizes()
    {
        _layout.Capture(
            i => MainArea.ColumnDefinitions[i].ActualWidth,
            i => MainArea.RowDefinitions[i].ActualHeight,
            i => LeftPanel.RowDefinitions[i].ActualHeight);
        CaptureOutputHeights();
    }

    private static GridLength ToGrid(LayoutLength length) => length.Kind switch
    {
        LengthKind.Auto => GridLength.Auto,
        LengthKind.Fill => new GridLength(length.Value, GridUnitType.Star),
        _ => new GridLength(length.Value),
    };

    private static Visibility Shown(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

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

        var mediaVisibility = Shown(plan.MediaOpen);
        MediaBody.Visibility = mediaVisibility;
        MediaNewTabButton.Visibility = mediaVisibility;
        MediaContinuousCheck.Visibility = mediaVisibility;
        MediaRandomCheck.Visibility = mediaVisibility;
        MediaStreamCheck.Visibility = mediaVisibility;
        MediaSplitter.Visibility = mediaVisibility;
        MediaTitle.Text = plan.MediaTitle;

        // ── The text tools: a strip of icons, or the tabs with their bodies ──
        var toolsRow = RightPanel.RowDefinitions[4];
        toolsRow.Height = ToGrid(plan.ToolsHeight);
        toolsRow.MinHeight = plan.ToolsMinHeight;
        ToolsBody.Visibility = Shown(plan.ToolsOpen);
        ToolsCollapseButton.Content = plan.ToolsFoldSign;
        foreach (var (tab, icon) in ToolTabIcons)
        {
            // The name stays reachable (screen readers and the tooltip).
            tab.Content = plan.ToolsOpen ? AutomationProperties.GetName(tab) : icon;
            if (plan.ToolsOpen)
                tab.ClearValue(Control.FontSizeProperty);
            else
                tab.FontSize = MainLayout.ToolTabIconSize;
        }

        // ── The top bar: the same buttons in a thinner strip ──
        // Shrunk as a whole, so each one stays where the hand expects it.
        Transform shrink = plan.TopBarCompact ? new ScaleTransform(0.74, 0.74) : Transform.Identity;
        ScreenButtons.LayoutTransform = shrink;
        OutputControls.LayoutTransform = shrink;
        ScreenButtons.Margin = new Thickness(plan.TopBarCompact ? 4 : 24, 0, 0, 0);
        TopBar.Padding = new Thickness(14, plan.TopBarCompact ? 2 : 9, 14, plan.TopBarCompact ? 2 : 9);
        TopBarTitle.Visibility = Shown(!plan.TopBarCompact);
        TopBarCompactButton.Content = plan.TopBarCompact ? "▾" : "▴";

        // ── Music tab: the list of audios folds to its title ──
        AudioListBox.Visibility = Shown(plan.AudioListOpen);
        AudioButtons.Visibility = Shown(plan.AudioListOpen);
        AudioPlayerPanel.Visibility = Shown(plan.AudioListOpen);
        AudioTitle.Text = plan.AudioTitle;

        Grid.SetColumn(MediaPanel, plan.MediaColumn);
        Grid.SetColumn(MediaSplitter, plan.MediaColumn);

        var fullSplitter = plan.LeftSplitterFull ? LeftSplitter : RightSplitter;
        var shortSplitter = plan.LeftSplitterFull ? RightSplitter : LeftSplitter;
        Grid.SetRow(fullSplitter, 0);
        Grid.SetRowSpan(fullSplitter, 3);
        Grid.SetRow(shortSplitter, plan.ContentRow);
        Grid.SetRowSpan(shortSplitter, 1);
        LeftSplitter.IsEnabled = plan.LeftSplitterEnabled;
        RightSplitter.IsEnabled = plan.RightSplitterEnabled;

        // ── The rail of icons stands in for the library and the playlist ──
        LeftPanel.Visibility = Shown(plan.LeftPanelVisible);
        LeftRail.Visibility = Shown(plan.RailVisible);

        // ── Library and playlist, stacked ──
        Grid.SetRow(LibraryPanel, plan.LibraryRow);
        Grid.SetRow(PlaylistPanel, plan.PlaylistRow);

        var libraryRow = LeftPanel.RowDefinitions[plan.LibraryRow];
        var playlistRow = LeftPanel.RowDefinitions[plan.PlaylistRow];
        libraryRow.Height = ToGrid(plan.LibraryHeight);
        libraryRow.MinHeight = 0;
        playlistRow.Height = ToGrid(plan.PlaylistHeight);
        playlistRow.MinHeight = plan.PlaylistMinHeight;

        LibraryBody.Visibility = Shown(plan.LibraryOpen);
        LibraryCollapseButton.Content = plan.LibraryFoldSign;

        PlaylistPicker.Visibility = Shown(plan.PlaylistOpen);
        PlaylistBody.Visibility = Shown(plan.PlaylistOpen);
        PlaylistTitle.Text = plan.PlaylistTitle;
        PlaylistSplitter.Visibility = Shown(plan.PlaylistSplitterVisible);

        // ── Live and preview ──
        // Split, the first box sits in row 0 and the second in row 2, with a
        // divider between them. Merged, both sit in row 2 (only one is visible
        // at a time, the view model decides which) and rows 0 and 1 go. The
        // divider in row 3 shares the height with the tabs under them. A box
        // nobody has sized follows its picture, as always.
        var rightRows = RightPanel.RowDefinitions;
        if (_layout.OutputSplit)
        {
            var (first, second) = _layout.LiveAtBottom ? (PreviewPanel, LivePanel) : (LivePanel, PreviewPanel);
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
            SetBoxRow(rightRows[2], _layout.MergedBoxHeight);
        }

        rightRows[3].Height = new GridLength(10);
        OutputBoxesSplitter.Visibility = Shown(_layout.OutputSplit);
        // Folded, the tabs are a strip of icons: nothing to share with them.
        OutputToolsSplitter.Visibility = Shown(plan.ToolsOpen);

        if (DataContext is Presentation.ViewModels.MainViewModel vm)
            vm.IsOutputMerged = plan.OutputMerged;
    }

    // ── Alto de LIVE, PREVIEW y las pestañas de abajo (tanda 9) ──

    private double? HeightOf(Border box) => ReferenceEquals(box, LivePanel) ? _layout.LiveBoxHeight : _layout.PreviewBoxHeight;

    private static void SetBoxRow(RowDefinition row, double? height)
    {
        row.Height = height is > 0 and var h ? new GridLength(h) : GridLength.Auto;
        row.MinHeight = height is > 0 ? MainLayout.OutputBoxMinHeight : 0;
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

        if (_layout.OutputSplit)
        {
            var (first, second) = _layout.LiveAtBottom ? (PreviewPanel, LivePanel) : (LivePanel, PreviewPanel);
            Keep(first, Chosen(rows[0]));
            Keep(second, Chosen(rows[2]));
        }
        else if (Chosen(rows[2]) is double merged)
        {
            _layout.MergedBoxHeight = merged;
        }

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

    /// <summary>Remembers the heights as soon as a divider is let go.</summary>
    private void RightSplitter_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
    {
        CaptureOutputHeights();
        SaveOutputHeights();
    }

    private void TopBarCompact_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.TopBarCompactKey);

    private void TopBarCompactItem_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.TopBarCompactKey);

    private void ChangeLayout(Action change)
    {
        CaptureSizes();
        change();
        ApplyLayout();
        SaveLayoutOptions();
    }

    // ── Achicar secciones ────────────────────────────────────────

    private void LibraryCollapse_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.LibraryCollapsedKey);

    private void LibraryTitle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => Toggle(MainWindowSettings.LibraryCollapsedKey);

    private void PlaylistTitle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => Toggle(MainWindowSettings.PlaylistCollapsedKey);

    private void MediaTitle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => Toggle(MainWindowSettings.MediaCollapsedKey);

    private void AudioTitle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => Toggle(MainWindowSettings.AudioListCollapsedKey);

    private void AudioListCollapsedItem_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.AudioListCollapsedKey);

    private void ToolsCollapse_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.ToolsCollapsedKey);

    /// <summary>
    /// A click on any tab of the folded tools opens them again, on that tab:
    /// the radio button has already taken the check by the time Click arrives.
    /// </summary>
    private void ToolsTab_Click(object sender, RoutedEventArgs e)
    {
        if (_layout.ToolsCollapsed && e.OriginalSource is RadioButton)
            Toggle(MainWindowSettings.ToolsCollapsedKey);
    }

    // ── El riel de íconos de canciones, Biblia y playlist ────────

    private void LeftRail_Enter_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.LeftRailKey);

    private void LeftRail_Exit_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.LeftRailKey);

    private void LeftRail_Songs_Click(object sender, RoutedEventArgs e) =>
        ChangeLayout(() =>
        {
            _layout.LeaveRail(RailTarget.Library);
            (DataContext as Presentation.ViewModels.MainViewModel)?.ShowSongsTabCommand.Execute(null);
        });

    private void LeftRail_Bible_Click(object sender, RoutedEventArgs e) =>
        ChangeLayout(() =>
        {
            _layout.LeaveRail(RailTarget.Library);
            (DataContext as Presentation.ViewModels.MainViewModel)?.ShowBibleTabCommand.Execute(null);
        });

    private void LeftRail_Playlist_Click(object sender, RoutedEventArgs e) =>
        ChangeLayout(() => _layout.LeaveRail(RailTarget.Playlist));

    // ── Menú Ver ─────────────────────────────────────────────────

    /// <summary>Ticks the Ver menu's entries to match the layout as it is now.</summary>
    private void ViewMenu_SubmenuOpened(object sender, RoutedEventArgs e)
    {
        LibraryRightItem.IsChecked = _layout.Mirrored;
        PlaylistTopItem.IsChecked = _layout.PlaylistOnTop;
        MediaTopItem.IsChecked = _layout.MediaOnTop;
        SplitOutputItem.IsChecked = _layout.OutputSplit;
        LiveBottomItem.IsChecked = _layout.LiveAtBottom;
        LiveBottomItem.IsEnabled = _layout.IsEnabled(MainWindowSettings.LiveBottomKey);
        foreach (var key in MainLayout.FoldKeys)
            FoldItem(key).IsChecked = _layout.IsOn(key);
    }

    private void LibraryRight_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.MirroredKey);

    private void PlaylistTop_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.PlaylistTopKey);

    private void MediaTop_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.MediaTopKey);

    private void SplitOutput_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.OutputSplitKey);

    private void LiveBottom_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.LiveBottomKey);

    private void LibraryCollapsedItem_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.LibraryCollapsedKey);

    private void PlaylistCollapsedItem_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.PlaylistCollapsedKey);

    private void MediaCollapsedItem_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.MediaCollapsedKey);

    private void ToolsCollapsedItem_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.ToolsCollapsedKey);

    private void LeftRailItem_Click(object sender, RoutedEventArgs e) => Toggle(MainWindowSettings.LeftRailKey);

    // ── Archivo y Ayuda ──────────────────────────────────────────

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();

    private const string GuideUrl = EcclesiaCast.Presentation.Services.AppInfo.GuideUrl;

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
                new System.Diagnostics.ProcessStartInfo(EcclesiaCast.Presentation.Services.AppInfo.DonateUrl) { UseShellExecute = true });
        }
        catch
        {
            Notice.Show($"La página está en:\n\n{EcclesiaCast.Presentation.Services.AppInfo.DonateUrl}", "No se pudo abrir el navegador");
        }
    }

    private void Feedback_Click(object sender, RoutedEventArgs e) =>
        Services.FeedbackCoordinator.ShowFromMenu(this);

    private void About_Click(object sender, RoutedEventArgs e) =>
        new Views.AboutWindow(EcclesiaCast.Presentation.Services.AppInfo.Version) { Owner = this }.ShowDialog();

    /// <summary>Everything back where it comes out of the box.</summary>
    private void ResetLayout_Click(object sender, RoutedEventArgs e)
    {
        _layout.Reset();
        ApplyLayout();
        SaveLayoutOptions();
        SaveOutputHeights();

        // Vuelve también al diseño de aprendizaje: es el que trae el programa.
        SetUiMode(advanced: false);
    }
}
