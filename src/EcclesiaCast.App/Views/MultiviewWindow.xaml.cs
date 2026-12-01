using System.Globalization;
using System.Windows;
using EcclesiaCast.Core.Abstractions;

namespace EcclesiaCast.App.Views;

/// <summary>
/// Multivista (tanda 10, issue #52): the congregation's screen, the stage and
/// the stream side by side, only to look at. One at a time; it remembers its
/// size and place (also on another monitor), and while it is open the program
/// keeps the OBS output on so its stream view has a page to show.
/// </summary>
public partial class MultiviewWindow : Window
{
    private const string BoundsKey = "multiview.bounds";

    private readonly ISettingsStore _settings;

    public MultiviewWindow(ISettingsStore settings)
    {
        InitializeComponent();
        _settings = settings;
        PlaceFrom(settings.Get(BoundsKey));
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        base.OnClosing(e);
        var bounds = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        var numbers = new[] { bounds.Left, bounds.Top, bounds.Width, bounds.Height }
            .Select(v => v.ToString("0", CultureInfo.InvariantCulture));
        _settings.Set(BoundsKey, string.Join(";", numbers)
            + (WindowState == WindowState.Maximized ? ";max" : string.Empty));
    }

    /// <summary>The saved place, only if it still falls on a screen (a monitor may be gone).</summary>
    private void PlaceFrom(string? saved)
    {
        var parts = saved?.Split(';') ?? [];
        if (parts.Length < 4)
            return;

        var numbers = parts.Take(4)
            .Select(p => double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : double.NaN)
            .ToArray();
        if (numbers.Any(double.IsNaN) || numbers[2] < MinWidth || numbers[3] < MinHeight)
            return;

        var desktop = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        if (!desktop.IntersectsWith(new Rect(numbers[0], numbers[1], Math.Min(numbers[2], 200), 40)))
            return;

        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = numbers[0];
        Top = numbers[1];
        Width = numbers[2];
        Height = numbers[3];
        if (parts.Length > 4 && parts[4] == "max")
            WindowState = WindowState.Maximized;
    }
}
