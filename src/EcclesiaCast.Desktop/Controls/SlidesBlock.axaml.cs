using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Views;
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
    private MainViewModel? _vm;

    public SlidesBlock()
    {
        InitializeComponent();
        // Tunnelling: the scroll viewer would take the wheel to scroll first.
        SlidesScroll.AddHandler(PointerWheelChangedEvent, OnWheel, RoutingStrategies.Tunnel);
        // The right button, or the menu key on a card with the keyboard.
        SlideGrid.AddHandler(ContextRequestedEvent, OnCardMenu);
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
        {
            _vm.PropertyChanged -= OnViewModelChanged;
            _vm.LyricsMatchFocused -= OnLyricsMatchFocused;
            _vm.Slides.CollectionChanged -= OnSlidesChanged;
        }

        _vm = vm;
        if (vm is null)
            return;

        vm.PropertyChanged += OnViewModelChanged;
        vm.LyricsMatchFocused += OnLyricsMatchFocused;
        vm.Slides.CollectionChanged += OnSlidesChanged;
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
        var command = Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers
                      ?? KeyModifiers.Control;
        if (_vm is null || e.Delta.Y == 0 || (e.KeyModifiers & command) == 0)
            return;

        _vm.SlideCardScale = CardZoom.Nudge(_vm.SlideCardScale, Math.Sign(e.Delta.Y), CardZoom.SlidesMin, CardZoom.SlidesMax);
        e.Handled = true;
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

    private void SongBackground_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm is not null)
            MainWindow.OpenRows(SongBackgroundButton, LibraryMenus.SongBackground(_vm));
    }
}
