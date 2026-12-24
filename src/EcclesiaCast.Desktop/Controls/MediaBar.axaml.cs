using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The media bar under its header (WPF's MainWindow, «Barra de medios»): the
/// tabs, the cards and the controls of the background on the screen. It
/// decides nothing: what a click does and what is picked are
/// <see cref="MainViewModel"/>'s, the menus <see cref="MediaMenus"/>' and the
/// keys <see cref="MediaBarKeys"/>'. Here the pointer and the keys are read,
/// and the cards are painted picked or on the screen when that changes.
/// </summary>
public sealed partial class MediaBar : UserControl
{
    private MainViewModel? _vm;

    /// <summary>The modifiers held at the last press on a card: the click that follows reads them.</summary>
    private KeyModifiers _pressModifiers;

    public MediaBar()
    {
        InitializeComponent();
        // Tunnelling: the scroll viewer would take the wheel to scroll first.
        MediaScroll.AddHandler(PointerWheelChangedEvent, OnWheel, RoutingStrategies.Tunnel);
        // The card is a button and takes the press for itself: read it on the way down.
        MediaCards.AddHandler(PointerPressedEvent, OnCardPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        MediaCards.AddHandler(Button.ClickEvent, OnCardClick);
        // The right button, or the menu key, on a card or on a tab.
        MediaCards.AddHandler(ContextRequestedEvent, OnCardMenu);
        MediaTabsList.AddHandler(ContextRequestedEvent, OnTabMenu);
        AttachTabsSplitter();
        // A card that appears (the bar is filled again after almost every
        // change) takes its state and its fill picture.
        MediaCards.ContainerPrepared += (_, e) =>
            Dispatcher.UIThread.Post(() => Paint(e.Container), DispatcherPriority.Loaded);
        AddBarKey(Key.A, CommandModifiers, MediaBarKey.SelectAll);
        AddBarKey(Key.Delete, KeyModifiers.None, MediaBarKey.Delete);
        // A Mac keyboard has no Supr: ⌘ + borrar takes out what is picked (fn + borrar is Supr).
        if (CommandKey.IsMac)
            AddBarKey(Key.Back, CommandModifiers, MediaBarKey.Delete);
        AddBarKey(Key.Escape, KeyModifiers.None, MediaBarKey.Escape);
        SetUpBandAndDrag();
        DataContextChanged += (_, _) => Follow(DataContext as MainViewModel);
    }

    /// <summary>Ctrl in Windows, ⌘ on the Mac.</summary>
    private static KeyModifiers CommandModifiers => CommandKey.Modifiers;

    private void Follow(MainViewModel? vm)
    {
        if (_vm is not null)
        {
            _vm.MediaSelectionChanged -= OnSelectionChanged;
            _vm.PropertyChanged -= OnViewModelChanged;
        }

        _vm = vm;
        if (vm is null)
            return;

        vm.MediaSelectionChanged += OnSelectionChanged;
        vm.PropertyChanged += OnViewModelChanged;
    }

    private void OnSelectionChanged(object? sender, EventArgs e) => PaintAll();

    /// <summary>The cards look again only when what is on the screen changes.</summary>
    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.LiveMediaId))
            PaintAll();
    }

    // ── Cómo se ve cada tarjeta ──────────────────────────────────

    /// <summary>The cards that exist right now, with their media.</summary>
    private IEnumerable<(Button Card, MediaItem Media)> Cards()
    {
        foreach (var container in MediaCards.GetRealizedContainers())
        {
            if (CardIn(container) is { DataContext: MediaItem media } card)
                yield return (card, media);
        }
    }

    private static Button? CardIn(Control container) =>
        container.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Classes.Contains("media"));

    private void PaintAll()
    {
        foreach (var (card, media) in Cards())
            PaintCard(card, media);
    }

    private void Paint(Control container)
    {
        if (CardIn(container) is not { DataContext: MediaItem media } card)
            return;

        PaintCard(card, media);
        card.PointerEntered -= OnCardEntered;
        card.PointerEntered += OnCardEntered;
        // The few media that fill the screen around themselves: the fill
        // picture, as WPF's MediaCard_Loaded.
        if (_vm is not null && media.FillMediaId is int fillId
            && card.GetVisualDescendants().OfType<FramedMediaPreview>().FirstOrDefault() is { } preview)
            preview.FillMedia = media.FillsWithSelf || media.FillsWithOwnVideo ? media : _vm.FindMedia(fillId);
    }

    /// <summary>Picked and on the screen, the classes the styles of MediaBar.axaml paint.</summary>
    private void PaintCard(Button card, MediaItem media)
    {
        if (_vm is null)
            return;

        card.Classes.Set("selected", _vm.MediaSelection.Contains(media.Id));
        card.Classes.Set("live", _vm.LiveMediaId == media.Id);
    }

    // ── El mouse ─────────────────────────────────────────────────

    /// <summary>For the tests: the picture being read ahead, if any.</summary>
    internal Task ReadingAhead { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// The mouse stayed on a card: its picture is read ahead, so projecting it
    /// does not wait for the file (WPF's MediaCard_MouseEnter).
    /// </summary>
    private void OnCardEntered(object? sender, PointerEventArgs e)
    {
        if (sender is Button { DataContext: MediaItem media } card)
            ReadingAhead = ReadAheadAsync(card, media);
    }

    private static async Task ReadAheadAsync(Button card, MediaItem media)
    {
        await Task.Delay(150);
        if (card.IsPointerOver)
            await Services.Pictures.PrefetchAsync(media);
    }

    private void OnCardPressed(object? sender, PointerPressedEventArgs e)
    {
        if (CardAt(e.Source) is not { DataContext: MediaItem media })
            return;

        // With «Ver antes de proyectar» on, the double click on the media that waits
        // on the PREVIEW puts it on (its second click must not choose it again).
        if (e.ClickCount == 2 && e.KeyModifiers == KeyModifiers.None
            && e.GetCurrentPoint(MediaCards).Properties.IsLeftButtonPressed && _vm?.ConfirmMedia(media) == true)
        {
            e.Handled = true;
            return;
        }

        _pressModifiers = e.KeyModifiers;
        RememberCardPress(e, media);
    }

    /// <summary>
    /// A plain click projects, as always, and leaves only this card picked.
    /// With ⌘ (Ctrl in Windows) or Mayús it only picks (adds or takes out; the
    /// stretch from the last one), the way the Finder and the Explorer do.
    /// </summary>
    private void OnCardClick(object? sender, RoutedEventArgs e)
    {
        if (_vm is not { } vm || CardAt(e.Source) is not { DataContext: MediaItem media })
            return;

        e.Handled = true;
        var modifiers = _pressModifiers;
        _pressModifiers = KeyModifiers.None;
        if (vm.ClickMedia(media,
                ctrl: (modifiers & CommandModifiers) != 0,
                shift: modifiers.HasFlag(KeyModifiers.Shift)))
            vm.ClickMediaCard(media);
    }

    /// <summary>⌘ (Ctrl in Windows) and the wheel over the bar: bigger or smaller cards.</summary>
    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        if (_vm is null || e.Delta.Y == 0 || (e.KeyModifiers & CommandModifiers) == 0)
            return;

        _vm.MediaCardScale = CardZoom.Nudge(_vm.MediaCardScale, Math.Sign(e.Delta.Y), CardZoom.MediaMin, CardZoom.MediaMax);
        e.Handled = true;
    }

    /// <summary>The card an event comes from, null from anywhere else of the bar.</summary>
    private static Button? CardAt(object? source) =>
        (source as Visual)?.GetSelfAndVisualAncestors().OfType<Button>()
            .FirstOrDefault(b => b.Classes.Contains("media"));

    // ── Los menús ────────────────────────────────────────────────

    /// <summary>The menu last opened over a card or a tab.</summary>
    internal ContextMenu? OpenMenu { get; private set; }

    /// <summary>
    /// The menu of a card. A card that is not picked is picked alone first, so
    /// the menu acts on what was clicked; its rows depend on how things are now.
    /// </summary>
    private void OnCardMenu(object? sender, ContextRequestedEventArgs e)
    {
        if (_vm is not { } vm || CardAt(e.Source) is not { DataContext: MediaItem media } card)
            return;

        e.Handled = true;
        vm.SelectMediaForMenu(media);
        Open(MediaMenus.Card(vm, media), card, e);
    }

    /// <summary>The menu of a tab, with its words as the tab is now.</summary>
    private void OnTabMenu(object? sender, ContextRequestedEventArgs e)
    {
        if (_vm is not { } vm
            || (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not { DataContext: string tab } row)
            return;

        e.Handled = true;
        Open(MediaMenus.Tab(vm, tab), row, e);
    }

    private void Open(IReadOnlyList<MenuRow> rows, Control anchor, ContextRequestedEventArgs e)
    {
        OpenMenu?.Close();
        OpenMenu = MainWindow.MenuOf(rows);
        OpenMenu.Placement = e.TryGetPosition(anchor, out _) ? PlacementMode.Pointer : PlacementMode.Bottom;
        OpenMenu.PlacementTarget = anchor;
        OpenMenu.Open(anchor);
    }

    // ── Las teclas ───────────────────────────────────────────────

    /// <summary>
    /// ⌘+A, Supr and Esc once the focus is on a card or the bar's empty space.
    /// The window's own shortcuts (Esc switches the output off) run before any
    /// handler of the key, so the bar has its own, found first; while the bar
    /// has nothing to do with the key, it is off and the key goes on to the
    /// window. Inside a box (the blur) the keys are the box's.
    /// </summary>
    private void AddBarKey(Key key, KeyModifiers modifiers, MediaBarKey barKey)
    {
        var command = new RelayCommand(
            () =>
            {
                if (_vm is not null)
                    MediaBarKeys.Press(_vm, barKey);
            },
            () => _vm is not null
                  && TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is not TextBox
                  && MediaBarKeys.Takes(_vm, barKey));
        KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(key, modifiers), Command = command });
    }
}
