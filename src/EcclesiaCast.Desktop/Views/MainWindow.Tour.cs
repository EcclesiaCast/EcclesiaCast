using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Ui;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The welcome tour and the tutorials (<see cref="WelcomeTourOverlay"/>) over
/// this window, as App/MainWindow.Tour.cs: what each step needs and how it all
/// goes back is <see cref="TourDirector"/>'s; the window finds the parts by
/// name, opens what it is asked to and draws.
/// </summary>
public sealed partial class MainWindow : ITourStage
{
    private TourDirector? _tourDirector;

    // What the current step opened, so the next step can close it.
    private MenuItem? _tourMenu;
    private ContextMenu? _tourContext;
    private Popup? _tourPopup;
    private Control? _tourPopupAnchor;
    // Popups kept from closing by a press on the card, and how they were.
    private readonly List<(Popup Popup, bool LightDismiss)> _tourHeldOpen = [];
    private Window? _tourWindow;
    private Func<MainViewModel, string, Window?>? _tutorialWindows;
    private TourPulse? _tourPulse;
    private int _tourPulseGeneration;

    // The shortcuts of the window, put away while the tour is on.
    private List<KeyBinding>? _keysPutAway;

    internal WelcomeTourOverlay TourLayer => Tour;

    /// <summary>The window a step opened, for the tests.</summary>
    internal Window? TourWindow => _tourWindow;

    /// <summary>The menu, list or popup a step opened, for the tests.</summary>
    internal (MenuItem? Menu, ContextMenu? Context, Popup? Popup) TourOpened => (_tourMenu, _tourContext, _tourPopup);

    /// <summary>The frame on the window a step opened, for the tests.</summary>
    internal TourPulse? TourFrame => _tourPulse;

    /// <summary>Starts the tour from its greeting; does nothing if it is already on.</summary>
    public void StartWelcomeTour() => StartTour(null);

    /// <summary>Starts one of the Ayuda → «Tutoriales», with the steps there are on this system.</summary>
    public void StartTutorial(Tutorial tutorial) => StartTour(_vm?.StepsOfTutorial(tutorial) ?? tutorial.Steps);

    private void StartTour(IReadOnlyList<TourStep>? steps)
    {
        if (Tour.IsRunning)
            return;

        _tourDirector = _vm is { } vm ? new TourDirector(vm, _layout, this) : null;
        // Shortcuts run before any handler of the key: F1 or Esc would reach
        // the projection behind the tour.
        // The web page may have the keyboard, and some of them already.
        WebPanelView?.LeavePage();
        GiveShortcutsBack();
        _keysPutAway = [.. KeyBindings];
        KeyBindings.Clear();
        Tour.Finished += TourFinished;
        Tour.WelcomeSteps = _vm?.WelcomeStepsHere();
        Tour.ExtraSpot = TourExtraSpot;
        Tour.KeepClear = TourKeepClear;
        Tour.Start(WindowContent, FindTourPart, step => _tourDirector?.Prepare(step), steps);
    }

    private void TourFinished(object? sender, EventArgs e)
    {
        Tour.Finished -= TourFinished;
        _tourDirector = null;
        if (_keysPutAway is { } keys)
            KeyBindings.AddRange(keys);
        _keysPutAway = null;
        SyncShortcutsWithWebFocus();
    }

    /// <summary>The keys of a window a step opened: the tour answers them too.</summary>
    private void OnTourKey(object? sender, KeyEventArgs e)
    {
        if (Tour.IsRunning)
            Tour.HandleKey(e);
    }

    internal Control? FindTourPart(string part) => ElementNamed(this, TourParts.ElementOf(part));

    /// <summary>
    /// The element of that name in a window, wherever it is: the blocks are
    /// user controls with names of their own. The one on show, if several.
    /// </summary>
    internal static Control? ElementNamed(Window window, string name)
    {
        Control? found = null;
        foreach (var element in window.GetLogicalDescendants().OfType<Control>())
        {
            if (element.Name != name)
                continue;
            if (element.IsEffectivelyVisible)
                return element;
            found ??= element;
        }

        return found;
    }

    // ── Lo que el recorrido le pide a la ventana ─────────────────

    bool ITourStage.IsInside(string element, string section)
    {
        if (ElementNamed(this, element) is not { } part || ElementNamed(this, section) is not { } whole)
            return false;

        for (ILogical? at = part; at is not null; at = at.LogicalParent)
        {
            if (ReferenceEquals(at, whole))
                return true;
        }

        return false;
    }

    string? ITourStage.ChosenToolTab => ToolsTabs.Children.OfType<RadioButton>().FirstOrDefault(r => r.IsChecked == true)?.Name;

    void ITourStage.ChooseToolTab(string name)
    {
        if (ElementNamed(this, name) is RadioButton tab)
            tab.IsChecked = true;
    }

    void ITourStage.CaptureSizes() => CaptureSizes();

    void ITourStage.ApplyLayout() => ApplyLayout();

    void ITourStage.SaveLayout() => SaveLayoutOptions();

    void ITourStage.CloseOpened() => CloseTourExtras();

    void ITourStage.OpenMenu(string name)
    {
        if (ElementNamed(this, name) is MenuItem menu)
        {
            if (DropDownOf(menu) is { } dropDown)
                HoldOpen(dropDown);
            menu.IsSubMenuOpen = true;
            _tourMenu = menu;
        }
    }

