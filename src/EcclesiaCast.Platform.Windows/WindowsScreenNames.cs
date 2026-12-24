using System.Runtime.InteropServices;

namespace EcclesiaCast.Platform.Windows;

/// <summary>
/// The system's name of each screen (<c>\\.\DISPLAY1</c>), the one Windows
/// Forms gives and so the one the WPF program remembers.
/// </summary>
public static class WindowsScreenNames
{
    /// <summary>The name of the screen that covers exactly that rectangle of pixels; null when none does.</summary>
    public static string? At(int x, int y, int width, int height)
    {
        string? name = null;
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (monitor, _, _, _) =>
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (GetMonitorInfo(monitor, ref info)
                && info.Monitor.Left == x && info.Monitor.Top == y
                && info.Monitor.Right - x == width && info.Monitor.Bottom - y == height)
            {
                name = info.Device;
                return false;
            }

            return true;
        }, IntPtr.Zero);
        return name;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect Monitor;
        public Rect Work;
        public uint Flags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string Device;
    }

    private delegate bool MonitorEnum(IntPtr monitor, IntPtr hdc, IntPtr rect, IntPtr data);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnum callback, IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
}
