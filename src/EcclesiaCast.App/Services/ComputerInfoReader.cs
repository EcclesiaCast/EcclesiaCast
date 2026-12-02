using System.Runtime.InteropServices;
using System.Security;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Feedback;
using Microsoft.Win32;

namespace EcclesiaCast.App.Services;

/// <summary>
/// Reads the <see cref="ComputerInfo"/> of this computer from what Windows
/// already has at hand, without WMI (slow, and broken on some machines). Each
/// part is read on its own: one that fails leaves the others.
/// </summary>
public static class ComputerInfoReader
{
    private const string ProcessorKey = @"HARDWARE\DESCRIPTION\System\CentralProcessor\0";

    // The class under which Windows lists the display adapters.
    private const string VideoKey =
        @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";

    public static ComputerInfo Read() => new(
        Try(ReadProcessor, ""),
        Environment.ProcessorCount,
        Try(ReadMemory, 0L),
        Try(ReadVideoCards, []),
        Try(() => new ScreenDisplayProvider().GetDisplays(), []));

    private static string ReadProcessor()
    {
        using var key = Registry.LocalMachine.OpenSubKey(ProcessorKey);
        return key?.GetValue("ProcessorNameString") as string ?? "";
    }

    private static long ReadMemory() =>
        GetPhysicallyInstalledSystemMemory(out var kilobytes)
            ? kilobytes * 1024
            // Some virtual machines do not say what is installed: what Windows can use will do.
            : GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;

    private static IReadOnlyList<string> ReadVideoCards()
    {
        var cards = new List<string>();
        using var adapters = Registry.LocalMachine.OpenSubKey(VideoKey);
        if (adapters is null)
            return cards;

        // The cards are the numbered keys (0000, 0001…); the others are closed to a normal user.
        foreach (var name in adapters.GetSubKeyNames().Where(n => n.All(char.IsAsciiDigit)))
        {
            using var adapter = adapters.OpenSubKey(name);
            if (adapter?.GetValue("DriverDesc") is not string description)
                continue;
            var card = adapter.GetValue("DriverVersion") is string driver
                ? $"{description} (controlador {driver})"
                : description;
            if (!cards.Contains(card))
                cards.Add(card);
        }

        return cards;
    }

    private static T Try<T>(Func<T> read, T otherwise)
    {
        try
        {
            return read();
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException
                                       or System.IO.IOException or ExternalException
                                       or EntryPointNotFoundException)
        {
            return otherwise;
        }
    }

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetPhysicallyInstalledSystemMemory(out long totalMemoryInKilobytes);
}
