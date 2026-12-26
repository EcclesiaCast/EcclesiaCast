using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Ui;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The operator's window (App/MainWindow.xaml.cs in WPF). It decides nothing:
/// the commands and what is shown are MainViewModel's, where each block goes
/// is MainLayout's (MainWindow.Layout.cs). What is here only reads the
/// keyboard and the pointer and draws.
/// </summary>
public sealed partial class MainWindow : Window
{
    private MainWindowSettings? _settings;
    private UiModeChoice? _uiMode;
    private MainViewModel? _vm;

    public MainWindow()
    {
        InitializeComponent();
        OperatorMenu.Requested += OnMenuRequested;
        // LIVE and PREVIEW never taller than the window leaves room for.
        RightPanel.LayoutUpdated += (_, _) => FitOutputRowsAgain();
        // On a Mac the menu goes up in the system's bar, made from these same
        // rows, and the one inside the window goes away. Windows keeps its own.
        if (CommandKey.IsMac)
        {
            MacMenu = new MacMenuBar(OperatorMenu);
            NativeMenu.SetMenu(this, MacMenu.WindowMenu);
            OperatorMenu.IsVisible = false;
        }
        else
        {
            ((Panel)UpdateAvailableButton.Parent!).Children.Remove(UpdateAvailableButton);
            UpdateAvailableButton.HorizontalAlignment = HorizontalAlignment.Right;
            UpdateAvailableButton.Margin = new Thickness(0, 2, 12, 2);
            UpdateAvailableButton.Padding = new Thickness(10, 2);
            MenuRow.Children.Add(UpdateAvailableButton);
        }

        // Clic en el título «CANCIONES»: achica el panel, como su flecha.
        Songs.FoldRequested += (_, _) => Toggle(Presentation.Services.MainWindowSettings.LibraryCollapsedKey);
        // Una canción arrastrada y abandonada sobre la playlist no deja la línea puesta.
        Songs.DragEnded += (_, _) => Playlist.HideDropLine();
        MediaBody.DragEnded += (_, _) => Playlist.HideDropLine();
        // Clic en el título «AUDIOS» de Música: achica la lista, como su fila de Ver.
        MusicBody.FoldRequested += (_, _) => Toggle(Presentation.Services.MainWindowSettings.AudioListCollapsedKey);
        // Achicadas las herramientas, un clic en una pestaña las vuelve a abrir.
        ToolsTabs.AddHandler(Button.ClickEvent, ToolsTab_Click);
        AddHandler(KeyDownEvent, OnWindowKey, RoutingStrategies.Tunnel);
        // Any key up lets go. macOS keeps the letter of ⌘+letter going up to itself; Avalonia
        // passes it on (AvnApplication.sendEvent), and if it did not, ⌘ going up is enough.
        AddHandler(KeyUpEvent, (_, e) =>
        {
            _heldShortcut = null;
            _keysDown.Remove(e.Key);
            // The same for the key of ⌘+⌫: taken for held, the next one would do nothing.
            if (e.Key is Key.LWin or Key.RWin)
                _keysDown.Clear();
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        Deactivated += (_, _) =>
        {
            _heldShortcut = null;
            _keysDown.Clear();
        };
        // The countdown tab is filled with what was chosen last time, each time it opens.
        TabCountdown.IsCheckedChanged += (_, _) =>
        {
            if (TabCountdown.IsChecked == true)
                _vm?.LoadCountdownPanel();
        };
        AttachLivePointing();
        AttachPreviewFirst();
        AttachMediaFileDrop();
        FollowWindowState();
        DataContextChanged += (_, _) => Attach(DataContext as MainViewModel);

        // The small copy of the projector's video is written in place: it is
        // drawn again on every frame the output window says it wrote.
        EventHandler video = (_, _) => LiveView.RedrawLiveVideo();
        EventHandler logo = (_, _) => LiveView.RedrawLogoVideo();
        LiveFrames.VideoWritten += video;
        LiveFrames.LogoWritten += logo;
        Closing += OnClosing;
        Closed += (_, _) =>
        {
            _isClosed = true;
            LiveFrames.VideoWritten -= video;
            LiveFrames.LogoWritten -= logo;
            Attach(null);
        };
    }

    private void Attach(MainViewModel? vm)
    {
        if (_vm is not null)
        {
            _vm.PropertyChanged -= OnViewModelChanged;
            _vm.MultiviewRequested -= OnMultiviewRequested;
        }

        _vm = vm;
        if (vm is null)
            return;

        // Ver → Multivista and the ⧉ of the box are commands of the view model;
        // the window opens it (WPF does the same in MainWindow.xaml.cs).
        vm.MultiviewRequested += OnMultiviewRequested;

        vm.IsOutputMerged = _layout.Plan().OutputMerged;
        vm.PropertyChanged += OnViewModelChanged;
        AddCommandKeys(vm);
        // The rows have their commands now: the bar of a Mac reads them again.
        MacMenu?.Refresh();
        // Windows' help of «Música» speaks of Spotify: where it is missing,
        // say what the tab has.
        if (!vm.HasNowPlaying)
            ToolTip.SetTip(TabMusic, MusicTabTipWithoutPlayer);
    }

    /// <summary>What other programs play, at the end of the Música tab (only where the system gives it).</summary>
    public void AttachNowPlaying(INowPlaying? player) => MusicBody.AttachNowPlaying(player);

    /// <summary>The menu up in the system's bar, on a Mac; null on Windows, where the window has its own.</summary>
    public MacMenuBar? MacMenu { get; }

    /// <summary>The help of «Música» where the music of other programs can't be handled (the Mac).</summary>
    internal const string MusicTabTipWithoutPlayer =
        "Una lista de audios propia, con su reproductor, que suena en esta computadora";

    // ── Las teclas ───────────────────────────────────────────────

    private readonly List<KeyBinding> _commandKeys = new();

    /// <summary>A window's key that steps aside while the keyboard is in a box or in the web page.</summary>
    internal sealed class TypingGuard(MainWindow window, System.Windows.Input.ICommand target) : System.Windows.Input.ICommand
    {
        public System.Windows.Input.ICommand Target => target;

        public event EventHandler? CanExecuteChanged
        {
            add => target.CanExecuteChanged += value;
            remove => target.CanExecuteChanged -= value;
        }

        public bool CanExecute(object? parameter) =>
            window.FocusManager?.GetFocusedElement() is not TextBox && !window.WebHasKeyboard && target.CanExecute(parameter);

        public void Execute(object? parameter) => target.Execute(parameter);
    }

    /// <summary>
    /// Esc, that turns the output off, unless a menu or a drop-down is open:
    /// then it only closes it. In Avalonia the window's keys are tried before
    /// the menu sees them, so closing a menu used to leave the church without
    /// the words.
    /// </summary>
    internal sealed class MenuGuard(MainWindow window, System.Windows.Input.ICommand target) : System.Windows.Input.ICommand
    {
        public event EventHandler? CanExecuteChanged
        {
            add => target.CanExecuteChanged += value;
            remove => target.CanExecuteChanged -= value;
        }

        public bool CanExecute(object? parameter) =>
            !IsInOpenMenu(window.FocusManager?.GetFocusedElement()) && target.CanExecute(parameter);

        public void Execute(object? parameter) => target.Execute(parameter);
    }

    /// <summary>
    /// True inside a menu or a drop-down that is open now. One already closed
    /// may keep the keyboard: that one owns nothing.
    /// </summary>
    internal static bool IsInOpenMenu(object? focused, bool onlyRightClick = false) =>
        focused is Avalonia.LogicalTree.ILogical logical
        && Avalonia.LogicalTree.LogicalExtensions.GetSelfAndLogicalAncestors(logical).Any(l =>
            l is ContextMenu { IsOpen: true } or MenuFlyoutPresenter
            || (!onlyRightClick && l is MenuBase { IsOpen: true } or ComboBox { IsDropDownOpen: true }));

    /// <summary>The keys pressed and not let go: Avalonia does not say a key is repeating.</summary>
    private readonly HashSet<Key> _keysDown = new();

    /// <summary>True while the key being handled is one already down, repeating (WPF's IsRepeat).</summary>
    internal bool IsKeyRepeating { get; private set; }

    /// <summary>
    /// Ctrl+K and Ctrl+F search everything; Ctrl+Z and Ctrl+Y undo and redo
    /// the change of the song. On the Mac the same keys go with ⌘ (the
    /// system's command key). Inside a text box, or with the web page in
    /// front, Ctrl+Z and Ctrl+Y are theirs: the window's keys are tried before
    /// the box in Avalonia, so these say they cannot run there.
    /// </summary>
    private void AddCommandKeys(MainViewModel vm)
    {
        foreach (var old in _commandKeys)
            KeyBindings.Remove(old);
        _commandKeys.Clear();

        var command = CommandKey.Modifiers;
        void Add(Key key, System.Windows.Input.ICommand target, KeyModifiers extra = KeyModifiers.None)
        {
            var binding = new KeyBinding { Gesture = new KeyGesture(key, command | extra), Command = target };
            _commandKeys.Add(binding);
            KeyBindings.Add(binding);
        }

        var escape = new KeyBinding { Gesture = new KeyGesture(Key.Escape), Command = new MenuGuard(this, vm.EscapeOutputCommand) };
        _commandKeys.Add(escape);
        KeyBindings.Add(escape);

        Add(Key.K, vm.SearchEverythingCommand);
        Add(Key.F, vm.SearchEverythingCommand);
        System.Windows.Input.ICommand LeftToTyping(System.Windows.Input.ICommand target) => new TypingGuard(this, target);

        Add(Key.Z, LeftToTyping(vm.UndoSongChangeCommand));
        Add(Key.Y, LeftToTyping(vm.RedoSongChangeCommand));
        if (!CommandKey.IsMac)
        {
            // On a Mac the native menu has its own ⌘, gesture.
            Add(Key.OemComma, new CommunityToolkit.Mvvm.Input.RelayCommand(() => _dialogs?.ShowSettings()));
            return;
        }

        // Only on a Mac. Redo there is ⇧⌘Z (⌘Y keeps working too). And without
        // fn, F1 to F4 are the screen's brightness and Mission Control, so the
        // screen buttons also go with ⌘1 to ⌘4. On Windows Ctrl+1 to Ctrl+4 do not exist.
        Add(Key.Z, LeftToTyping(vm.RedoSongChangeCommand), KeyModifiers.Shift);
        Add(Key.D1, vm.ToggleBlackCommand);
        Add(Key.D2, vm.ToggleClearCommand);
        Add(Key.D3, vm.ToggleLogoCommand);
        Add(Key.D4, vm.ClearBackgroundCommand);
    }

    /// <summary>
    /// ↑ and ↓ belong to what has the focus when it is a list, a menu, a
    /// drop-down, a box or a slider. A selector of any kind (list, drop-down,
    /// tabs) and any menu, the right-click one too (a MenuBase, not a Menu),
    /// as WPF's Selector.
    /// </summary>
    internal static bool OwnsVerticalArrows(object? source) =>
        source is Visual visual
        && visual.GetSelfAndVisualAncestors().Any(v =>
            v is TextBox or Slider or MenuItem or MenuBase or ListBoxItem or ComboBoxItem
                or Avalonia.Controls.Primitives.SelectingItemsControl);

    /// <summary>
    /// The keys the window takes before anything under it. While the tour is
    /// on they are all its own. Otherwise ← and → move the slides, as in WPF's
    /// OnPreviewKeyDown (and ↑ and ↓ too, with the chapter read one verse per
    /// row); when they belong to a box instead is SlideArrows'.
    /// Tunnelling, so a list or a button does not take them first to move its
    /// own focus. One handler for both: the order between two is not ours.
    /// </summary>
    private void OnWindowKey(object? sender, KeyEventArgs e)
    {
        var enterHeld = IsEnterHeld(e);
        IsKeyRepeating = !_keysDown.Add(e.Key);
        if (Tour.IsRunning)
        {
            Tour.HandleKey(e);
            return;
        }

        // An open right-click menu keeps its keys: the arrows move in it, not the
        // slides on the screen. The menu bar and the lists are as in WPF.
        if (IsInOpenMenu(e.Source, onlyRightClick: true))
            return;

        // The keys the operator gave to actions (Ajustes → Atajos). They can
        // never be one the program already uses, so they go first.
        // Not while the web page has the keyboard.
        if (!e.Handled && !WebHasKeyboard && RunAssignedShortcut(e))
            return;

        if (!e.Handled && e.Key == Key.Enter && _vm is { } waiting && ConfirmPreviewWithEnter(e, waiting, enterHeld))
        {
            e.Handled = true;
            return;
        }

        if (e.Handled || e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down) || _vm is not { } vm)
            return;

        // With the chapter read one verse per row, ↑ and ↓ also change verse.
        // They are left alone while they move something: a list, a menu, a
        // drop-down, a box, a slider.
        if (e.Key is Key.Up or Key.Down)
        {
            if (!vm.IsBibleReading || e.KeyModifiers != KeyModifiers.None || WebHasKeyboard || OwnsVerticalArrows(e.Source))
                return;

            if (BibleCenterRules.ArrowStep(e.Key.ToString(), vm.IsBibleReading) is int verse)
            {
                vm.Navigate(verse, IsKeyRepeating);
                e.Handled = true;
            }

            return;
        }

        if (!SlideArrows.MoveSlides(
                focusInTextBox: e.Source is TextBox,
                focusInBibleSearch: e.Source is TextBox { Name: "BibleQueryBox" },
                vm.ArrowsDriveSlidesFromSearch,
                withModifiers: e.KeyModifiers != KeyModifiers.None,
                webHasKeyboard: WebHasKeyboard))
            return;

        // A held arrow stops at the edge of a playlist item.
        vm.Navigate(SlideArrows.Step(e.Key == Key.Right), IsKeyRepeating);
        e.Handled = true;
    }

    /// <summary>The assigned key that is being held: it does not repeat its action.</summary>
    private ShortcutGesture? _heldShortcut;

    private bool RunAssignedShortcut(KeyEventArgs e)
    {
        if (_vm is not { } vm || ShortcutKeys.Gesture(e) is not { } gesture)
            return false;

        // Avalonia says nothing of a repeated key: the same one without having
        // been let go is the same press.
        if (_heldShortcut == gesture)
        {
            e.Handled = true;
            return true;
        }

        if (!vm.RunShortcut(gesture))
            return false;

        _heldShortcut = gesture;
        e.Handled = true;
        return true;
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.StatusAlert):
                FlashStatusBar();
                break;
            // The Bible grid has a library width of its own; the songs and the
            // Bible as a list share the other one.
            case nameof(MainViewModel.IsBibleTabActive) or nameof(MainViewModel.IsBibleGridView)
                or nameof(MainViewModel.IsBibleSection):
                SyncLibraryWidth();
                break;
        }
    }

    /// <summary>
    /// The places, folds and sizes saved from the last service, and the size
    /// of the window; they are saved again when it closes. «Volver al diseño
    /// original» also goes back to the learning layout, through
    /// <paramref name="uiMode"/>.
    /// </summary>
    public void AttachLayoutPersistence(MainWindowSettings settings, UiModeChoice uiMode)
    {
        _settings = settings;
        _uiMode = uiMode;

        _layout.RestoreSizes(settings);
        RestoreOutputHeights();
        RestoreLayoutOptions();
        MediaBody.AttachTabsWidth(settings);

        if (settings.ReadWindow() is { } bounds)
        {
            Width = Math.Max(MinWidth, bounds.Width);
            Height = Math.Max(MinHeight, bounds.Height);
            if (bounds.Maximized)
                WindowState = WindowState.Maximized;
        }

        Closing += (_, _) => SaveLayout();
    }

    private void SaveLayout()
    {
        if (_settings is null)
            return;

        try
        {
            CaptureSizes();
            _layout.SaveSizes(_settings);
            SaveOutputHeights();

            SaveWindowPlace(_settings);
        }
        catch
        {
            // El layout es cosmético: nunca debe impedir cerrar la app.
        }
    }

    // ── Los dos ▾ de la barra superior ───────────────────────────

    private void LogoPicker_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm is not null && sender is Control anchor)
            OpenRows(anchor, TopBarMenus.Logos(_vm));
    }

    private void StageOptions_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm is not null && sender is Control anchor)
            OpenRows(anchor, TopBarMenus.Stage(_vm));
    }

    /// <summary>The menu that opens under a ▾: the rows the shared part gives.</summary>
    internal static ContextMenu MenuOf(IReadOnlyList<MenuRow> rows)
    {
        var menu = new ContextMenu { Placement = PlacementMode.Bottom };
        AddRows(menu.Items, rows);
        return menu;
    }

    private static void AddRows(ItemCollection items, IReadOnlyList<MenuRow> rows)
    {
        foreach (var row in rows)
        {
            switch (row.Kind)
            {
                case MenuRowKind.Separator:
                    items.Add(new Separator());
                    break;
                case MenuRowKind.Title:
                    // A dimmed, bold row that names the group of entries under it.
                    items.Add(new MenuItem
                    {
                        Header = row.Header, IsEnabled = false, FontWeight = FontWeight.SemiBold, FontSize = 11,
                    });
                    break;
                default:
                    var item = new MenuItem
                    {
                        Header = HeaderOf(row),
                        Command = row.Command,
                        CommandParameter = row.CommandParameter,
                    };
                    if (row.Checkable)
                    {
                        item.ToggleType = MenuItemToggleType.CheckBox;
                        item.IsChecked = row.IsChecked;
                    }

                    if (!row.IsEnabled)
                        item.IsEnabled = false;
                    if (row.Click is { } click)
                        item.Click += (_, _) => click();
                    if (row.ToolTip is { } tip)
                        ToolTip.SetTip(item, tip);
                    if (row.Rows is { } inside)
                        AddRows(item.Items, inside);
                    items.Add(item);
                    break;
            }
        }
    }

    /// <summary>
    /// The words of a row. A name the user gave (a tab, a media) goes in a text
    /// of its own, so a «_» in it is not read as the mark of an access key; what
    /// goes on top of everything carries its icon beside it.
    /// </summary>
    private static object HeaderOf(MenuRow row)
    {
        var words = WordsOf(row);
        if (row.Gesture is not { } gesture)
            return words;

        // The key the row has by itself, after its words, as this keyboard says it.
        var both = new DockPanel { LastChildFill = true, Background = Brushes.Transparent };
        var key = new TextBlock
        {
            Text = CommandKey.Text(gesture), Margin = new Thickness(24, 0, 0, 0), Opacity = 0.6,
            VerticalAlignment = VerticalAlignment.Center,
        };
        DockPanel.SetDock(key, Dock.Right);
        both.Children.Add(key);
        both.Children.Add(words is Control control ? control : new TextBlock { Text = row.Header });
        return both;
    }

    private static object WordsOf(MenuRow row)
    {
        // «📑 Abrir como presentación», «🖼 Mi logo»: the sign drawn in the ink
        // of the words, not as a coloured emoji. Its words are a text of their
        // own, so a «_» in a name shows too.
        if (!row.OnTop && SignedLabel.HasSign(row.Header))
            return new SignedLabel { Text = row.Header };

        if (!row.IsName && !row.OnTop)
            return row.Header;

        var words = new TextBlock { Text = row.Header, VerticalAlignment = VerticalAlignment.Center };
        if (!row.OnTop)
            return words;

        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Background = Brushes.Transparent };
        header.Children.Add(words);
        header.Children.Add(OnTopMark.Create(11));
        ToolTip.SetTip(header, OnTopIcon.Explanation);
        return header;
    }

    internal static void OpenRows(Control anchor, IReadOnlyList<MenuRow> rows)
    {
        var menu = MenuOf(rows);
        menu.PlacementTarget = anchor;
        menu.Open(anchor);
    }

    // ── Errores que se ven ───────────────────────────────────────

    private static readonly Color StatusRed = Color.FromRgb(0xC4, 0x3B, 0x3B);
    private DispatcherTimer? _statusFlash;

    /// <summary>
    /// The status bar flashes red three times and the message turns white and
    /// bold for a few seconds, as in WPF: three pulses of 450 ms there and back,
    /// then a soft red for six seconds, then back to normal. It only draws:
    /// what is an alert is the view model's (StatusAlert).
    /// </summary>
    private void FlashStatusBar()
    {
        _statusFlash?.Stop();

        StatusLine.Foreground = Brushes.White;
        StatusLine.FontWeight = FontWeight.SemiBold;
        var soft = Color.FromArgb(0x30, StatusRed.R, StatusRed.G, StatusRed.B);

        // Six halves of a pulse (red, soft, red…), then the soft red stays.
        var step = 0;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        StatusBorder.Background = new SolidColorBrush(StatusRed);
        timer.Tick += (_, _) =>
        {
            step++;
            if (step < 6)
            {
                StatusBorder.Background = new SolidColorBrush(step % 2 == 1 ? soft : StatusRed);
                return;
            }

            if (step == 6)
            {
                StatusBorder.Background = new SolidColorBrush(soft);
                timer.Interval = TimeSpan.FromSeconds(6);
                return;
            }

            timer.Stop();
            StatusBorder.Background = Brushes.Transparent;
            StatusLine.ClearValue(TextBlock.FontWeightProperty);
            StatusLine.Foreground = this.FindResource("MutedBrush") as IBrush;
        };
        _statusFlash = timer;
        timer.Start();
    }
}
