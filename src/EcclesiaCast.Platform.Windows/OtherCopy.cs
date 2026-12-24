using System.Diagnostics;
using System.Runtime.InteropServices;

namespace EcclesiaCast.Platform.Windows;

/// <summary>
/// Brings to the front the copy of the program that is already open, for both
/// interfaces: a second copy does this and goes away.
/// </summary>
public static class OtherCopy
{
    /// <summary>The name of the process of the WPF program.</summary>
    public const string WpfProcessName = "EcclesiaCast.App";

    /// <summary>
    /// The window of the process <paramref name="processId"/>, only if it is a
    /// program named <paramref name="processName"/>: a number read from a file
    /// may be of an old run and belong to anything now. False when it cannot
    /// be found.
    /// </summary>
    public static bool BringToFront(int processId, string processName)
    {
        try
        {
            using var other = Process.GetProcessById(processId);
            return other.Id != Environment.ProcessId
                && string.Equals(other.ProcessName, processName, StringComparison.OrdinalIgnoreCase)
                && Focus(other.MainWindowHandle);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            // It is gone.
            return false;
        }
    }

    /// <summary>
    /// The window of another process named <paramref name="processName"/>. With
    /// <paramref name="onlyIfAlone"/>, nothing is guessed when there are several.
    /// </summary>
    public static bool BringToFront(string processName, bool onlyIfAlone = false)
    {
        var processes = Process.GetProcessesByName(processName);
        try
        {
            var windows = processes
                .Where(p => p.Id != Environment.ProcessId && p.MainWindowHandle != IntPtr.Zero)
                .Select(p => p.MainWindowHandle)
                .ToList();

            return windows.Count > 0 && (!onlyIfAlone || windows.Count == 1) && Focus(windows[0]);
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }
    }

    private static bool Focus(IntPtr window)
    {
        if (window == IntPtr.Zero)
            return false;

        if (IsIconic(window))
            ShowWindow(window, 9); // SW_RESTORE

        return SetForegroundWindow(window);
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);
}
