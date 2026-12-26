using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Displays;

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

    // Where it was put aside, in pixels: closed without moving it from there,
    // the place it had is the one that is kept.
    private RECT? _putAside;

    /// <summary>
    /// Under a full-screen output or stage, which stay on top of everything,
    /// it cannot be seen: it moves to the middle of the operator's window. In
    /// pixels, because each screen may have its own scale.
    /// </summary>
    internal void ComeOutFrom(IReadOnlyList<DisplayInfo> covered, Window operatorWindow)
    {
        var handle = new WindowInteropHelper(this).Handle;
        var owner = new WindowInteropHelper(operatorWindow).Handle;
        if (handle == IntPtr.Zero || owner == IntPtr.Zero || WindowState == WindowState.Minimized
            || !GetWindowRect(handle, out var here) || !GetWindowRect(owner, out var there) || !Covers(here))
            return;

        // With a single screen the operator's is covered too: there is nowhere better.
        if (Covers(there))
            return;

        SaveBounds();
        WindowState = WindowState.Normal;
        // Twice: on a screen of another scale the window changes size as it
        // lands, and it would be left off its middle.
        for (var pass = 0; pass < 2; pass++)
        {
            GetWindowRect(handle, out here);
            var width = Math.Min(here.Right - here.Left, there.Right - there.Left);
            var height = Math.Min(here.Bottom - here.Top, there.Bottom - there.Top);
            SetWindowPos(handle, IntPtr.Zero,
                there.Left + (there.Right - there.Left - width) / 2, there.Top + (there.Bottom - there.Top - height) / 2,
                width, height, SWP_NOZORDER | SWP_NOACTIVATE);
        }

        _putAside = GetWindowRect(handle, out here) ? here : null;

        bool Covers(RECT window)
        {
            var x = (window.Left + window.Right) / 2;
            var y = (window.Top + window.Bottom) / 2;
            return covered.Any(d => x >= d.X && x < d.X + d.Width && y >= d.Y && y < d.Y + d.Height);
        }
    }

    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;

    [StructLayout(LayoutKind.Sequential)]
    private record struct RECT(int Left, int Top, int Right, int Bottom);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr window, out RECT rect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        base.OnClosing(e);
        if (_putAside is { } aside && WindowState == WindowState.Normal
            && GetWindowRect(new WindowInteropHelper(this).Handle, out var now) && now == aside)
            return;

        SaveBounds();
    }

    private void SaveBounds()
    {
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
