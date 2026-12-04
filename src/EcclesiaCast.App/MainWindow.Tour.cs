using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using EcclesiaCast.App.Controls;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.Core.Ui;

namespace EcclesiaCast.App;

/// <summary>
/// The welcome tour and the tutorials (<see cref="Controls.WelcomeTourOverlay"/>)
/// over this window. What each step needs and how it all goes back is
/// <see cref="TourDirector"/>'s; the window finds the parts by name, opens what
/// it is asked to and draws. The welcome tour opens by itself once, the first
/// time the program opens (see App), and from Ayuda → «Recorrido del
/// programa»; each tutorial starts from Ayuda → «Tutoriales».
/// </summary>
public partial class MainWindow : ITourStage
{
    private TourDirector? _tourDirector;

    // What the current step opened, so the next step can close it.
    private MenuItem? _tourMenu;
    private ContextMenu? _tourContext;
    private Popup? _tourPopup;
    private FrameworkElement? _tourPopupAnchor;
    private Window? _tourWindow;
    private Func<MainViewModel, string, Window?>? _tutorialWindows;
    private TourPulse? _tourPulse;
    private int _tourPulseGeneration;

    /// <summary>Starts the tour from its greeting; does nothing if it is already on.</summary>
    public void StartWelcomeTour() => StartTour(null);

    /// <summary>
    /// Starts one of the Ayuda → «Tutoriales» (a short tour over the real
    /// window, from a text file); does nothing if a tour is already on.
    /// </summary>
    public void StartTutorial(Tutorial tutorial) =>
        StartTour((DataContext as MainViewModel)?.StepsOfTutorial(tutorial) ?? tutorial.Steps);

    private void StartTour(IReadOnlyList<TourStep>? steps)
    {
        if (Tour.IsRunning)
            return;

        _tourDirector = DataContext is MainViewModel vm ? new TourDirector(vm, _layout, this) : null;
        PreviewKeyDown += TourKeys;
        Tour.Finished += TourFinished;
        Tour.ExtraSpot = TourExtraSpot;
        Tour.KeepClear = TourKeepClear;
        Tour.Start(WindowContent, FindTourPart, step => _tourDirector?.Prepare(step), steps);
    }

    private FrameworkElement? FindTourPart(string part) => FindName(TourParts.ElementOf(part)) as FrameworkElement;

    // ── Lo que el recorrido le pide a la ventana ─────────────────

    bool ITourStage.IsInside(string element, string section)
    {
        if (FindName(element) is not DependencyObject part || FindName(section) is not DependencyObject whole)
            return false;

        for (DependencyObject? at = part; at is not null; at = LogicalTreeHelper.GetParent(at))
        {
            if (ReferenceEquals(at, whole))
                return true;
        }

        return false;
    }

    string? ITourStage.ChosenToolTab => ToolsTabs.Children.OfType<RadioButton>().FirstOrDefault(r => r.IsChecked == true)?.Name;

    void ITourStage.ChooseToolTab(string name)
    {
        if (FindName(name) is RadioButton tab)
            tab.IsChecked = true;
    }

    void ITourStage.CaptureSizes() => CaptureSizes();

    void ITourStage.ApplyLayout() => ApplyLayout();

    void ITourStage.SaveLayout() => SaveLayoutOptions();

    void ITourStage.CloseOpened() => CloseTourExtras();

    void ITourStage.OpenMenu(string name)
    {
        if (FindName(name) is MenuItem menu)
        {
            menu.IsSubmenuOpen = true;
            _tourMenu = menu;
        }
    }

    void ITourStage.OpenAddMenu()
    {
        if (BuildAddSongMenu(SongsAddButton) is { } add)
        {
            add.IsOpen = true;
            _tourContext = add;
        }
    }

    void ITourStage.OpenBibleHistory()
    {
        BibleHistoryPopup.IsOpen = true;
        _tourPopup = BibleHistoryPopup;
        _tourPopupAnchor = BibleQueryRow;
    }

    void ITourStage.OpenWindow(string id)
    {
        if (DataContext is MainViewModel vm)
            OpenTourWindow(vm, id);
    }

