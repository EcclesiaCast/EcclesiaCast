using Avalonia;
using Avalonia.Controls;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// Multivista (batch 28h): the congregation's screen and the stage side by
/// side, only to look at, in the Avalonia pair of WPF's <c>MultiviewWindow</c>.
/// One at a time (<see cref="Services.MultiviewDialog"/>); it remembers its
/// size and place, also on another monitor, under the same name as WPF.
/// </summary>
public sealed partial class MultiviewWindow : Window
{
    private readonly ISettingsStore _settings;

    // The size and place of the window while it is normal: a maximized window
    // has no size to go back to in Avalonia, so this is what is saved then.
    private MultiviewPlace? _normal;

    // The saved place was under the output or the stage: where it opened
    // instead, so as to keep the saved one while it is not moved from there.
    private bool _movedAside;
    private MultiviewPlace? _openedAt;

    /// <param name="covered">
    /// The screens the output and the stage are on right now: their windows
    /// stay on top of everything, so a place saved there is not used.
    /// </param>
    public MultiviewWindow(ISettingsStore settings, IReadOnlyList<DisplayInfo>? covered = null)
    {
        InitializeComponent();
        _settings = settings;
        var saved = MultiviewPlace.Parse(settings.Get(MultiviewPlace.Key), MinWidth, MinHeight);
        _movedAside = saved is not null && covered?.Any(saved.LiesOn) == true;
        PlaceFrom(_movedAside ? null : saved);
        Opened += (_, _) =>
        {
            Remember();
            _openedAt = _normal;
        };
        PositionChanged += (_, _) => Remember();
        SizeChanged += (_, _) => Remember();
    }

    /// <summary>What draws the stream's cell; null leaves it saying it cannot.</summary>
    internal IWebBrowserFactory? Web
    {
        set => BroadcastBox.Factory = value;
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        // With the stream under it the stage has the upper half, as in WPF.
        var stream = DataContext is MainViewModel { HasBroadcastView: true };
        Grid.SetRowSpan(StageCell, stream ? 1 : 3);
    }

    /// <summary>The window went to the place saved last time (it is not centred on anything).</summary>
    internal bool WasPlaced { get; private set; }

    private void Remember()
    {
        if (WindowState == WindowState.Normal)
            _normal = new MultiviewPlace(Position.X, Position.Y, Width, Height, Maximized: false);
    }

    /// <summary>
    /// Under a full-screen output or stage it cannot be seen: it moves to the
    /// middle of the operator's window. The place it had is the one that is kept.
    /// </summary>
    internal void ComeOutFrom(IReadOnlyList<DisplayInfo> covered, Window? operatorWindow)
    {
        Remember();
        if (operatorWindow is null || _normal is not { } here || !covered.Any(here.LiesOn))
            return;

        var scale = operatorWindow.RenderScaling;
        var left = operatorWindow.Position.X + (int)Math.Max(0, (operatorWindow.Bounds.Width - here.Width) * scale / 2);
        var top = operatorWindow.Position.Y + (int)Math.Max(0, (operatorWindow.Bounds.Height - here.Height) * scale / 2);
        // With a single screen the operator's is covered too: there is nowhere better.
        if (covered.Any((here with { Left = left, Top = top }).LiesOn))
            return;

        _settings.Set(MultiviewPlace.Key, (here with { Maximized = WindowState == WindowState.Maximized }).Format());
        WindowState = WindowState.Normal;
        Position = new PixelPoint(left, top);
        Remember();
        _movedAside = true;
        _openedAt = _normal;
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        Remember();
        var place = _normal ?? new MultiviewPlace(Position.X, Position.Y, Width, Height, Maximized: false);
        if (_movedAside && WindowState != WindowState.Maximized && place == _openedAt)
            return;

        _settings.Set(MultiviewPlace.Key, (place with { Maximized = WindowState == WindowState.Maximized }).Format());
    }

    /// <summary>The saved place, only if it still falls on a screen (a monitor may be gone).</summary>
    private void PlaceFrom(MultiviewPlace? place)
    {
        if (place is null || Screens.All.Count == 0)
            return;

        var left = Screens.All.Min(s => s.Bounds.X);
        var top = Screens.All.Min(s => s.Bounds.Y);
        var right = Screens.All.Max(s => s.Bounds.Right);
        var bottom = Screens.All.Max(s => s.Bounds.Bottom);
        if (!place.FallsOn(left, top, right - left, bottom - top))
            return;

        WindowStartupLocation = WindowStartupLocation.Manual;
        WasPlaced = true;
        // Opened maximized and closed without leaving that state, this is still
        // the place to go back to (WPF's RestoreBounds).
        _normal = place with { Maximized = false };
        Position = new PixelPoint((int)place.Left, (int)place.Top);
        Width = place.Width;
        Height = place.Height;
        if (place.Maximized)
            WindowState = WindowState.Maximized;
    }
}
