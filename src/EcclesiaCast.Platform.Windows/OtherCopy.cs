using System.Diagnostics;
using System.Runtime.InteropServices;

namespace EcclesiaCast.Platform.Windows;

/// <summary>
/// Brings to the front the copy of the program that is already open, for both
/// interfaces: a second copy does this and goes away.
/// </summary>
public static class OtherCopy
{
    /// <summary>
    /// The process of the program as installed: WPF until 1.7.0, the Avalonia
    /// one from 1.8.0 on (installer/armar-dos-interfaces.ps1).
    /// </summary>
    public const string ProgramProcessName = "EcclesiaCast.App";

    /// <summary>The process of «EcclesiaCast (interfaz anterior)», the WPF program installed beside the new one.</summary>
    public const string PreviousProcessName = "EcclesiaCast.Anterior";

    /// <summary>
    /// The window of the other interface, or of any copy whose number is not
    /// known. Only when there is just one, so another library's window is not
    /// brought up. False when there is none or it cannot be told.
    /// </summary>
    public static bool BringInstalledToFront() =>
        BringToFront([ProgramProcessName, PreviousProcessName], onlyIfAlone: true);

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
    /// The window of another process with one of these names. With
    /// <paramref name="onlyIfAlone"/>, nothing is guessed when there are several.
    /// </summary>
    public static bool BringToFront(IReadOnlyList<string> processNames, bool onlyIfAlone = false)
    {
        var processes = processNames.SelectMany(Process.GetProcessesByName).ToList();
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