    void ITourStage.Highlight(string? element)
    {
        ClearTourPulse();
        if (element is null || _tourWindow is not { } window)
            return;

        // The window lays itself out after it opens: frame the element once it has.
        var generation = ++_tourPulseGeneration;
        window.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, () =>
        {
            if (generation == _tourPulseGeneration && ReferenceEquals(_tourWindow, window)
                && window.FindName(element) is FrameworkElement found)
                _tourPulse = TourPulse.Show(found);
        });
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

        var main = MainBoundsInDips();
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = Math.Max(main.X, main.Right - window.Width - 24);
        window.Top = Math.Max(main.Y, main.Y + (main.Height - window.Height) / 2);
        window.ShowInTaskbar = false;
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_tourWindow, window))
            {
                _tourWindow = null;
                ClearTourPulse();
            }
        };
        _tourWindow = window;
        window.Show();

        // The new window took the keyboard; give it back to the card.
        Dispatcher.BeginInvoke(() =>
        {
            Activate();
            Tour.FocusNext();
        }, DispatcherPriority.ApplicationIdle);
    }

    private Rect MainBoundsInDips()
    {
        var topLeft = PointToScreen(new Point(0, 0));
        var scale = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice;
        var origin = scale?.Transform(topLeft) ?? topLeft;
        return new Rect(origin, new Size(ActualWidth, ActualHeight));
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
            menu.IsSubmenuOpen = false;
        _tourMenu = null;

        if (_tourContext is { } context)
            context.IsOpen = false;
        _tourContext = null;

        if (_tourPopup is { } popup)
            popup.IsOpen = false;
        _tourPopup = null;
        _tourPopupAnchor = null;

        if (_tourWindow is { } window)
        {
            _tourWindow = null;
            window.Close();
        }
    }

    /// <summary>The drop-down of an open menu is lit with its header, so the card never covers it.</summary>
    private Rect? TourExtraSpot(TourStep step)
    {
        FrameworkElement? anchor = null;
        FrameworkElement? child = null;
        if (_tourMenu is { } menu)
        {
            anchor = menu;
            child = (menu.Template.FindName("PART_Popup", menu) as Popup)?.Child as FrameworkElement;
        }
        else if (_tourContext is { } context)
        {
            anchor = context.PlacementTarget as FrameworkElement;
            child = context;
        }
        else if (_tourPopup is { } popup)
        {
            anchor = _tourPopupAnchor;
            child = popup.Child as FrameworkElement;
        }

        if (anchor is null || child is null || !anchor.IsVisible)
            return null;

        child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = child.DesiredSize;
        var bounds = anchor.TransformToVisual(Tour).TransformBounds(new Rect(anchor.RenderSize));
        return new Rect(bounds.X, bounds.Bottom, Math.Max(size.Width, 1), Math.Max(size.Height, 1));
    }

    /// <summary>Where the window the step opened sits over this one, so the card goes to the other side.</summary>
    private Rect? TourKeepClear(TourStep step)
    {
        if (_tourWindow is not { IsLoaded: true } window)
            return null;

        var from = Tour.PointFromScreen(window.PointToScreen(new Point(0, 0)));
        var to = Tour.PointFromScreen(window.PointToScreen(new Point(window.ActualWidth, window.ActualHeight)));
        return new Rect(from, to);
    }

    /// <summary>
    /// While the tour is on, every key goes to it first, wherever the focus
    /// was: F1 or Esc must not reach the projection behind it.
    /// </summary>
    private void TourKeys(object sender, KeyEventArgs e) => Tour.HandleKey(e);

    private void TourFinished(object? sender, EventArgs e)
    {
        PreviewKeyDown -= TourKeys;
        Tour.Finished -= TourFinished;
        _tourDirector = null;
    }

    private void WelcomeTour_Click(object sender, RoutedEventArgs e) => StartWelcomeTour();

    /// <summary>
    /// Ayuda → «Tutoriales ▸»: one item per tutorial (<see cref="TutorialMenus"/>),
    /// filled when Ayuda opens, so a file dropped in the folder shows up at once.
    /// </summary>
    private void HelpMenu_SubmenuOpened(object sender, RoutedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, sender) || DataContext is not MainViewModel vm)
            return;

        TutorialsMenu.Items.Clear();
        AddRows(TutorialsMenu, TutorialMenus.Rows(vm, StartTutorial));
    }
}
