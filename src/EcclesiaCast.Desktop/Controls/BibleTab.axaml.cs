using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The Bible tab of the library (WPF's MainWindow, «Pestaña Biblia»). It
/// decides nothing: the versions, the books, the verses and what each button
/// does are <see cref="MainViewModel"/>'s, what each key does is
/// <see cref="BibleSearchKeys"/>', and the words of the history button are
/// <see cref="MainLayout"/>'s. Here the pointer and the keys are read, and the
/// two little boxes (the history and «➕ Playlist») are opened and closed.
/// </summary>
public sealed partial class BibleTab : UserControl
{
    private MainViewModel? _vm;

    public BibleTab()
    {
        InitializeComponent();
        BibleQueryRow.SizeChanged += (_, e) => ShowHistoryWord(e.NewSize.Width);

        // Tunnelling: the box takes Enter and ↓ before it moves its own caret,
        // and the click before it places the caret.
        BibleQueryBox.AddHandler(KeyDownEvent, OnQueryKey, RoutingStrategies.Tunnel);
        BibleQueryBox.AddHandler(KeyUpEvent, OnQueryKeyUp, RoutingStrategies.Tunnel);
        BibleQueryBox.AddHandler(PointerPressedEvent, OnQueryPressed, RoutingStrategies.Tunnel, handledEventsToo: true);

        // The row takes the press, and the list Enter, before a handler on the way back would see them.
        HistoryListBox.AddHandler(PointerPressedEvent, OnHistoryPressed, RoutingStrategies.Tunnel);
        // «Ver antes de proyectar»: the double click on a verse button projects it.
        ChaptersAndVerses.AddHandler(PointerPressedEvent, OnVersePressed, RoutingStrategies.Tunnel);
        BibleResultsList.AddHandler(PointerPressedEvent, OnResultPressed, RoutingStrategies.Tunnel);
        BibleResultsList.AddHandler(KeyDownEvent, OnResultKey, RoutingStrategies.Tunnel);

        // Esc is a shortcut of the window (it takes the output away) and
        // shortcuts run before any handler of the key: the boxes need their
        // own, found first.
        BibleHistoryPopup.Opened += (_, _) => Dispatcher.UIThread.Post(ChooseNewestEntry, DispatcherPriority.Loaded);
        BibleHistoryCard.KeyBindings.Add(HistoryKey(Key.Escape, BibleHistoryListKey.Escape));
        BibleHistoryCard.KeyBindings.Add(HistoryKey(Key.Enter, BibleHistoryListKey.Enter));
        AddPassagePopup.Opened += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            AddPassageBox.Focus();
            AddPassageBox.SelectAll();
        }, DispatcherPriority.Loaded);
        AddPassageCard.KeyBindings.Add(new KeyBinding
        {
            Gesture = new KeyGesture(Key.Escape),
            Command = new RelayCommand(() => AddPassagePopup.IsOpen = false),
        });

        DataContextChanged += (_, _) => Follow(DataContext as MainViewModel);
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
            _vm.PropertyChanged -= OnViewModelChanged;
        _vm = vm;
        if (vm is not null)
            vm.PropertyChanged += OnViewModelChanged;
        ShowChaptersRow();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.BibleChaptersOpen) or nameof(MainViewModel.SelectedBibleBook)
            or nameof(MainViewModel.ShowBibleVerseGrid))
            ShowChaptersRow();
    }

    /// <summary>
    /// Under the tiles, the chapters and the verses of the chosen book share
    /// the height with them; closed, or with no book, the tiles get it all.
    /// With «Ocultar la grilla de Versículos» and the chapter in reading the
    /// chapters stay, alone, and they need less height.
    /// </summary>
    private void ShowChaptersRow()
    {
        var open = _vm is { BibleChaptersOpen: true, SelectedBibleBook: not null };
        var versesShown = _vm?.ShowBibleVerseGrid ?? true;
        var row = BibleGridHost.RowDefinitions[2];
        row.Height = !open ? new GridLength(0) : new GridLength(versesShown ? 1 : 0.6, GridUnitType.Star);
        row.MinHeight = open ? 120 : 0;
        ChaptersAndVerses.IsVisible = open;
        VersesPane.IsVisible = versesShown;
        Grid.SetColumnSpan(ChaptersPane, versesShown ? 1 : 3);
    }

    /// <summary>«🕘 Historial», or «🕘 Hist.» in a narrow panel; the sign is drawn beside it.</summary>
    private void ShowHistoryWord(double rowWidth) =>
        HistoryWord.Text = MainLayout.BibleHistoryLabel(rowWidth).Replace("🕘", string.Empty, StringComparison.Ordinal);

    // ── Los botones ──────────────────────────────────────────────

    /// <summary>The «📥 Biblias» button opens its menu under it on a normal click.</summary>
    private void AddBiblesMenu_Click(object? sender, RoutedEventArgs e) => AddBiblesMenu.Open(BibleDownloadButton);

    private void AddPassageCancel_Click(object? sender, RoutedEventArgs e) => AddPassagePopup.IsOpen = false;

    private void BibleHistoryButton_Click(object? sender, RoutedEventArgs e) => BibleHistoryPopup.IsOpen = true;

    // ── La caja de la cita ───────────────────────────────────────

    /// <summary>What Enter and ↓ do is <see cref="BibleSearchKeys"/>'; opening the history is done here.</summary>
    private void OnQueryKey(object? sender, KeyEventArgs e)
    {
        BibleBoxKey? key = e.Key switch
        {
            Key.Enter => BibleBoxKey.Enter,
            Key.Down => BibleBoxKey.Down,
            _ => null,
        };
        if (key is not { } known || _vm is null)
            return;

        var action = _vm.PressBibleQueryKey(known, e.KeyModifiers == KeyModifiers.None);
        if (action == BibleBoxAction.OpenHistory)
            BibleHistoryPopup.IsOpen = true;
        if (action != BibleBoxAction.LeaveIt)
            e.Handled = true;
    }

    /// <summary>
    /// Enter on a half-typed book writes its full name into the box; putting
    /// the caret after it lets the operator type the chapter straight on.
    /// </summary>
    private void OnQueryKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            BibleQueryBox.CaretIndex = BibleQueryBox.Text?.Length ?? 0;
    }

    /// <summary>A click puts the caret somewhere: the arrows are for the text again.</summary>
    private void OnQueryPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_vm is not null)
            _vm.ArrowsDriveSlidesFromSearch = false;
    }

    // ── El historial ─────────────────────────────────────────────

    /// <summary>Opens with the newest entry ready: arrows move, Enter projects.</summary>
    private void ChooseNewestEntry()
    {
        if (HistoryListBox.ItemCount == 0)
            return;

        if (HistoryListBox.SelectedIndex < 0)
            HistoryListBox.SelectedIndex = 0;
        HistoryListBox.ContainerFromIndex(HistoryListBox.SelectedIndex)?.Focus();
    }

    private KeyBinding HistoryKey(Key key, BibleHistoryListKey which) => new()
    {
        Gesture = new KeyGesture(key),
        Command = new RelayCommand(
            () => PressHistoryKey(which),
            () => BibleSearchKeys.ForHistory(which, HistoryListBox.SelectedItem is BibleHistoryEntry)
                  != BibleHistoryListAction.LeaveIt),
    };

    private void PressHistoryKey(BibleHistoryListKey which)
    {
        var entry = HistoryListBox.SelectedItem as BibleHistoryEntry;
        switch (BibleSearchKeys.ForHistory(which, entry is not null))
        {
            case BibleHistoryListAction.Close:
                BibleHistoryPopup.IsOpen = false;
                BibleQueryBox.Focus();
                break;
            case BibleHistoryListAction.Project:
                BibleHistoryPopup.IsOpen = false;
                _vm?.ProjectHistoryEntryCommand.Execute(entry);
                break;
        }
    }

    /// <summary>One click loads the chapter and marks the verse; a double click projects it.</summary>
    private void OnHistoryPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_vm is null || !e.GetCurrentPoint(HistoryListBox).Properties.IsLeftButtonPressed
            || RowOf(e.Source) is not { DataContext: BibleHistoryEntry entry })
            return;

        if (e.ClickCount == 2)
        {
            BibleHistoryPopup.IsOpen = false;
            _vm.ProjectHistoryEntryCommand.Execute(entry);
            e.Handled = true;
        }
        else
        {
            _vm.OpenHistoryEntryCommand.Execute(entry);
        }
    }

    // ── Los resultados por texto ─────────────────────────────────

    /// <summary>«Ver antes de proyectar»: the double click on the marked verse projects it.</summary>
    private void OnVersePressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount == 2 && e.GetCurrentPoint(ChaptersAndVerses).Properties.IsLeftButtonPressed
            && (e.Source as Visual)?.GetSelfAndVisualAncestors().OfType<Button>().FirstOrDefault()
                is { DataContext: VerseOption verse }
            && _vm?.ConfirmVerse(verse) == true)
            e.Handled = true;
    }

    /// <summary>A double click on a found verse projects it and loads its chapter.</summary>
    private void OnResultPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount != 2 || _vm is null || !e.GetCurrentPoint(BibleResultsList).Properties.IsLeftButtonPressed
            || RowOf(e.Source) is not { DataContext: BibleVerseResult result })
            return;

        _vm.ProjectBibleResultCommand.Execute(result);
        e.Handled = true;
    }

    private void OnResultKey(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.KeyModifiers != KeyModifiers.None || _vm is null
            || BibleResultsList.SelectedItem is not BibleVerseResult result)
            return;

        _vm.ProjectBibleResultCommand.Execute(result);
        e.Handled = true;
    }

    private static ListBoxItem? RowOf(object? source) =>
        (source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true);
}
