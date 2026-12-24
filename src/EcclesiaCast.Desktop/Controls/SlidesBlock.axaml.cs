using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The slide grid (WPF's MainWindow, «SlidesPanel»). It decides nothing: the
/// slides, which one is on the air and what each button does are
/// <see cref="MainViewModel"/>'s, the background menu is
/// <see cref="LibraryMenus"/>'. Here the pointer and the keys are read, and
/// the grid scrolls to the card that matters.
/// </summary>
public sealed partial class SlidesBlock : UserControl
{
    // Dragging a slide to another place is in SlidesBlock.Drag.cs.
    private MainViewModel? _vm;

    /// <summary>The box «Ver antes de proyectar» was clicked: the window asks about the PREVIEW.</summary>
    public event EventHandler? PreviewFirstClicked;

    private void PreviewFirst_Click(object? sender, RoutedEventArgs e) => PreviewFirstClicked?.Invoke(this, EventArgs.Empty);

    public SlidesBlock()
    {
        InitializeComponent();
        // Tunnelling: the scroll viewer would take the wheel to scroll first.
        SlidesScroll.AddHandler(PointerWheelChangedEvent, OnWheel, RoutingStrategies.Tunnel);
        // The right button, or the menu key on a card with the keyboard.
        SlideGrid.AddHandler(ContextRequestedEvent, OnCardMenu);
        SlideGrid.AddHandler(KeyDownEvent, OnCardKey);
        // Tunnelling: the box takes its keys before it moves its own caret.
        LyricsSearchBox.AddHandler(KeyDownEvent, OnSearchKey, RoutingStrategies.Tunnel);
        // F3 (Logo) and Esc are shortcuts of the window, and shortcuts run
        // before any handler of the key: the box needs its own, found first.
        AddSearchShortcut(new KeyGesture(Key.F3), LyricsSearchKey.F3, KeyModifiers.None);
        AddSearchShortcut(new KeyGesture(Key.F3, KeyModifiers.Shift), LyricsSearchKey.F3, KeyModifiers.Shift);
        // On a Mac, F3 without fn opens Mission Control: ⌘G finds the next one
        // and ⇧⌘G the one before, as every Mac program does. F3 stays.
        if (CommandKey.IsMac)
        {
            AddSearchShortcut(new KeyGesture(Key.G, CommandKey.Modifiers), LyricsSearchKey.F3, KeyModifiers.None);
            AddSearchShortcut(new KeyGesture(Key.G, CommandKey.Modifiers | KeyModifiers.Shift), LyricsSearchKey.F3, KeyModifiers.Shift);
        }

        AddSearchShortcut(new KeyGesture(Key.Escape), LyricsSearchKey.Escape, KeyModifiers.None);
        SetUpSlideDrag();
        // The Bible's tools are placed once they are drawn and each time the bar changes width.
        GridHeader.SizeChanged += (_, e) =>
        {
            if (e.WidthChanged)
                PlaceBibleGridTools();
        };
        BibleGridTools.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty)
                Dispatcher.UIThread.Post(PlaceBibleGridTools, DispatcherPriority.Loaded);
        };
        DataContextChanged += (_, _) => Follow(DataContext as MainViewModel);
    }

    /// <summary>
    /// The Bible's controls sit at the right of the bar over the slides; when
    /// they would crowd the title out (<see cref="MainLayout.BibleToolsGoBelowTitle"/>),
    /// they take a row of their own under it.
    /// </summary>
    private void PlaceBibleGridTools()
    {
        if (!BibleGridTools.IsVisible)
            return;

        // What they would take in one line.
        var wanted = BibleGridTools.Children.Sum(child =>
        {
            child.Measure(Size.Infinity);
            return child.DesiredSize.Width;
        });
        var dock = MainLayout.BibleToolsGoBelowTitle(GridHeader.Bounds.Width, wanted) ? Dock.Bottom : Dock.Right;
        if (DockPanel.GetDock(BibleGridTools) == dock)
            return;

        DockPanel.SetDock(BibleGridTools, dock);
        BibleGridTools.Margin = new Thickness(0, dock == Dock.Bottom ? 6 : 0, 0, 0);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Follow(DataContext as MainViewModel);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Follow(null);
    }

    private void Follow(MainViewModel? vm)
    {
        if (ReferenceEquals(vm, _vm))
            return;

        if (_vm is not null)
        {
            _vm.PropertyChanged -= OnViewModelChanged;
            _vm.LyricsMatchFocused -= OnLyricsMatchFocused;
            _vm.SlideFocusRequested -= OnSlideFocusRequested;
            _vm.Slides.CollectionChanged -= OnSlidesChanged;
        }

        _vm = vm;
        if (vm is null)
            return;

        vm.PropertyChanged += OnViewModelChanged;
        vm.LyricsMatchFocused += OnLyricsMatchFocused;
        vm.SlideFocusRequested += OnSlideFocusRequested;
        vm.Slides.CollectionChanged += OnSlidesChanged;
    }

    /// <summary>
    /// After a slide was moved, duplicated, pasted or deleted the grid goes to
    /// the card that matters and leaves the keyboard on it (WPF's FocusSlideCard).
    /// </summary>
    private void OnSlideFocusRequested(object? sender, SlideItemViewModel slide) =>
        // After the cards are laid out: the grid was just rebuilt.
        Dispatcher.UIThread.Post(() =>
        {
            if (_vm is null || SlideGrid.ContainerFromIndex(_vm.Slides.IndexOf(slide)) is not { } container)
                return;

            container.BringIntoView();
            container.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Classes.Contains("slide"))?.Focus();
        }, DispatcherPriority.Background);

    /// <summary>
    /// Supr (⌘ + borrar on a Mac) on the focused card deletes that slide
    /// (WPF's SlidesScroll_PreviewKeyDown). A held key deletes one.
    /// </summary>
    private void OnCardKey(object? sender, KeyEventArgs e)
    {
        var delete = (e.Key == Key.Delete && e.KeyModifiers == KeyModifiers.None) || RemoveKey.IsCommandBackspace(e);
        if (!delete || _vm is null
            || (TopLevel.GetTopLevel(this) as MainWindow)?.IsKeyRepeating == true
            || e.Source is not Button { DataContext: SlideItemViewModel slide })
            return;

        if (_vm.DeleteSlideWithKey(slide))
            e.Handled = true;
    }

    // ── La tarjeta que importa, a la vista ───────────────────────

    /// <summary>The live card while moving with the arrows, the marked one after a search of the Bible.</summary>
    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_vm is null)
            return;

        if (e.PropertyName == nameof(MainViewModel.LiveSlideIndex))
            BringIntoSight(_vm.LiveSlideIndex);
        else if (e.PropertyName == nameof(MainViewModel.PreviewSlideIndex))
            BringIntoSight(_vm.PreviewSlideIndex);
    }

    private void OnLyricsMatchFocused(object? sender, SlideItemViewModel slide) =>
        BringIntoSight(_vm?.Slides.IndexOf(slide) ?? -1);

    /// <summary>A fresh chapter or passage starts at the top.</summary>
    private void OnSlidesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
            SlidesScroll.Offset = default;
    }

    private void BringIntoSight(int index)
    {
        if (index < 0)
            return;

        // After the cards are laid out: they may have just been added.
        Dispatcher.UIThread.Post(() => SlideGrid.ContainerFromIndex(index)?.BringIntoView(),
            DispatcherPriority.Background);
    }

    // ── El mouse ─────────────────────────────────────────────────

    /// <summary>Ctrl (⌘ on the Mac) and the wheel over the grid: bigger or smaller cards.</summary>
    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        var command = CommandKey.Modifiers;
        if (_vm is null || e.Delta.Y == 0 || (e.KeyModifiers & command) == 0)
            return;

        _vm.SlideCardScale = CardZoom.Nudge(_vm.SlideCardScale, Math.Sign(e.Delta.Y), CardZoom.SlidesMin, CardZoom.SlidesMax);
        e.Handled = true;
    }

    // ── Buscar en la letra ───────────────────────────────────────

    /// <summary>What each key does is <see cref="LyricsSearchKeys"/>'.</summary>
    private void OnSearchKey(object? sender, KeyEventArgs e)
    {
        LyricsSearchKey? key = e.Key switch
        {
            Key.Enter => LyricsSearchKey.Enter,
            Key.Down => LyricsSearchKey.Down,
            Key.Up => LyricsSearchKey.Up,
            _ => null,
        };

        if (key is { } known && PressSearchKey(known, e.KeyModifiers))
            e.Handled = true;
    }

    private bool PressSearchKey(LyricsSearchKey key, KeyModifiers modifiers) =>
        _vm?.PressLyricsSearchKey(key, modifiers == KeyModifiers.None, modifiers == KeyModifiers.Shift) == true;

    /// <summary>
    /// A shortcut of the search box. While the box has nothing to do with the
    /// key (Esc with it empty) the shortcut is off and the key goes on to the window.
    /// </summary>
    private void AddSearchShortcut(KeyGesture gesture, LyricsSearchKey key, KeyModifiers modifiers)
    {
        var command = new RelayCommand(
            () => PressSearchKey(key, modifiers),
            () => _vm is not null && LyricsSearchKeys.For(
                key, modifiers == KeyModifiers.None, modifiers == KeyModifiers.Shift,
                _vm.LyricsSearchText.Length == 0) != LyricsSearchAction.LeaveIt);
        LyricsSearchBox.KeyBindings.Add(new KeyBinding { Gesture = gesture, Command = command });
    }

    // ── Los menús ────────────────────────────────────────────────

    /// <summary>The menu last opened over a card.</summary>
    internal ContextMenu? CardMenu { get; private set; }

    /// <summary>
    /// The menu of a card, made when it is asked for from the rows of
    /// <see cref="SlideMenus"/>: what it offers depends on how things are now.
    /// A card with no rows opens nothing.
    /// </summary>
    private void OnCardMenu(object? sender, ContextRequestedEventArgs e)
    {
        if (_vm is null || CardAt(e.Source) is not { DataContext: SlideItemViewModel slide } card)
            return;

        e.Handled = true;
        CardMenu?.Close();
        var rows = SlideMenus.Card(_vm, slide);
        if (rows.Count == 0)
        {
            CardMenu = null;
            return;
        }

        CardMenu = MainWindow.MenuOf(rows);
        CardMenu.Placement = e.TryGetPosition(card, out _) ? PlacementMode.Pointer : PlacementMode.Bottom;
        CardMenu.PlacementTarget = card;
        CardMenu.Open(card);
    }

    /// <summary>The card an event comes from, null from anywhere else of the grid.</summary>
    private static Button? CardAt(object? source) =>
        (source as Visual)?.GetSelfAndVisualAncestors().OfType<Button>()
            .FirstOrDefault(b => b.Classes.Contains("slide"));

    /// <summary>
    /// «➕ Diapositiva»: on a song, one to write at the end; on a sermon, the
    /// menu of its formats first (WPF's NewSlideButton_Click, tanda 28n).
    /// </summary>
    private void NewSlide_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm is not { } vm)
            return;

        if (vm.SelectedSong is not { IsSermon: true })
        {
            vm.NewSlideCommand.Execute(null);
            return;
        }

        MainWindow.OpenRows(NewSlideButton, SlideMenus.SermonFormats(vm, null));
    }

    private void SongBackground_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm is not { } vm)
            return;

        MainWindow.OpenRows(SongBackgroundButton, LibraryMenus.SongBackground(vm, () =>
        {
            if (vm.SongForBackground is not { } song)
                return;
            var forWhat = string.Format(
                song.IsSermon ? Textos.Fondo_Ventana_ElSermon : Textos.Fondo_Ventana_LaCancion, song.Title);
            if (PickFill(forWhat, vm.SongFill, vm.SongTextColor) is { } fill)
                vm.SetSongFill(fill);
        }));
    }

    /// <summary>The button «🖼 Biblia: …» over the slides: the Bible's own background.</summary>
    private void BibleBackground_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm is not { } vm)
            return;

        MainWindow.OpenRows(BibleBackgroundButton, LibraryMenus.BibleBackground(vm, () =>
        {
            if (PickFill(Textos.Fondo_Ventana_LaBiblia, vm.BibleFill, vm.BibleTextColor) is { } fill)
                vm.SetBibleFill(fill);
        }));
    }

    /// <summary>The colour or gradient picker of the window this grid is in.</summary>
    private Core.Themes.BackgroundFill? PickFill(string forWhat, Core.Themes.BackgroundFill? current, string? textColor) =>
        (TopLevel.GetTopLevel(this) as MainWindow)?.PickFill(forWhat, current, textColor);
}
