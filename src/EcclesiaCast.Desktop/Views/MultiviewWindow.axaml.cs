using Avalonia;
using Avalonia.Controls;
using EcclesiaCast.Core.Abstractions;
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

    public MultiviewWindow(ISettingsStore settings)
    {
        InitializeComponent();
        _settings = settings;
        PlaceFrom(MultiviewPlace.Parse(settings.Get(MultiviewPlace.Key), MinWidth, MinHeight));
        Opened += (_, _) => Remember();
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

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        Remember();
        var place = _normal ?? new MultiviewPlace(Position.X, Position.Y, Width, Height, Maximized: false);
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
