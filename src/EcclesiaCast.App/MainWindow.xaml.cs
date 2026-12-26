using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using EcclesiaCast.App.Controls;
using EcclesiaCast.App.Services;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Audio;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.App;

public partial class MainWindow : Window, Views.ISettingsHost
{
    /// <summary>What is remembered between services (null until <see cref="AttachLayoutPersistence"/>).</summary>
    private MainWindowSettings? _settings;

    /// <summary>Opens the transitions window over the window it is given.</summary>
    private Action<Window>? _openTransitions;

    public MainWindow()
    {
        InitializeComponent();
        InputBindings.Add(new KeyBinding(
            new CommunityToolkit.Mvvm.Input.RelayCommand(OpenSettings), Key.OemComma, ModifierKeys.Control));
        if (EcclesiaCast.Presentation.Services.AppInfo.HasDonateUrl)
            DonateMenuItem.Visibility = Visibility.Visible;

        DataContextChanged += (_, _) =>
        {
            if (DataContext is not MainViewModel vm)
                return;

            vm.IsOutputMerged = !_layout.OutputSplit;
            vm.MediaSelectionChanged += (_, _) => RefreshMediaSelectionVisuals();
            vm.LyricsMatchFocused += (_, slide) => BringSlideIntoView(slide);
            vm.SlideFocusRequested += (_, slide) => FocusSlideCard(slide);
            vm.MultiviewRequested += (_, _) => OpenMultiview(vm);

            // The grid of the Bible scrolls to the book picked or typed.
            vm.BibleBookTileFocusRequested += (_, tile) => Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Loaded,
                () => (BibleTilesControl.ItemContainerGenerator.ContainerFromItem(tile) as FrameworkElement)?.BringIntoView());

            // The web panel: the view model decides when it is open or live;
            // this window shows or hides it and keeps the keyboard honest.
            vm.WebHost = WebPanelView;
            vm.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(MainViewModel.StatusAlert))
                    FlashStatusBar();
            };

            // The Bible grid has a library width of its own; the songs and the
            // Bible as a list share the other one.
            vm.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName is nameof(MainViewModel.IsBibleTabActive) or nameof(MainViewModel.IsBibleGridView)
                    or nameof(MainViewModel.IsBibleSection))
                    SyncLibraryWidth();
            };
            WebPanelView.KeyboardFocusChanged += (_, _) => SyncShortcutsWithWebFocus();
            vm.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName is nameof(MainViewModel.IsWebPanelOpen) or nameof(MainViewModel.IsWebLive))
                    SyncWebPanel(vm);
            };

            // Keep the relevant slide card visible: the live one while
            // navigating with the arrows, the previewed one after a search.
            vm.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(MainViewModel.LiveSlideIndex))
                    ScrollSlideIntoView(vm.LiveSlideIndex);
                else if (args.PropertyName == nameof(MainViewModel.PreviewSlideIndex))
                    ScrollSlideIntoView(vm.PreviewSlideIndex);
                else if (args.PropertyName == nameof(MainViewModel.LiveMediaId))
                    RefreshMediaLiveVisuals();
            };

            // A fresh chapter or passage always starts at the top.
            vm.Slides.CollectionChanged += (_, args) =>
            {
                if (args.Action == NotifyCollectionChangedAction.Reset)
                    SlidesScroll.ScrollToTop();
            };
            vm.BibleChapters.CollectionChanged += (_, args) =>
            {
                if (args.Action == NotifyCollectionChangedAction.Reset)
                    ChaptersScroll.ScrollToTop();
            };
        };
    }

    // ── Panel web ────────────────────────────────────────────────

    /// <summary>
    /// Open: shown. Closed but projected live: still there, invisible, so the
    /// page goes on moving on the screen. Closed and not live: gone, so a
    /// browser nobody sees does not keep drawing.
    /// </summary>
    private void SyncWebPanel(MainViewModel vm)
    {
        WebPanelView.SetState(vm.IsWebPanelOpen, keepAlive: vm.IsWebLive);
        SyncShortcutsWithWebFocus();
    }

    private List<InputBinding>? _shortcuts;
    private bool _shortcutsOff;

    /// <summary>
    /// While the keyboard is typing into the web page (or its address box) the
    /// window's shortcuts are taken away: Esc and Ctrl+K/F are keys of the
    /// page, and an arrow must not move the slides behind it. F1–F4 stay:
    /// they are the emergency keys (black, clear, logo) and pages hardly use
    /// them. The rest come back when the focus leaves.
    /// </summary>
    private void SyncShortcutsWithWebFocus()
    {
        var typing = WebPanelView.Visibility == Visibility.Visible
                     && WebPanelView.IsHitTestVisible
                     && WebPanelView.HasKeyboardInside;
        if (typing == _shortcutsOff)
            return;

        _shortcuts ??= InputBindings.Cast<InputBinding>().ToList();
        _shortcutsOff = typing;
        InputBindings.Clear();
        foreach (var binding in _shortcuts)
        {
            if (!typing || IsEmergencyKey(binding))
                InputBindings.Add(binding);
        }
    }

    private static bool IsEmergencyKey(InputBinding binding) =>
        binding is KeyBinding { Modifiers: ModifierKeys.None, Key: Key.F1 or Key.F2 or Key.F3 or Key.F4 };

    /// <summary>True while the keyboard belongs to the web page: nothing of this window reacts to it.</summary>
    private bool WebHasKeyboard =>
        WebPanelView.Visibility == Visibility.Visible && WebPanelView.IsHitTestVisible && WebPanelView.HasKeyboardInside;

    /// <summary>Restores the panel sizes saved from the last session.</summary>
    public void AttachLayoutPersistence(MainWindowSettings settings, Action<Window> openTransitions)
    {
        _settings = settings;
        _openTransitions = openTransitions;

        // The sizes belong to the blocks, not to the slots: a library moved to
        // the right keeps the width it had on the left.
        _layout.RestoreSizes(settings);
        RestoreOutputHeights();
        RestoreMediaTabsWidth();
        RestoreLayoutOptions();
        RestoreUiMode();

        FitToScreen(settings.Get(MainWindowSettings.WindowKey));

        Closing += (_, _) => SaveLayout();

        // After the layout is saved, so a long answer cannot lose it.
        Closing += (_, _) => Services.FeedbackCoordinator.AskOnClosing(this);
    }

    /// <summary>
    /// Maximized, unless the operator left it not maximized last time: then at
    /// that size and place, if they still fit (see <see cref="Core.Displays.WindowStart"/>).
    /// </summary>
    private void FitToScreen(string? saved)
    {
        var area = SystemParameters.WorkArea;
        var start = Core.Displays.WindowStart.For(
            saved, Width, Height, MinWidth, MinHeight,
            new Core.Displays.WindowArea(area.Left, area.Top, area.Width, area.Height),
            ScreensInWpfUnits());
        var fit = start.Fit;
        MinWidth = fit.MinWidth;
        MinHeight = fit.MinHeight;
        Width = fit.Width;
        Height = fit.Height;
        if (start is { Left: double left, Top: double top })
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = left;
            Top = top;
        }
        if (fit.Maximize)
            WindowState = WindowState.Maximized;
    }

    /// <summary>
    /// The working area of every monitor, in the units of <see cref="Window.Left"/>.
    /// Windows gives pixels; the main screen's scaling turns them into WPF units.
    /// </summary>
    private static List<Core.Displays.WindowArea> ScreensInWpfUnits()
    {
        try
        {
            var primary = System.Windows.Forms.Screen.PrimaryScreen;
            var scale = primary is null || SystemParameters.WorkArea.Width <= 0
                ? 1.0
                : primary.WorkingArea.Width / SystemParameters.WorkArea.Width;
            return System.Windows.Forms.Screen.AllScreens
                .Select(s => new Core.Displays.WindowArea(
                    s.WorkingArea.Left / scale, s.WorkingArea.Top / scale,
                    s.WorkingArea.Width / scale, s.WorkingArea.Height / scale))
                .ToList();
        }
        catch
        {
            var area = SystemParameters.WorkArea;
            return [new(area.Left, area.Top, area.Width, area.Height)];
        }
    }

    private double? ReadDouble(string key) => _settings?.ReadSize(key);

    private void SaveLayout()
    {
        if (_settings is null)
            return;

        try
        {
            CaptureSizes();
            _layout.SaveSizes(_settings);
            SaveOutputHeights();

            // Minimized counts as "not maximized" at the size and place it had; RestoreBounds
            // holds them while the window is not Normal.
            var bounds = WindowState == WindowState.Normal
                ? new Rect(Left, Top, Width, Height)
                : RestoreBounds;
            _settings.Set(MainWindowSettings.WindowKey, Core.Displays.WindowStart.Format(
                bounds.Width, bounds.Height, WindowState == WindowState.Maximized, bounds.Left, bounds.Top));
        }
        catch
        {
            // El layout es cosmético: nunca debe impedir cerrar la app.
        }
    }

    /// <summary>
    /// Drops the logo list under the ▾ button: one entry per logo (the active
    /// one ticked), then the way into the manager. Built here rather than in
    /// XAML so the fixed entries and the list can live in the same menu.
    /// </summary>
    private void LogoPicker_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm || sender is not FrameworkElement anchor)
            return;

        OpenRows(anchor, TopBarMenus.Logos(vm));
    }

    /// <summary>A menu under <paramref name="anchor"/> with the rows the shared part gives.</summary>
    private static void OpenRows(FrameworkElement anchor, IReadOnlyList<MenuRow> rows) =>
        MenuOf(anchor, rows).IsOpen = true;

    /// <summary>The same menu, built but not open.</summary>
    private static ContextMenu MenuOf(FrameworkElement anchor, IReadOnlyList<MenuRow> rows)
    {
        var menu = new ContextMenu
        {
            PlacementTarget = anchor,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom,
        };

        AddRows(menu, rows);
        return menu;
    }

    private static void AddRows(ItemsControl menu, IReadOnlyList<MenuRow> rows)
    {
        // The pictures are read only when the submenu is opened: reading every
        // tab's at once would make the button slow to answer.
        var pending = new List<(MediaItem Media, Image Picture)>();
        if (menu is MenuItem parent && rows.Any(r => r.Media is not null))
        {
            parent.SubmenuOpened += async (_, _) =>
            {
                var toLoad = pending.ToList();
                pending.Clear();
                foreach (var (media, picture) in toLoad)
                    picture.Source = await Task.Run(() => Services.MediaThumbnails.LoadSmall(media));
            };
        }

        foreach (var row in rows)
        {
            if (row.Kind == MenuRowKind.Separator)
            {
                menu.Items.Add(new Separator());
                continue;
            }

            if (row.Kind == MenuRowKind.Title)
            {
                menu.Items.Add(SectionTitle(row.Header));
                continue;
            }

            var item = new MenuItem
            {
                Header = HeaderOf(row),
                IsCheckable = row.Checkable,
                IsChecked = row.IsChecked,
                Command = row.Command,
                CommandParameter = row.CommandParameter,
            };
            if (!row.IsEnabled)
                item.IsEnabled = false;
            if (row.Click is { } click)
                item.Click += (_, _) => click();
            if (row.ToolTip is { } tip)
                item.ToolTip = tip;
            if (row.Media is { } background)
            {
                var picture = new Image { Stretch = System.Windows.Media.Stretch.UniformToFill };
                pending.Add((background, picture));
                var withPicture = new StackPanel { Orientation = Orientation.Horizontal };
                withPicture.Children.Add(ChoiceThumbnail(picture, background.Type == MediaType.Video));
                withPicture.Children.Add(new ContentPresenter
                {
                    Content = row.OnTop ? HeaderOf(row) : new TextBlock { Text = row.Header },
                    VerticalAlignment = VerticalAlignment.Center,
                });
                item.Header = withPicture;
                System.Windows.Automation.AutomationProperties.SetName(item, row.Header);
            }

            if (row.Rows is { } inside)
                AddRows(item, inside);
            menu.Items.Add(item);
        }
    }

    /// <summary>
    /// What a row shows: what goes on top of everything carries the same icon
    /// as its tab, and the <c>_</c> of a name is doubled so it is not taken for
    /// the row's key.
    /// </summary>
    private static object HeaderOf(MenuRow row)
    {
        if (!row.OnTop)
            return row.IsName ? row.Header.Replace("_", "__") : row.Header;

        var header = new StackPanel { Orientation = Orientation.Horizontal, ToolTip = Core.Media.OnTopIcon.Explanation };
        header.Children.Add(new TextBlock { Text = row.Header, Margin = new Thickness(0, 0, 6, 0) });
        header.Children.Add(Controls.OnTopMark.Create(11));
        return header;
    }

    // ── Errores que se ven ───────────────────────────────────────

    private System.Windows.Media.Animation.Storyboard? _statusFlash;

    /// <summary>
    /// The status bar flashes red three times and the message turns white and
    /// bold for a few seconds. It is for what the operator must notice (a
    /// picture that could not be brought in), which a line of grey text at the
    /// bottom of the window never was.
    /// </summary>
    private void FlashStatusBar()
    {
        _statusFlash?.Stop(this);

        var red = System.Windows.Media.Color.FromRgb(0xC4, 0x3B, 0x3B);
        var brush = new System.Windows.Media.SolidColorBrush(red);
        StatusBorder.Background = brush;
        StatusLine.Foreground = System.Windows.Media.Brushes.White;
        StatusLine.FontWeight = FontWeights.SemiBold;

        var pulse = new System.Windows.Media.Animation.ColorAnimation(
            red, System.Windows.Media.Color.FromArgb(0x30, red.R, red.G, red.B), TimeSpan.FromMilliseconds(450))
        {
            AutoReverse = true,
            RepeatBehavior = new System.Windows.Media.Animation.RepeatBehavior(3),
        };

        var board = new System.Windows.Media.Animation.Storyboard();
        board.Children.Add(pulse);
        System.Windows.Media.Animation.Storyboard.SetTarget(pulse, StatusBorder);
        System.Windows.Media.Animation.Storyboard.SetTargetProperty(pulse, new PropertyPath("(Border.Background).(SolidColorBrush.Color)"));
        _statusFlash = board;

        board.Completed += (_, _) =>
        {
            if (!ReferenceEquals(_statusFlash, board))
                return;

            // After the flashing the message stays in a soft red for a while, then back to normal.
            StatusBorder.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(0x30, red.R, red.G, red.B));
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                if (!ReferenceEquals(_statusFlash, board))
                    return;

                StatusBorder.Background = System.Windows.Media.Brushes.Transparent;
                StatusLine.ClearValue(System.Windows.Controls.TextBlock.ForegroundProperty);
                StatusLine.ClearValue(System.Windows.Controls.TextBlock.FontWeightProperty);
                StatusLine.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "MutedBrush");
            };
            timer.Start();
        };
        board.Begin(this, true);
    }


    // ── Música ───────────────────────────────────────────────────

    /// <summary>The «📥 Biblias» button opens its menu under it on a normal click.</summary>
    private void AddBiblesMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { ContextMenu: { } menu } button)
            return;

        menu.PlacementTarget = button;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        menu.DataContext = button.DataContext;
        menu.IsOpen = true;
    }

    /// <summary>Sends the media key named in the button's Tag, as the keyboard would.</summary>
    private void MusicKey_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string name } && Enum.TryParse<MediaKey>(name, out var key))
            MediaKeys.Send(key);
    }

    // ── Lista de audios de la pestaña Música ─────────────────────

    /// <summary>
    /// A double click plays the track under the pointer. It is read on the
    /// press, not with a MouseBinding: a list row keeps the click for itself
    /// and the binding never fires.
    /// </summary>
    private void AudioList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 2 || DataContext is not MainViewModel vm || e.OriginalSource is not DependencyObject source)
            return;

        if (ItemsControl.ContainerFromElement(AudioList, source) is ListBoxItem { DataContext: AudioTrackItem track })
        {
            AudioListKeys.DoubleClick(vm, track);
            e.Handled = true;
        }
    }

    /// <summary>Enter plays the chosen audio, Supr takes it out: the part the Mac shares (AudioListKeys).</summary>
    private void AudioList_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;

        AudioListKey? key = e.Key switch
        {
            Key.Enter => AudioListKey.Enter,
            Key.Delete => AudioListKey.Delete,
            _ => null,
        };
        if (key is { } pressed && AudioListKeys.Press(vm, pressed))
            e.Handled = true;
    }

    /// <summary>The menu of an audio, filled as it opens from the shared rows (MediaMenus.Audio).</summary>
    private void AudioItem_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (sender is not FrameworkElement { ContextMenu: { } menu, DataContext: AudioTrackItem track }
            || DataContext is not MainViewModel vm)
            return;

        menu.Items.Clear();
        AddRows(menu, MediaMenus.Audio(vm, track));
    }

    /// <summary>Audio files dragged in from Explorer; anything else is refused with the "no" cursor.</summary>
    private void AudioList_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = FileDrops.AudioListTakes(DroppedFiles(e)) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void AudioList_Drop(object sender, DragEventArgs e)
    {
        if (DroppedFiles(e) is { } files && DataContext is MainViewModel vm)
            vm.AddAudioFiles(files);

        e.Handled = true;
    }

    // ── Soltar archivos en la barra de medios ────────────────────

    /// <summary>
    /// Files dragged in from Explorer. Only real files count: the slides and
    /// songs the program drags around use their own formats and must pass
    /// through untouched.
    /// </summary>
    private static string[]? DroppedFiles(DragEventArgs e) =>
        e.Data.GetDataPresent(DataFormats.FileDrop) ? e.Data.GetData(DataFormats.FileDrop) as string[] : null;

    private void MediaPanel_DragOver(object sender, DragEventArgs e)
    {
        if (!FileDrops.MediaBarTakes(DroppedFiles(e)))
            return;

        e.Effects = DragDropEffects.Copy;
        e.Handled = true;

        // A coloured border says "this is where they go" before letting go.
        MediaPanel.BorderBrush = (Brush)FindResource("AccentBrush");
        MediaPanel.BorderThickness = new Thickness(2);
    }

    private void MediaPanel_DragLeave(object sender, DragEventArgs e) => ClearMediaDropHighlight();

    private void MediaPanel_Drop(object sender, DragEventArgs e)
    {
        ClearMediaDropHighlight();
        if (DroppedFiles(e) is not { } files || DataContext is not MainViewModel vm)
            return;

        // Out of the drop itself: a PDF opens a dialog right away, and while
        // the drop has not returned Explorer, the drag source, stays frozen.
        Dispatcher.BeginInvoke(() => vm.ImportMediaFiles(files));
        e.Handled = true;
    }

    private void ClearMediaDropHighlight()
    {
        MediaPanel.ClearValue(Border.BorderBrushProperty);
        MediaPanel.ClearValue(Border.BorderThicknessProperty);
    }

    private void AddSongMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement anchor && BuildAddSongMenu(anchor) is { } menu)
            menu.IsOpen = true;
    }

    /// <summary>
    /// The ➕ Agregar menu, built but not open (the Nueva canción tutorial opens
    /// it too). Its rows are the shared <see cref="LibraryMenus.AddSong"/>.
    /// </summary>
    private ContextMenu? BuildAddSongMenu(FrameworkElement anchor) =>
        DataContext is MainViewModel vm ? MenuOf(anchor, LibraryMenus.AddSong(vm)) : null;

    /// <summary>A dimmed, bold row that names the group of entries under it.</summary>
    private static MenuItem SectionTitle(string text) =>
        new() { Header = text, IsEnabled = false, FontWeight = FontWeights.SemiBold, FontSize = 11 };

    /// <summary>Stage layouts, their editor and the screen picker, under the ▾ of the stage button.</summary>
    private void StageOptions_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm || sender is not FrameworkElement anchor)
            return;

        OpenRows(anchor, TopBarMenus.Stage(vm));
    }

    /// <summary>
    /// One click on a playlist item loads it without projecting it, so the
    /// operator can look ahead (a media item is only shown in the centre);
    /// the second press of a double click projects it. Both are taken here,
    /// before the row handles the press: left to a binding on the list, the
    /// double click never arrived, because the row marks the press as handled.
    /// </summary>
    private void PlaylistItem_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not MainViewModel vm
            || sender is not FrameworkElement { DataContext: Core.Playlists.PlaylistItem item })
            return;

        _playlistDragItem = item;
        _playlistDragStart = e.GetPosition(this);

        if (e.ClickCount == 1)
        {
            vm.OpenPlaylistItemCommand.Execute(item);
        }
        else if (e.ClickCount == 2)
        {
            _playlistDragStart = null;
            vm.ProjectPlaylistItemCommand.Execute(item);
            e.Handled = true;
        }
    }

    private Point? _playlistDragStart;
    private Core.Playlists.PlaylistItem? _playlistDragItem;

    /// <summary>A press on a row that travels a few pixels drags it to another place in the playlist.</summary>
    private void PlaylistList_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed
            || _playlistDragStart is not Point start
            || _playlistDragItem is not { } item)
            return;

        var moved = e.GetPosition(this) - start;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance * 2
            && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance * 2)
            return;

        _playlistDragStart = null;
        DragDrop.DoDragDrop(PlaylistList, new DataObject(typeof(Core.Playlists.PlaylistItem), item), DragDropEffects.Move);
        _playlistDragItem = null;
        PlaylistDropLine.Visibility = Visibility.Collapsed;
    }

    /// <summary>Double click on a found verse projects it (see the playlist for why it is taken here).</summary>
    private void BibleResultsList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 2
            || DataContext is not MainViewModel vm
            || e.OriginalSource is not DependencyObject source
            || ItemsControl.ContainerFromElement(BibleResultsList, source) is not ListBoxItem { DataContext: BibleVerseResult result })
            return;

        vm.ProjectBibleResultCommand.Execute(result);
        e.Handled = true;
    }

    /// <summary>
    /// Supr on a song (or a sermon, same list) asks to send it to the trash,
    /// like right click → Eliminar (tanda K). Only with the focus on the list:
    /// typing in the search box above, the key never gets here.
    /// </summary>
    private void SongsList_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Delete || Keyboard.Modifiers != ModifierKeys.None || e.IsRepeat
            || e.OriginalSource is not (ListBoxItem or ListBox)
            || DataContext is not MainViewModel vm
            || SongsList.SelectedItem is not Song song)
            return;

        e.Handled = true;
        var index = SongsList.SelectedIndex;
        vm.DeleteSongForCommand.Execute(song);

        // The one below takes its place, so Supr can go on down the list; if
        // the question was answered «No», the same one stays.
        if (SongsList.SelectedItem is null && SongsList.Items.Count > 0)
        {
            SongsList.SelectedIndex = Math.Min(index, SongsList.Items.Count - 1);
            if (SongsList.ItemContainerGenerator.ContainerFromIndex(SongsList.SelectedIndex) is ListBoxItem row)
                row.Focus();
        }
    }

    // ── Arrastrar canciones a la playlist ────────────────────────

    private Point? _songDragStart;
    private Song? _songDragItem;

    private void SongsList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _songDragItem = e.OriginalSource is DependencyObject source
            && ItemsControl.ContainerFromElement(SongsList, source) is ListBoxItem row
                ? row.DataContext as Song
                : null;
        _songDragStart = _songDragItem is null ? null : e.GetPosition(this);

        // The double click is taken here for the same reason as in the
        // playlist: the row handles the press before a binding on the list
        // gets to see it.
        if (e.ClickCount == 2 && _songDragItem is not null && DataContext is MainViewModel vm)
        {
            _songDragStart = null;
            vm.ProjectFirstSlideCommand.Execute(null);
            e.Handled = true;
        }
    }

    /// <summary>
    /// A press that travels a few pixels becomes a drag, so a plain click
    /// still selects the song and a double click still projects it.
    /// </summary>
    private void SongsList_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed
            || _songDragStart is not Point start
            || _songDragItem is not { } song)
            return;

        var moved = e.GetPosition(this) - start;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance * 2
            && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance * 2)
            return;

        _songDragStart = null;
        DragDrop.DoDragDrop(SongsList, new DataObject(typeof(Song), song), DragDropEffects.Copy);
        _songDragItem = null;
        PlaylistDropLine.Visibility = Visibility.Collapsed;
    }

    // ── Selección y arrastre de medios ───────────────────────────

    private Point? _mediaDragStart;
    private MediaItem? _mediaDragItem;

    private static MediaItem? CardMedia(object sender) => (sender as FrameworkElement)?.DataContext as MediaItem;

    /// <summary>
    /// A card that appears (the bar is rebuilt after almost every change)
    /// takes its picked frame from the selection, and the fill picture of the
    /// few media that have one.
    /// </summary>
    private void MediaCard_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is not Button card || card.DataContext is not MediaItem media || DataContext is not MainViewModel vm)
            return;

        MediaCardState.SetIsSelected(card, vm.MediaSelection.Contains(media.Id));
        MediaCardState.SetIsLive(card, vm.LiveMediaId == media.Id);
        if (media.FillMediaId is int fillId
            && card.Template.FindName("preview", card) is FramedMediaPreview preview)
            preview.FillMedia = media.FillsWithSelf || media.FillsWithOwnVideo ? media : vm.FindMedia(fillId);
    }

    /// <summary>
    /// The pointer rests on a card (150 ms: not just passing over): its picture
    /// is read in the background, so the click that follows finds it ready and
    /// the change of picture does not wait for the file.
    /// </summary>
    private async void MediaCard_MouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is not Button { IsMouseOver: true } card || card.DataContext is not MediaItem media)
            return;

        await Task.Delay(150);
        if (card.IsMouseOver)
            await ImageLoadCache.PrefetchAsync(media);
    }

    /// <summary>
    /// A plain click projects, as always, and leaves only this card picked.
    /// With Ctrl or Shift it only picks (adds or takes out; the stretch from
    /// the last one), the way the Explorer does.
    /// </summary>
    private void MediaCard_Click(object sender, RoutedEventArgs e)
    {
        if (CardMedia(sender) is not { } media || DataContext is not MainViewModel vm)
            return;

        var modifiers = Keyboard.Modifiers;
        if (vm.ClickMedia(media,
                ctrl: modifiers.HasFlag(ModifierKeys.Control),
                shift: modifiers.HasFlag(ModifierKeys.Shift)))
            vm.ClickMediaCard(media);
    }

    /// <summary>Right click on a card that is not picked picks only it, so the menu acts on what was clicked.</summary>
    private void MediaCard_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (CardMedia(sender) is { } media && DataContext is MainViewModel vm)
            vm.SelectMediaForMenu(media);
    }

    /// <summary>Paints the picked frame on the cards that exist right now.</summary>
    private void RefreshMediaSelectionVisuals()
    {
        if (DataContext is not MainViewModel vm)
            return;

        for (var i = 0; i < MediaCards.Items.Count; i++)
        {
            if (MediaCards.ItemContainerGenerator.ContainerFromIndex(i) is ContentPresenter holder
                && VisualTreeHelper.GetChildrenCount(holder) > 0
                && VisualTreeHelper.GetChild(holder, 0) is Button card
                && card.DataContext is MediaItem media)
                MediaCardState.SetIsSelected(card, vm.MediaSelection.Contains(media.Id));
        }
    }

    /// <summary>Marks the card of the media that is on the screen now (red border) and unmarks the rest.</summary>
    private void RefreshMediaLiveVisuals()
    {
        if (DataContext is not MainViewModel vm)
            return;

        for (var i = 0; i < MediaCards.Items.Count; i++)
        {
            if (MediaCards.ItemContainerGenerator.ContainerFromIndex(i) is ContentPresenter holder
                && VisualTreeHelper.GetChildrenCount(holder) > 0
                && VisualTreeHelper.GetChild(holder, 0) is Button card
                && card.DataContext is MediaItem media)
                MediaCardState.SetIsLive(card, vm.LiveMediaId == media.Id);
        }
    }

    private void MediaCard_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // With «Ver antes de proyectar» on, the double click on the media that
        // waits on the PREVIEW puts it on (its second click must not choose it again).
        if (e.ClickCount == 2 && CardMedia(sender) is { } twice
            && Keyboard.Modifiers == ModifierKeys.None
            && DataContext is MainViewModel vm && vm.ConfirmMedia(twice))
        {
            e.Handled = true;
            _mediaDragItem = null;
            _mediaDragStart = null;
            return;
        }

        _mediaDragItem = CardMedia(sender);
        _mediaDragStart = e.GetPosition(this);
    }

    /// <summary>
    /// A press that travels a few pixels becomes a drag, like the song list's:
    /// a plain click still applies the media. Dragging one of the picked cards
    /// takes all the picked ones; any other takes just itself. It can be
    /// dropped on the playlist (into the exact place), on another tab, or in
    /// another place of the same bar to change the order (tanda S de la 1.6.1).
    /// </summary>
    private void MediaCard_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed
            || _mediaDragStart is not Point start
            || _mediaDragItem is not { } media
            || sender is not FrameworkElement card
            || DataContext is not MainViewModel vm)
            return;

        var moved = e.GetPosition(this) - start;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance * 2
            && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance * 2)
            return;

        _mediaDragStart = null;
        var data = new DataObject(typeof(MediaItem), media);
        data.SetData(typeof(MediaItem[]), vm.MediaTargets(media).ToArray());

        // Inside the bar: a copy of the card under the mouse and a bar in the
        // gap where it will land, like the slides grid.
        var layer = AdornerLayer.GetAdornerLayer(MediaScroll);
        _mediaDragAdorner = new SlideDragAdorner(MediaScroll, card, (Brush)FindResource("AccentBrush"));
        layer?.Add(_mediaDragAdorner);
        card.Opacity = 0.35;
        try
        {
            DragDrop.DoDragDrop(card, data, DragDropEffects.Copy | DragDropEffects.Move);
        }
        finally
        {
            card.Opacity = 1;
            layer?.Remove(_mediaDragAdorner);
            _mediaDragAdorner = null;
            _mediaDragItem = null;
            PlaylistDropLine.Visibility = Visibility.Collapsed;
            ClearTabDropHighlights();
        }
    }

    private SlideDragAdorner? _mediaDragAdorner;

    /// <summary>
    /// The cards being dragged when they all belong to the tab that is open:
    /// only then can they be dropped in another place of the bar. Files from
    /// Explorer are left to <see cref="MediaPanel_DragOver"/>.
    /// </summary>
    private IReadOnlyList<MediaItem>? MediaReorderDrag(DragEventArgs e) =>
        DataContext is MainViewModel vm
        && DraggedMediaList(e) is { Count: > 0 } media
        && media.All(m => string.Equals(m.Category, vm.SelectedMediaTab, StringComparison.OrdinalIgnoreCase))
            ? media
            : null;

    private void MediaScroll_DragOver(object sender, DragEventArgs e)
    {
        if (MediaReorderDrag(e) is null)
        {
            _mediaDragAdorner?.Update(null, null);
            return;
        }

        e.Handled = true;
        e.Effects = DragDropEffects.Move;
        var pointer = e.GetPosition(MediaScroll);
        _mediaDragAdorner?.Update(pointer, MediaDropGap(e)?.Bar);

        // Near the top or bottom edge the bar scrolls, so a card can be carried
        // to a place that is not in sight.
        const double edge = 28;
        if (pointer.Y < edge)
            MediaScroll.ScrollToVerticalOffset(MediaScroll.VerticalOffset - 10);
        else if (pointer.Y > MediaScroll.ActualHeight - edge)
            MediaScroll.ScrollToVerticalOffset(MediaScroll.VerticalOffset + 10);
    }

    private void MediaScroll_DragLeave(object sender, DragEventArgs e) =>
        _mediaDragAdorner?.Update(null, null);

    private void MediaScroll_Drop(object sender, DragEventArgs e)
    {
        _mediaDragAdorner?.Update(null, null);
        if (MediaReorderDrag(e) is not { } media)
            return;

        e.Handled = true;
        if (DataContext is MainViewModel vm && MediaDropGap(e) is { } gap)
            vm.MoveMediaWithinTab(media, gap.Index);
    }

    /// <summary>
    /// The gap the dragged cards would fall into: before the card under the
    /// pointer on its left half, after it on the right half, after the last
    /// card on empty space. Also where to draw the bar that marks it, in the
    /// bar's scroll viewer coordinates.
    /// </summary>
    private (int Index, Rect Bar)? MediaDropGap(DragEventArgs e)
    {
        var count = MediaCards.Items.Count;
        if (count == 0)
            return null;

        var index = count - 1;
        var after = true;
        if (e.OriginalSource is DependencyObject source
            && ItemsControl.ContainerFromElement(MediaCards, source) is FrameworkElement hovered)
        {
            index = MediaCards.ItemContainerGenerator.IndexFromContainer(hovered);
            after = e.GetPosition(hovered).X > hovered.ActualWidth / 2;
        }

        if (index < 0 || MediaCards.ItemContainerGenerator.ContainerFromIndex(index) is not FrameworkElement container)
            return null;

        // The cards carry a 6 px side margin, so the edge of the container is
        // the middle of the gap between two cards.
        var topLeft = container.TranslatePoint(new Point(0, 0), MediaScroll);
        var x = after ? topLeft.X + container.ActualWidth : topLeft.X;
        var bar = new Rect(x - 2, topLeft.Y + 4, 4, Math.Max(0, container.ActualHeight - 8));
        return (after ? index + 1 : index, bar);
    }

    /// <summary>Ctrl+A, Supr and Esc on the bar, once the focus is on one of its cards (or its empty space).</summary>
    private void MediaPanel_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel vm || e.OriginalSource is TextBox)
            return;

        MediaBarKey? key = e.Key switch
        {
            Key.A when Keyboard.Modifiers == ModifierKeys.Control => MediaBarKey.SelectAll,
            Key.Delete => MediaBarKey.Delete,
            Key.Escape => MediaBarKey.Escape,
            _ => null,
        };
        if (key is { } pressed && MediaBarKeys.Press(vm, pressed))
            e.Handled = true;
    }

    // ── El menú de clic derecho de las tarjetas ──────────────────

    /// <summary>
    /// Fills the one shared menu for the card about to open it, with the rows
    /// of the shared part (the Mac builds its menu from the same rows): the
    /// words say how many it acts on, and each row shows only where it makes
    /// sense for that media.
    /// </summary>
    private void MediaCard_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (sender is not FrameworkElement { ContextMenu: { } menu, DataContext: MediaItem media }
            || DataContext is not MainViewModel vm)
            return;

        menu.Items.Clear();
        AddRows(menu, MediaMenus.Card(vm, media));
    }

    /// <summary>
    /// «Reiniciar el sonido»: the escape hatch for when Windows' audio device
    /// changed and nothing is heard even though the automatic reopening ran
    /// (or did not notice).
    /// </summary>
    private void Transitions_Click(object sender, RoutedEventArgs e) => OpenTransitions(this);

    private Views.MultiviewWindow? _multiview;

    /// <summary>
    /// Ver → Multivista and the ⧉ of the box (tanda 10): one window with the
    /// congregation's screen, the stage and the stream. A second request
    /// brings the open one forward.
    /// </summary>
    private void OpenMultiview(MainViewModel vm)
    {
        if (_settings is null)
            return;

        if (_multiview is { } open)
        {
            if (open.WindowState == WindowState.Minimized)
                open.WindowState = WindowState.Normal;
            open.Activate();
            return;
        }

        if (_settings is null)
            return;

        _multiview = new Views.MultiviewWindow(_settings.Store) { Owner = this, DataContext = vm };
        vm.PropertyChanged += OnChanged;
        _multiview.Closed += (_, _) =>
        {
            vm.PropertyChanged -= OnChanged;
            _multiview = null;
            vm.IsMultiviewOpen = false;
        };
        vm.IsMultiviewOpen = true;
        _multiview.Show();
        KeepInSight();

        // The output or the stage may be turned on over it, or be there already.
        void OnChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(MainViewModel.IsProjecting) or nameof(MainViewModel.IsStageVisible)
                or nameof(MainViewModel.SelectedDisplay) or nameof(MainViewModel.SelectedStageDisplay))
                KeepInSight();
        }

        void KeepInSight()
        {
            var covered = new List<Core.Displays.DisplayInfo>();
            if (vm.IsProjecting && vm.SelectedDisplay is { BroadcastOnly: false, Floating: false } output)
                covered.Add(output.Info);
            if (vm.IsStageVisible && vm.SelectedStageDisplay is { } stage)
                covered.Add(stage.Info);
            if (covered.Count > 0)
                _multiview?.ComeOutFrom(covered, this);
        }
    }

    /// <summary>Opens the transitions window over <paramref name="owner"/> (the menu and the Ajustes window share it).</summary>
    internal void OpenTransitions(Window owner)
    {
        _openTransitions?.Invoke(owner);
    }

    private IPixabayWindow? _pixabay;

    /// <summary>Who opens «Buscar fondos en Pixabay» (App.xaml.cs hands it over).</summary>
    internal void AttachPixabay(IPixabayWindow pixabay) => _pixabay = pixabay;

    /// <summary>«Buscar fondos en Pixabay»: one window, beside this one, that keeps its results.</summary>
    private void Pixabay_Click(object sender, RoutedEventArgs e) => _pixabay?.Show();

    private Views.ListeningWindow? _listeningWindow;

    private void Listening_Click(object sender, RoutedEventArgs e) => OpenListening();

    /// <summary>
    /// «Seguir la canción (beta)»: its window stays beside this one (it is
    /// not modal), so the operator sees what the program hears while working.
    /// </summary>
    internal void OpenListening()
    {
        if (DataContext is not Presentation.ViewModels.MainViewModel { IsListeningAvailable: true })
            return;

        if (DataContext is not MainViewModel vm)
            return;

        if (_listeningWindow is { IsLoaded: true })
        {
            _listeningWindow.Activate();
            return;
        }

        _listeningWindow = new Views.ListeningWindow(vm) { Owner = this };
        _listeningWindow.Closed += (_, _) => _listeningWindow = null;
        _listeningWindow.Show();
    }

    private void RestartSound_Click(object sender, RoutedEventArgs e) => RestartSound();

    public void RestartSound() => (DataContext as MainViewModel)?.RestartSound();

    string? Views.ISettingsHost.PickColor(string current) => Services.ColorPickerHelper.Pick(current);

    void Views.ISettingsHost.OpenTransitions(Window owner) => OpenTransitions(owner);

    void Views.ISettingsHost.OpenListening() => OpenListening();

    /// <summary>Ctrl+, and Archivo → «Ajustes…».</summary>
    private void Settings_Click(object sender, RoutedEventArgs e) => OpenSettings();

    private void OpenSettings()
    {
        if (_settingsWindow is { IsLoaded: true })
        {
            _settingsWindow.Activate();
            return;
        }

        // Not modal: it is a place to look around while the service goes on.
        _settingsWindow = new Views.SettingsWindow(this) { Owner = this, DataContext = DataContext };
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
    }

    private Views.SettingsWindow? _settingsWindow;

    // ── Rectángulo de selección en el espacio vacío ──────────────

    /// <summary>
    /// Which cards the rectangle picks, and when a press clears what was
    /// picked: the part the Mac shares (<see cref="Presentation.Services.MediaBand"/>).
    /// </summary>
    private readonly Presentation.Services.MediaBand _band = new(
        Math.Max(SystemParameters.MinimumHorizontalDragDistance, SystemParameters.MinimumVerticalDragDistance));

    private bool IsInsideCardOrScrollBar(DependencyObject? source)
    {
        while (source is not null && !ReferenceEquals(source, MediaScroll))
        {
            if (source is System.Windows.Controls.Primitives.ButtonBase or System.Windows.Controls.Primitives.ScrollBar)
                return true;
            source = source is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
        }

        return false;
    }

    /// <summary>
    /// A press on the empty space starts a rectangle. Released without moving
    /// it clears the selection, like clicking the blank part of an Explorer
    /// window; Ctrl keeps what was picked and adds to it.
    /// </summary>
    private void MediaScroll_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source || IsInsideCardOrScrollBar(source)
            || DataContext is not MainViewModel vm)
            return;

        MediaScroll.Focus();
        var at = e.GetPosition(MediaCards);
        _band.Press(at.X, at.Y, Keyboard.Modifiers.HasFlag(ModifierKeys.Control), vm.SelectedMedia);
        MediaScroll.CaptureMouse();
        e.Handled = true;
    }

    private void MediaScroll_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!_band.IsPressed || !MediaScroll.IsMouseCaptured || DataContext is not MainViewModel vm)
            return;

        var now = e.GetPosition(MediaCards);
        var (pick, rectangle) = _band.Move(now.X, now.Y, MediaCardBoxes);
        if (pick is not null)
            vm.SelectMediaIn(pick, additive: false);
        if (rectangle is not { } box)
            return;

        // Drawn in the scroll's own coordinates, so it follows the content
        // when the bar is scrolled and is cut at the edges of what is visible.
        var topLeft = MediaCards.TranslatePoint(new Point(box.Left, box.Top), MediaScroll);
        var bottomRight = MediaCards.TranslatePoint(new Point(box.Left + box.Width, box.Top + box.Height), MediaScroll);
        var left = Math.Max(0, topLeft.X);
        var top = Math.Max(0, topLeft.Y);
        var right = Math.Min(MediaScroll.ActualWidth, bottomRight.X);
        var bottom = Math.Min(MediaScroll.ActualHeight, bottomRight.Y);
        if (right > left && bottom > top)
        {
            MediaBand.Margin = new Thickness(left, top, 0, 0);
            MediaBand.Width = right - left;
            MediaBand.Height = bottom - top;
            MediaBand.Visibility = Visibility.Visible;
        }
        else
        {
            MediaBand.Visibility = Visibility.Collapsed;
        }
    }

    private void MediaScroll_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_band.IsPressed)
            return;

        var clears = _band.Release();
        MediaScroll.ReleaseMouseCapture();

        if (clears && DataContext is MainViewModel vm)
            vm.ClearMediaSelection();
    }

    private void MediaScroll_LostMouseCapture(object sender, MouseEventArgs e)
    {
        _band.Cancel();
        MediaBand.Visibility = Visibility.Collapsed;
    }

    /// <summary>
    /// Where every card is, taken once when the rectangle starts: it is
    /// compared with these on each move instead of asking the layout again.
    /// </summary>
    private IReadOnlyList<(MediaItem Item, SlideBox Box)> MediaCardBoxes()
    {
        var cards = new List<(MediaItem, SlideBox)>();
        for (var i = 0; i < MediaCards.Items.Count; i++)
        {
            if (MediaCards.Items[i] is MediaItem item
                && MediaCards.ItemContainerGenerator.ContainerFromIndex(i) is FrameworkElement holder)
            {
                var origin = holder.TranslatePoint(new Point(0, 0), MediaCards);
                cards.Add((item, new SlideBox(origin.X, origin.Y, holder.RenderSize.Width, holder.RenderSize.Height)));
            }
        }

        return cards;
    }

    private static MediaItem? DraggedMedia(DragEventArgs e) =>
        e.Data.GetDataPresent(typeof(MediaItem)) ? e.Data.GetData(typeof(MediaItem)) as MediaItem : null;

    /// <summary>Everything the drag carries: the picked ones when several were dragged, in the bar's order.</summary>
    private static IReadOnlyList<MediaItem> DraggedMediaList(DragEventArgs e) =>
        e.Data.GetDataPresent(typeof(MediaItem[])) && e.Data.GetData(typeof(MediaItem[])) is MediaItem[] { Length: > 0 } many
            ? many
            : DraggedMedia(e) is { } one ? [one] : [];

    /// <summary>The tab a dragged media is over is lit up; the one it came from can't take it.</summary>
    private void MediaTab_DragOver(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (sender is not ListBoxItem { DataContext: string tab } row
            || DraggedMediaList(e).All(m => string.Equals(m.Category, tab, StringComparison.OrdinalIgnoreCase)))
        {
            e.Effects = DragDropEffects.None;
            if (sender is ListBoxItem other)
                other.ClearValue(TagProperty);
            return;
        }

        e.Effects = DragDropEffects.Move;
        row.Tag = "drop";
    }

    private void MediaTab_DragLeave(object sender, DragEventArgs e)
    {
        if (sender is ListBoxItem row)
            row.ClearValue(TagProperty);
    }

    private void MediaTab_Drop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (sender is not ListBoxItem { DataContext: string tab } row)
            return;

        row.ClearValue(TagProperty);
        if (DataContext is MainViewModel vm && DraggedMediaList(e) is { Count: > 0 } media)
            vm.MoveMediaToTab(media, tab);
    }

    // ── Clic derecho sobre una pestaña de medios ─────────────────

    /// <summary>
    /// Gives a tab its menu when its row appears. It is set here and not in
    /// the XAML because a Click inside a style setter breaks the loading of
    /// the window. Its rows come from the shared part when it opens.
    /// </summary>
    private void MediaTab_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is not ListBoxItem tabItem || tabItem.ContextMenu is not null)
            return;

        tabItem.ContextMenu = new ContextMenu();
        tabItem.ContextMenuOpening += MediaTab_ContextMenuOpening;
    }

    /// <summary>
    /// The wording follows the state of the tab at the moment of opening: it
    /// can change from «Configurar…» or from these very rows (the Mac builds
    /// its menu from the same rows).
    /// </summary>
    private void MediaTab_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (sender is not ListBoxItem { ContextMenu: { } menu, DataContext: string tab }
            || DataContext is not MainViewModel vm)
            return;

        menu.Items.Clear();
        AddRows(menu, MediaMenus.Tab(vm, tab));
    }

    private void ClearTabDropHighlights()
    {
        for (var i = 0; i < MediaTabsList.Items.Count; i++)
            if (MediaTabsList.ItemContainerGenerator.ContainerFromIndex(i) is ListBoxItem row)
                row.ClearValue(TagProperty);
    }

    private void PlaylistBody_DragOver(object sender, DragEventArgs e)
    {
        e.Handled = true;
        var reordering = e.Data.GetDataPresent(typeof(Core.Playlists.PlaylistItem));
        if (!reordering && !e.Data.GetDataPresent(typeof(Song)) && DraggedMedia(e) is null)
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        e.Effects = reordering ? DragDropEffects.Move : DragDropEffects.Copy;
        var (_, lineY) = PlaylistDropPoint(e);
        PlaylistDropLine.Margin = new Thickness(10, PlaylistGestures.DropLineTop(lineY), 10, 0);
        PlaylistDropLine.Visibility = Visibility.Visible;
    }

    private void PlaylistBody_DragLeave(object sender, DragEventArgs e)
    {
        // Leaving for a child (a row) also raises DragLeave: only hide the
        // line when the pointer really left the playlist.
        var position = e.GetPosition(PlaylistBody);
        if (position.X < 0 || position.Y < 0
            || position.X > PlaylistBody.ActualWidth || position.Y > PlaylistBody.ActualHeight)
            PlaylistDropLine.Visibility = Visibility.Collapsed;
    }

    private void PlaylistBody_Drop(object sender, DragEventArgs e)
    {
        PlaylistDropLine.Visibility = Visibility.Collapsed;
        e.Handled = true;
        if (DataContext is not MainViewModel vm)
            return;

        var (index, _) = PlaylistDropPoint(e);
        if (e.Data.GetData(typeof(Core.Playlists.PlaylistItem)) is Core.Playlists.PlaylistItem moving)
            vm.MovePlaylistItemBefore(moving, index);
        else if (e.Data.GetData(typeof(Song)) is Song song)
            vm.InsertSongInPlaylist(song, index);
        else if (DraggedMediaList(e) is { Count: > 0 } media)
            vm.InsertMediaInPlaylist(media, index);
    }

    /// <summary>
    /// Where a drop lands (<see cref="PlaylistGestures.DropPoint"/>), with the
    /// rows as they are within the playlist.
    /// </summary>
    private (int Index, double LineY) PlaylistDropPoint(DragEventArgs e)
    {
        var rows = Enumerable.Range(0, PlaylistList.Items.Count)
            .Select(i => PlaylistList.ItemContainerGenerator.ContainerFromIndex(i) is ListBoxItem { IsVisible: true } row
                ? (row.TranslatePoint(new Point(0, 0), PlaylistBody).Y, row.ActualHeight)
                : ((double Top, double Height)?)null)
            .ToList();

        return PlaylistGestures.DropPoint(rows, e.GetPosition(PlaylistBody).Y);
    }

    /// <summary>
    /// Supr takes the selected item off the playlist and selects the one that
    /// took its place, so a few presses clear several in a row.
    /// </summary>
    private void PlaylistList_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Delete
            || DataContext is not MainViewModel vm
            || PlaylistList.SelectedItem is not Core.Playlists.PlaylistItem item)
            return;

        var index = PlaylistList.SelectedIndex;
        vm.RemovePlaylistItemCommand.Execute(item);
        e.Handled = true;

        if (PlaylistList.Items.Count == 0)
            return;

        PlaylistList.SelectedIndex = PlaylistGestures.SelectedAfterRemoving(index, PlaylistList.Items.Count);

        // Saving rebuilds the list, so the keyboard focus has to be put back
        // on the new row once it exists.
        Dispatcher.InvokeAsync(() =>
        {
            if (PlaylistList.ItemContainerGenerator.ContainerFromIndex(PlaylistList.SelectedIndex) is ListBoxItem row)
                row.Focus();
        }, DispatcherPriority.Background);
    }

    /// <summary>
    /// Enter on a half-typed book writes its full name into the box; putting
    /// the caret after it lets the operator type the chapter straight on.
    /// </summary>
    private void BibleQueryBox_KeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            BibleQueryBox.CaretIndex = BibleQueryBox.Text.Length;
    }

    // ── Historial de versículos (🕘 junto a la caja de la Biblia) ──

    private DateTime _historyClosedAt = DateTime.MinValue;

    private void BibleQueryRow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!e.WidthChanged)
            return;

        BibleHistoryButton.Content = MainLayout.BibleHistoryLabel(e.NewSize.Width);
    }

    /// <summary>With a narrow panel «➕ Agregar» becomes «➕», so the buttons leave room for the title.</summary>
    private void SongsHeaderRow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!e.WidthChanged)
            return;

        SongsAddButton.Content = e.NewSize.Width >= MainLayout.SongsAddWordWidth ? "➕ Agregar" : "➕";
    }

    private void BibleHistoryButton_Click(object sender, RoutedEventArgs e)
    {
        // A popup that does not stay open closes on the mouse press that is
        // about to click this button; without the check the click opened it
        // again at once and the button could never close it.
        if (DateTime.UtcNow - _historyClosedAt < TimeSpan.FromMilliseconds(250))
            return;

        BibleHistoryPopup.IsOpen = true;
    }

    /// <summary>↓ in the empty box opens the history, as a list of what was projected comes to hand there.</summary>
    private void BibleQueryBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Enter is the box's own shortcut (ProjectReferenceCommand); ↓ is read here.
        if (e.Key != Key.Down || DataContext is not MainViewModel vm
            || vm.PressBibleQueryKey(BibleBoxKey.Down, Keyboard.Modifiers == ModifierKeys.None) != BibleBoxAction.OpenHistory)
            return;

        BibleHistoryPopup.IsOpen = true;
        e.Handled = true;
    }

    /// <summary>Opens with the newest entry ready: arrows move, Enter projects.</summary>
    private void BibleHistoryPopup_Opened(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(() =>
        {
            if (HistoryListBox.Items.Count == 0)
                return;

            if (HistoryListBox.SelectedIndex < 0)
                HistoryListBox.SelectedIndex = 0;

            HistoryListBox.UpdateLayout();
            if (HistoryListBox.ItemContainerGenerator.ContainerFromIndex(HistoryListBox.SelectedIndex) is ListBoxItem row)
                row.Focus();
        }, DispatcherPriority.Input);

    private void BibleHistoryPopup_Closed(object? sender, EventArgs e) => _historyClosedAt = DateTime.UtcNow;

    private void BibleHistoryPopup_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            BibleHistoryPopup.IsOpen = false;
            BibleQueryBox.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter
            && HistoryListBox.SelectedItem is BibleHistoryEntry entry
            && DataContext is MainViewModel vm)
        {
            BibleHistoryPopup.IsOpen = false;
            vm.ProjectHistoryEntryCommand.Execute(entry);
            e.Handled = true;
        }
    }

    /// <summary>
    /// One click loads the chapter and marks the verse; a double click
    /// projects it. The double click is taken here (not a MouseBinding) for
    /// the same reason as in the other lists.
    /// </summary>
    private void HistoryListBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not MainViewModel vm
            || e.OriginalSource is not DependencyObject source
            || ItemsControl.ContainerFromElement(HistoryListBox, source) is not ListBoxItem { DataContext: BibleHistoryEntry entry })
            return;

        if (e.ClickCount == 2)
        {
            BibleHistoryPopup.IsOpen = false;
            vm.ProjectHistoryEntryCommand.Execute(entry);
            e.Handled = true;
        }
        else
        {
            vm.OpenHistoryEntryCommand.Execute(entry);
        }
    }

    /// <summary>A click puts the caret somewhere: the arrows are for the text again.</summary>
    private void BibleQueryBox_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.ArrowsDriveSlidesFromSearch = false;
    }

    // ── La cajita del ➕ Playlist de la Biblia ───────────────────

    /// <summary>The box opens ready to type: the proposal is selected, so typing replaces it.</summary>
    private void AddPassagePopup_Opened(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(() =>
        {
            Keyboard.Focus(AddPassageBox);
            AddPassageBox.SelectAll();
        }, DispatcherPriority.Input);

    private void AddPassagePopup_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
            return;

        AddPassagePopup.IsOpen = false;
        e.Handled = true;
    }

    private void AddPassageCancel_Click(object sender, RoutedEventArgs e) => AddPassagePopup.IsOpen = false;

    // ── Resaltar señalando el Live ───────────────────────────────

    private Point? _liveHighlightStart;

    private void LiveView_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _liveHighlightStart = e.GetPosition(LiveView.SlideView);
        LiveView.CaptureMouse();
        e.Handled = true;
    }

    /// <summary>
    /// While the button is down the swept words show as selected on the Live
    /// preview only, like in a text box; the screen waits for the release.
    /// </summary>
    private void LiveView_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_liveHighlightStart is Point start && e.LeftButton == MouseButtonState.Pressed)
            LiveView.SlideView.ShowSelection(start, e.GetPosition(LiveView.SlideView));
    }

    /// <summary>
    /// Pointing at the words on the Live preview highlights them on the
    /// screen: a click takes the word, a drag the phrase, and only that
    /// appearance is marked. With Shift the mark joins the earlier ones;
    /// pointing at what is already highlighted takes it off again.
    /// </summary>
    private void LiveView_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        LiveView.ReleaseMouseCapture();
        LiveView.SlideView.ClearSelection();
        if (_liveHighlightStart is not Point start || DataContext is not MainViewModel vm)
            return;
        _liveHighlightStart = null;

        var phrase = LiveView.SlideView.PhraseBetween(start, e.GetPosition(LiveView.SlideView));
        if (phrase is not { } mark)
            return;

        vm.MarkOnLive(mark, addToOthers: (Keyboard.Modifiers & ModifierKeys.Shift) != 0);
        e.Handled = true;
    }

    // ── Reordenar diapositivas arrastrando ───────────────────────

    private Point? _slideDragStart;
    private SlideItemViewModel? _slideDragItem;
    private SlideDragAdorner? _slideDragAdorner;

    private void SlideCard_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _slideDragItem = (sender as FrameworkElement)?.DataContext as SlideItemViewModel;

        // «Ver antes de proyectar»: the second click of a double click projects.
        if (e.ClickCount == 2 && _slideDragItem is { } twice
            && DataContext is MainViewModel vm && vm.ConfirmSlide(twice))
        {
            _slideDragItem = null;
            _slideDragStart = null;
            e.Handled = true;
            return;
        }

        _slideDragStart = e.GetPosition(this);
    }

    /// <summary>
    /// A press that travels a few pixels becomes a drag. Until then it is an
    /// ordinary click, which projects the slide on release; once the drag
    /// takes the mouse, the button never sees its release and doesn't fire.
    /// While it lasts, a copy of the card follows the mouse and the card
    /// itself fades in its place.
    /// </summary>
    private void SlideCard_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed
            || _slideDragStart is not Point start
            || _slideDragItem is not { } item
            || sender is not FrameworkElement card
            || DataContext is not MainViewModel vm
            || !vm.IsSongSlide(item))
            return;

        var moved = e.GetPosition(this) - start;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance * 2
            && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance * 2)
            return;

        _slideDragStart = null;

        // The order is locked (🔒): nothing moves; the bar says how to unlock it
        // and the lock blinks so it is found.
        if (!vm.CanMoveSlide(item))
        {
            // Letting go must not project the slide: it was a drag, not a click.
            card.ReleaseMouseCapture();
            vm.TellSlidesOrderIsLocked();
            BlinkSlidesLock();
            return;
        }

        var layer = AdornerLayer.GetAdornerLayer(SlidesScroll);
        _slideDragAdorner = new SlideDragAdorner(SlidesScroll, card, (Brush)FindResource("AccentBrush"));
        layer?.Add(_slideDragAdorner);
        card.Opacity = SlideGestures.CarriedCardOpacity;

        try
        {
            DragDrop.DoDragDrop(card, new DataObject(typeof(SlideItemViewModel), item), DragDropEffects.Move);
        }
        finally
        {
            card.Opacity = 1;
            layer?.Remove(_slideDragAdorner);
            _slideDragAdorner = null;
            _slideDragItem = null;
        }
    }

    /// <summary>«🖼 Fondo» over the slides: the song's own background.</summary>
    private void SongBackgroundButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is FrameworkElement anchor)
            OpenRows(anchor, LibraryMenus.SongBackground(vm, () =>
            {
                if (vm.SongForBackground is not { } song)
                    return;
                var forWhat = song.IsSermon ? $"el sermón «{song.Title}»" : $"la canción «{song.Title}»";
                if (PickFill(forWhat, vm.SongFill, vm.SongTextColor) is { } fill)
                    vm.SetSongFill(fill);
            }));
    }

    /// <summary>The button «🖼 Biblia: …» over the slides: the Bible's own background.</summary>
    private void BibleBackgroundButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is FrameworkElement anchor)
            OpenRows(anchor, LibraryMenus.BibleBackground(vm, () =>
            {
                if (PickFill("la Biblia", vm.BibleFill, vm.BibleTextColor) is { } fill)
                    vm.SetBibleFill(fill);
            }));
    }

    /// <summary>The colour or gradient picker; null when it was closed without choosing.</summary>
    private Core.Themes.BackgroundFill? PickFill(string forWhat, Core.Themes.BackgroundFill? current, string? textColor)
    {
        var window = new Views.BackgroundFillWindow(forWhat, current, textColor) { Owner = this };
        return window.ShowDialog() == true ? window.Fill : null;
    }

    private void GridHeader_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.WidthChanged)
            PlaceBibleGridTools();
    }

    private void BibleGridTools_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e) =>
        Dispatcher.BeginInvoke(PlaceBibleGridTools, System.Windows.Threading.DispatcherPriority.Loaded);

    /// <summary>
    /// The Bible's controls sit at the right of the bar over the slides; when
    /// they would crowd the title out, they take a row of their own under it.
    /// </summary>
    private void PlaceBibleGridTools()
    {
        if (!BibleGridTools.IsVisible)
            return;

        // What they would take in one line.
        var wanted = BibleGridTools.Children.OfType<FrameworkElement>().Sum(child =>
        {
            child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return child.DesiredSize.Width;
        });
        var dock = MainLayout.BibleToolsGoBelowTitle(GridHeader.ActualWidth, wanted) ? Dock.Bottom : Dock.Right;
        if (DockPanel.GetDock(BibleGridTools) == dock)
            return;

        DockPanel.SetDock(BibleGridTools, dock);
        BibleGridTools.Margin = new Thickness(0, dock == Dock.Bottom ? 6 : 0, 0, 0);
    }

    /// <summary>The little box with a background's picture in the «choose a background» menus.</summary>
    internal static FrameworkElement ChoiceThumbnail(Image picture, bool isVideo)
    {
        var content = new Grid { ClipToBounds = true };
        content.Children.Add(picture);
        if (isVideo)
        {
            // A video shows one still frame: the mark tells it apart from a picture.
            content.Children.Add(new Border
            {
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(170, 0, 0, 0)),
                CornerRadius = new CornerRadius(2),
                Padding = new Thickness(3, 0, 3, 0),
                Margin = new Thickness(2),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Child = new TextBlock { Text = "▶", FontSize = 9, Foreground = System.Windows.Media.Brushes.White },
            });
        }

        return new Border
        {
            Width = 80,
            Height = 45,
            Margin = new Thickness(0, 2, 8, 2),
            Background = System.Windows.Media.Brushes.Black,
            Child = content,
        };
    }

    /// <summary>«Elegir…» of a name plate: the rows of <see cref="NamePlateMenus.Image"/>.</summary>
    private void ChooseNamePlateImage_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is FrameworkElement anchor)
            OpenRows(anchor, NamePlateMenus.Image(vm));
    }

    /// <summary>Double click on a saved name plate: it goes on the screen.</summary>
    private void SavedPlatesList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel vm && SavedPlateUnder(e.OriginalSource) is { } plate)
            vm.ShowSavedNamePlateCommand.Execute(plate);
    }

    /// <summary>
    /// The saved plate under the mouse; null off the list's rows and on their
    /// buttons (two quick clicks on ✏ must not put the plate on the screen).
    /// </summary>
    /// <summary>The fields are at the top of the «Placas» scroll: ✏ brings them into sight.</summary>
    private void EditSavedPlate_Click(object sender, RoutedEventArgs e) => PlatesScroll.ScrollToTop();

    private EcclesiaCast.Core.Presentation.NamePlate? SavedPlateUnder(object source)
    {
        for (var node = source as DependencyObject; node is not null && node != SavedPlatesList; node = ParentOf(node))
        {
            if (node is System.Windows.Controls.Primitives.ButtonBase or System.Windows.Controls.Primitives.ScrollBar)
                return null;
            if (node is ListBoxItem { DataContext: EcclesiaCast.Core.Presentation.NamePlate plate })
                return plate;
        }

        return null;

        static DependencyObject? ParentOf(DependencyObject node) =>
            node is System.Windows.Media.Visual
                ? System.Windows.Media.VisualTreeHelper.GetParent(node)
                : LogicalTreeHelper.GetParent(node);
    }

    // ── Ordenar las placas arrastrando ───────────────────────────

    private Point? _plateDragStart;
    private EcclesiaCast.Core.Presentation.NamePlate? _plateDragItem;

    private void SavedPlatesList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _plateDragItem = SavedPlateUnder(e.OriginalSource);
        _plateDragStart = _plateDragItem is null ? null : e.GetPosition(this);
    }

    private void SavedPlatesList_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            _plateDragStart = null;
            return;
        }

        if (_plateDragStart is not Point start || _plateDragItem is not { } plate)
            return;

        var moved = e.GetPosition(this) - start;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance * 2
            && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance * 2)
            return;

        _plateDragStart = null;
        DragDrop.DoDragDrop(SavedPlatesList,
            new DataObject(typeof(EcclesiaCast.Core.Presentation.NamePlate), plate), DragDropEffects.Move);
    }

    private void SavedPlatesList_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(typeof(EcclesiaCast.Core.Presentation.NamePlate))
            ? DragDropEffects.Move
            : DragDropEffects.None;
        e.Handled = true;
    }

    /// <summary>Dropped on a plate it takes its place; below the last one it goes to the end.</summary>
    private void SavedPlatesList_Drop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (DataContext is not MainViewModel vm
            || e.Data.GetData(typeof(EcclesiaCast.Core.Presentation.NamePlate)) is not EcclesiaCast.Core.Presentation.NamePlate plate)
            return;

        var target = e.OriginalSource is DependencyObject source
            ? ItemsControl.ContainerFromElement(SavedPlatesList, source) as ListBoxItem
            : null;
        var index = target?.DataContext is EcclesiaCast.Core.Presentation.NamePlate over
            ? vm.SavedNamePlates.IndexOf(over)
            : vm.SavedNamePlates.Count - 1;
        vm.MoveSavedNamePlate(plate, index);
    }

    /// <summary>Two quick blinks of the lock, to show where it is.</summary>
    private void BlinkSlidesLock()
    {
        var blink = new System.Windows.Media.Animation.DoubleAnimation(1, 0.25, TimeSpan.FromMilliseconds(180))
        {
            AutoReverse = true,
            RepeatBehavior = new System.Windows.Media.Animation.RepeatBehavior(2),
        };
        SlidesLockButton.BeginAnimation(OpacityProperty, blink);
    }

    // ── Buscar en la letra ───────────────────────────────────────

    /// <summary>
    /// What each key does is LyricsSearchKeys'. Taken here, on the way down, so
    /// F3 (Logo) and the arrows do not reach the window while typing.
    /// </summary>
    private void LyricsSearchBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;

        LyricsSearchKey? key = e.Key switch
        {
            Key.Enter => LyricsSearchKey.Enter,
            Key.Down => LyricsSearchKey.Down,
            Key.Up => LyricsSearchKey.Up,
            Key.F3 => LyricsSearchKey.F3,
            Key.Escape => LyricsSearchKey.Escape,
            _ => null,
        };
        if (key is { } pressed && vm.PressLyricsSearchKey(
                pressed, Keyboard.Modifiers == ModifierKeys.None, Keyboard.Modifiers == ModifierKeys.Shift))
            e.Handled = true;
    }

    /// <summary>Scrolls the grid so the slide found is in sight.</summary>
    private void BringSlideIntoView(SlideItemViewModel slide) =>
        Dispatcher.BeginInvoke(() =>
        {
            if (SlideGrid.ItemContainerGenerator.ContainerFromItem(slide) is FrameworkElement card)
                card.BringIntoView();
        }, System.Windows.Threading.DispatcherPriority.Loaded);

    /// <summary>
    /// After moving, duplicating or deleting a slide the grid is built again:
    /// the card moved (or the one beside the deleted one) is brought into
    /// sight and takes the keyboard focus, so Supr, Enter or another drag go
    /// on from there instead of from the first slide.
    /// </summary>
    private void FocusSlideCard(SlideItemViewModel slide) =>
        Dispatcher.BeginInvoke(() =>
        {
            if (SlideGrid.ItemContainerGenerator.ContainerFromItem(slide) is not FrameworkElement container)
                return;

            container.BringIntoView();
            if (FindCardButton(container) is { } card)
                card.Focus();
        }, System.Windows.Threading.DispatcherPriority.Loaded);

    private static System.Windows.Controls.Button? FindCardButton(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is System.Windows.Controls.Button { DataContext: SlideItemViewModel } button)
                return button;
            if (FindCardButton(child) is { } found)
                return found;
        }

        return null;
    }

    /// <summary>
    /// Supr on a card of a song or a sermon deletes that slide. Only from the
    /// card itself: while typing in a box the key never reaches here, and a
    /// verse or a page has nothing to delete.
    /// </summary>
    private void SlidesScroll_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Delete || Keyboard.Modifiers != ModifierKeys.None || e.IsRepeat
            || DataContext is not MainViewModel vm
            || e.OriginalSource is not System.Windows.Controls.Button { DataContext: SlideItemViewModel slide })
            return;

        if (vm.DeleteSlideWithKey(slide))
            e.Handled = true;
    }

    private static SlideItemViewModel? DraggedSlide(DragEventArgs e) =>
        e.Data.GetData(typeof(SlideItemViewModel)) as SlideItemViewModel;

    private void SlidesScroll_DragOver(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (DraggedSlide(e) is null || DataContext is not MainViewModel)
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        e.Effects = DragDropEffects.Move;
        var pointer = e.GetPosition(SlidesScroll);
        _slideDragAdorner?.Update(pointer, SlideDropGap(e)?.Bar);

        // Near the top or bottom edge the grid scrolls, so a slide can be
        // carried to a place that is not in sight.
        var scroll = SlideGestures.EdgeScroll(pointer.Y, SlidesScroll.ActualHeight);
        if (scroll != 0)
            SlidesScroll.ScrollToVerticalOffset(SlidesScroll.VerticalOffset + scroll);
    }

    private void SlidesScroll_DragLeave(object sender, DragEventArgs e) =>
        _slideDragAdorner?.Update(null, null);

    private void SlidesScroll_Drop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        _slideDragAdorner?.Update(null, null);
        if (DataContext is MainViewModel vm && DraggedSlide(e) is { } dragged && SlideDropGap(e) is { } gap)
            vm.MoveSlideTo(dragged, gap.Index);
    }

    /// <summary>
    /// The gap a dragged card would fall into and the bar that marks it, in
    /// the grid's scroll viewer coordinates (SlideGestures). This window only
    /// says where the cards are and which one is under the pointer.
    /// </summary>
    private (int Index, Rect Bar)? SlideDropGap(DragEventArgs e)
    {
        int? hovered = e.OriginalSource is DependencyObject source
            && ItemsControl.ContainerFromElement(SlideGrid, source) is FrameworkElement under
                ? SlideGrid.ItemContainerGenerator.IndexFromContainer(under)
                : null;

        var gap = SlideGestures.DropGap(SlideGrid.Items.Count, hovered, e.GetPosition(SlidesScroll).X, index =>
        {
            if (SlideGrid.ItemContainerGenerator.ContainerFromIndex(index) is not FrameworkElement container)
                return null;

            var topLeft = container.TranslatePoint(new Point(0, 0), SlidesScroll);
            return new SlideBox(topLeft.X, topLeft.Y, container.ActualWidth, container.ActualHeight);
        });

        return gap is { } found
            ? (found.Index, new Rect(found.Bar.Left, found.Bar.Top, found.Bar.Width, found.Bar.Height))
            : null;
    }

    // Which menu a card gets, if any, is SlideMenus'.
    private void SlideCard_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: SlideItemViewModel slide, ContextMenu: { } menu })
            return;

        menu.Items.Clear();
        if (DataContext is MainViewModel vm)
            AddRows(menu, SlideMenus.Card(vm, slide));
        if (menu.Items.Count == 0)
            e.Handled = true;
    }

    /// <summary>«➕ Diapositiva»: a song asks for the words, a sermon for the format.</summary>
    private void NewSlideButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;

        if (vm.SelectedSong is not { IsSermon: true })
        {
            vm.NewSlideCommand.Execute(null);
            return;
        }

        if (sender is FrameworkElement anchor)
            OpenRows(anchor, SlideMenus.SermonFormats(vm, null));
    }

    private void ScrollSlideIntoView(int index)
    {
        if (index < 0)
            return;

        // Defer until the cards have been laid out (they may have just been added).
        Dispatcher.InvokeAsync(() =>
        {
            if (SlideGrid.ItemContainerGenerator.ContainerFromIndex(index) is FrameworkElement container)
                container.BringIntoView();
        }, DispatcherPriority.Background);
    }

    /// <summary>The same double click on the verse buttons of the Bible.</summary>
    private void VerseButton_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2
            && DataContext is MainViewModel vm
            && sender is FrameworkElement { DataContext: VerseOption verse }
            && vm.ConfirmVerse(verse))
            e.Handled = true;
    }

    // ── Ver antes de proyectar ───────────────────────────────────

    /// <summary>
    /// Turned on (menu or box under the slides) with the PREVIEW out of sight:
    /// without it the option shows nothing, so the operator is asked.
    /// </summary>
    private void PreviewFirst_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel { PreviewBeforeProject: true } vm)
            return;

        // Merged, it is a tab that is not on show; split, its box can be showing the stage or the stream.
        var split = _layout.OutputSplit;
        var hidden = split ? !vm.PreviewIsNext : vm.MergedTab != 1;
        if (!hidden)
            return;

        var question = new Views.ChoiceWindow(
            "Ver antes de proyectar",
            split
                ? $"El PREVIEW está mostrando {(vm.PreviewShowsBroadcast ? "la transmisión" : "el escenario")}, así que no vas a ver las diapositivas antes de proyectarlas. ¿Querés mostrarlas?"
                : "El PREVIEW está escondido: comparte el recuadro con LIVE. ¿Querés mostrarlo? Quedan separados en dos recuadros y se ven a la vez (se vuelve atrás en Ver → Separar el PREVIEW del LIVE).",
            [split ? "Sí, mostrar las diapositivas" : "Sí, mostrar el PREVIEW", "No, dejarlo como está"])
        {
            Owner = this,
        };
        if (question.ShowDialog() != true || question.Chosen != 0)
            return;

        vm.SplitPreviewMode = 0;
        if (!split)
            ChangeLayout(() => _layout.OutputSplit = true);
    }

    /// <summary>
    /// Enter, with «Ver antes de proyectar» on: projects what the PREVIEW
    /// shows. Only from the slides themselves; in a box, a list or on any other
    /// button, Enter keeps doing what it does there.
    /// </summary>
    private bool ConfirmPreviewWithEnter(KeyEventArgs e, MainViewModel vm)
    {
        if (!vm.PreviewBeforeProject || Keyboard.Modifiers != ModifierKeys.None || e.IsRepeat)
            return false;

        return e.OriginalSource switch
        {
            // On the marked card, or on the one the focus was left on after projecting it.
            System.Windows.Controls.Button { DataContext: SlideItemViewModel card } =>
                card.IsLive ? vm.ConfirmPreviewedSlide() : vm.ConfirmSlide(card),
            System.Windows.Controls.Button { DataContext: VerseOption verse } => vm.ConfirmVerse(verse),
            // On the card of the picture or video waiting on the PREVIEW.
            System.Windows.Controls.Button { DataContext: MediaItem media } => vm.ConfirmMedia(media),
            var source when ReferenceEquals(source, this) || ReferenceEquals(source, SlidesScroll) =>
                vm.ConfirmPreviewedSlide(),
            _ => false,
        };
    }

    // Arrow keys must be intercepted before WPF's directional focus
    // navigation consumes them (it moves focus between slide cards and
    // the event never reaches the window's input bindings).
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        // The keys the operator gave to actions (Ajustes → Atajos). They can
        // never be one the program already uses, so they go first; not while
        // the web page has the keyboard, and a held key does not repeat them.
        if (!e.Handled && !e.IsRepeat && !WebHasKeyboard
            && DataContext is MainViewModel shortcutVm
            && Services.ShortcutKeys.Gesture(e) is { } gesture
            && shortcutVm.RunShortcut(gesture))
        {
            e.Handled = true;
            return;
        }

        if (!e.Handled && e.Key == Key.Enter && DataContext is MainViewModel enterVm
            && ConfirmPreviewWithEnter(e, enterVm))
        {
            e.Handled = true;
            return;
        }

        if (e.Handled || e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down))
            return;

        if (DataContext is not MainViewModel vm)
            return;

        // En la lectura de la Biblia (una fila por versículo) ↑ y ↓ también
        // cambian de versículo. Se dejan en paz cuando están moviendo algo:
        // una lista, un desplegable, un cuadro.
        if (e.Key is Key.Up or Key.Down)
        {
            if (!vm.IsBibleReading || Keyboard.Modifiers != ModifierKeys.None || WebHasKeyboard
                || e.OriginalSource is TextBox or System.Windows.Controls.Primitives.Selector
                    or System.Windows.Controls.Primitives.TextBoxBase or ListBoxItem or ComboBoxItem
                    or TreeViewItem or Slider)
                return;

            if (BibleCenterRules.ArrowStep(e.Key.ToString(), vm.IsBibleReading) is int step)
            {
                vm.Navigate(step, e.IsRepeat);
                e.Handled = true;
            }

            return;
        }

        // When the arrows belong to a box or the web page is SlideArrows'.
        if (!SlideArrows.MoveSlides(
                focusInTextBox: e.OriginalSource is TextBox,
                focusInBibleSearch: ReferenceEquals(e.OriginalSource, BibleQueryBox),
                vm.ArrowsDriveSlidesFromSearch,
                withModifiers: Keyboard.Modifiers != ModifierKeys.None,
                WebHasKeyboard))
            return;

        // IsRepeat tells a held key from a new press: the view model stops the
        // held one at the edge of a playlist item.
        vm.Navigate(SlideArrows.Step(e.Key == Key.Right), e.IsRepeat);

        e.Handled = true;
    }
}