    private static Popup? DropDownOf(MenuItem menu) => menu.GetVisualDescendants().OfType<Popup>().FirstOrDefault();

    /// <summary>A press outside would close it and be lost: the one on «Siguiente», say.</summary>
    private void HoldOpen(Popup popup)
    {
        _tourHeldOpen.Add((popup, popup.IsLightDismissEnabled));
        popup.IsLightDismissEnabled = false;
    }

    void ITourStage.OpenAddMenu()
    {
        if (_vm is { } vm && ElementNamed(this, TourParts.SongsAddButton) is { } button)
        {
            var menu = MenuOf(LibraryMenus.AddSong(vm));
            menu.PlacementTarget = button;
            // Only to be looked at: the keys go on being the tour's.
            menu.Focusable = false;
            menu.Open(button);
            _tourContext = menu;
        }
    }

    void ITourStage.OpenBibleHistory()
    {
        if (ElementNamed(this, "BibleHistoryCard")?.Parent is not Popup popup)
            return;

        HoldOpen(popup);
        popup.IsOpen = true;
        _tourPopup = popup;
        _tourPopupAnchor = ElementNamed(this, TourParts.BibleQueryRow);
    }

    void ITourStage.OpenWindow(string id)
    {
        if (_vm is { } vm)
            OpenTourWindow(vm, id);
    }

    void ITourStage.Highlight(string? element)
    {
        ClearTourPulse();
        if (element is null || _tourWindow is not { } window)
            return;

        // The window lays itself out after it opens: frame the element once it has.
        var generation = ++_tourPulseGeneration;
        Dispatcher.UIThread.Post(() =>
        {
            if (generation == _tourPulseGeneration && ReferenceEquals(_tourWindow, window)
                && ElementNamed(window, element) is { } found)
                _tourPulse = TourPulse.Show(found);
        }, DispatcherPriority.Background);
    }

    /// <summary>What builds the windows a tutorial opens (see <see cref="Services.TutorialWindows"/>).</summary>
    public void AttachTutorialWindows(Func<MainViewModel, string, Window?> create) => _tutorialWindows = create;

    /// <summary>
    /// Opens one of the program's windows beside the card, not on top of it: it
    /// goes to the right edge of this window, and the card keeps to the left.
    /// It is not modal, so the card keeps answering to Next.
    /// </summary>
    private void OpenTourWindow(MainViewModel vm, string id)
    {
        var window = _tutorialWindows?.Invoke(vm, id);
        if (window is null)
            return;

        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.ShowInTaskbar = false;
        window.Opened += (_, _) =>
        {
            var left = Math.Max(0, ClientSize.Width - window.ClientSize.Width - 24);
            var top = Math.Max(0, (ClientSize.Height - window.ClientSize.Height) / 2);
            window.Position = this.PointToScreen(new Point(left, top));

            // The new window took the keyboard; give it back to the card.
            Dispatcher.UIThread.Post(() =>
            {
                if (!Tour.IsRunning)
                    return;
                Activate();
                Tour.FocusNext();
            }, DispatcherPriority.Background);
        };
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_tourWindow, window))
            {
                _tourWindow = null;
                ClearTourPulse();
            }
        };
        // The keys of the tour work from the window it opened too.
        window.AddHandler(KeyDownEvent, OnTourKey, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        _tourWindow = window;
        window.Show(this);
    }

    private void ClearTourPulse()
    {
        _tourPulseGeneration++;
        _tourPulse?.Remove();
        _tourPulse = null;
    }

    private void CloseTourExtras()
    {
        ClearTourPulse();

        if (_tourMenu is { } menu)
            menu.IsSubMenuOpen = false;
        _tourMenu = null;

        _tourContext?.Close();
        _tourContext = null;

        if (_tourPopup is { } popup)
            popup.IsOpen = false;
        _tourPopup = null;
        _tourPopupAnchor = null;

        foreach (var (held, lightDismiss) in _tourHeldOpen)
            held.IsLightDismissEnabled = lightDismiss;
        _tourHeldOpen.Clear();

        if (_tourWindow is { } window)
        {
            _tourWindow = null;
            window.Close();
        }
    }

    /// <summary>The drop-down of an open menu is lit with its header, so the card never covers it.</summary>
    private Rect? TourExtraSpot(TourStep step)
    {
        Control? anchor = null;
        Control? child = null;
        if (_tourMenu is { } menu)
        {
            anchor = menu;
            child = DropDownOf(menu)?.Child;
        }
        else if (_tourContext is { } context)
        {
            anchor = context.PlacementTarget;
            child = context;
        }
        else if (_tourPopup is { } popup)
        {
            anchor = _tourPopupAnchor;
            child = popup.Child;
        }

        if (anchor is not { IsEffectivelyVisible: true } || child is null || anchor.TransformToVisual(Tour) is not { } toTour)
            return null;

        var size = child.Bounds.Width > 0 ? child.Bounds.Size : child.DesiredSize;
        var bounds = new Rect(anchor.Bounds.Size).TransformToAABB(toTour);
        return new Rect(bounds.X, bounds.Bottom, Math.Max(size.Width, 1), Math.Max(size.Height, 1));
    }

    /// <summary>Where the window the step opened sits over this one, so the card goes to the other side.</summary>
    private Rect? TourKeepClear(TourStep step)
    {
        if (_tourWindow is not { IsVisible: true } window)
            return null;

        return new Rect(Tour.PointToClient(window.PointToScreen(default)), window.ClientSize);
    }
}
