using System.Runtime.InteropServices;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Platform.Windows;

/// <summary>
/// The output and the stage windows on Windows: the calls the WPF windows
/// always made, moved here unchanged. <see cref="Prepare"/> adds
/// WS_EX_NOACTIVATE (the window never takes the keyboard);
/// <see cref="Place"/> stretches it over the screen with SetWindowPos, shown
/// and without activating it. Being «always on top» is the window's own
/// Topmost.
/// </summary>
public sealed class WindowsOutputWindowNative : IOutputWindowNative
{
    public void Prepare(NativeWindowHandle window)
    {
        var hwnd = window.Handle;
        _ = SetWindowLong(hwnd, GWL_EXSTYLE,
            GetWindowLong(hwnd, GWL_EXSTYLE) | WS_EX_NOACTIVATE);
    }

    public void Place(NativeWindowHandle window, DisplayInfo display)
    {
        SetWindowPos(window.Handle, IntPtr.Zero,
            display.X, display.Y, display.Width, display.Height,
            SWP_NOZORDER | SWP_FRAMECHANGED | SWP_SHOWWINDOW | SWP_NOACTIVATE);
    }

    private const uint WM_SIZING = 0x0214;

    /// <summary>
    /// «En una ventana»: to call from the window's message hook. While a border
    /// or a corner is dragged, Windows proposes the new rectangle
    /// (WM_SIZING): it is changed so the inside keeps
    /// <paramref name="ratio"/>, as the WPF window does. True when it was.
    /// </summary>
    public static bool KeepShapeWhileSizing(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, double ratio)
    {
        if (message != WM_SIZING || lParam == IntPtr.Zero)
            return false;

        var edge = (FloatingOutput.Edge)wParam.ToInt32();
        if (!Enum.IsDefined(edge))
            return false;

        GetWindowRect(hwnd, out var window);
        GetClientRect(hwnd, out var client);
        var frameWidth = Math.Max(0, (window.Right - window.Left) - (client.Right - client.Left));
        var frameHeight = Math.Max(0, (window.Bottom - window.Top) - (client.Bottom - client.Top));

        var rect = Marshal.PtrToStructure<RECT>(lParam);
        var kept = FloatingOutput.KeepShape(edge,
            new ScreenRect(rect.Left, rect.Top, rect.Right, rect.Bottom), frameWidth, frameHeight, ratio);
        Marshal.StructureToPtr(new RECT { Left = kept.Left, Top = kept.Top, Right = kept.Right, Bottom = kept.Bottom },
            lParam, false);
        return true;
    }

    /// <summary>Where the mouse is, in pixels of the screens; null when Windows does not say.</summary>
    public static (int X, int Y)? PointerPosition() => GetCursorPos(out var at) ? (at.X, at.Y) : null;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT point);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hWnd, out RECT rect);

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_FRAMECHANGED = 0x0020;
    private const uint SWP_SHOWWINDOW = 0x0040;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr hWnd, IntPtr hWndInsertAfter,
        int x, int y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
}
