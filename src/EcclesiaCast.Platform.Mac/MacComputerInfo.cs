using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Feedback;
using Serilog;

namespace EcclesiaCast.Platform.Mac;

/// <summary>
/// Reads the <see cref="ComputerInfo"/> of a Mac for the usage summary, as
/// WPF's <c>ComputerInfoReader</c> does on Windows: the processor and the
/// memory from <c>sysctl</c>, the video cards from <c>system_profiler</c>. Each
/// part is read on its own: one that fails leaves the others. On any other
/// system these parts come empty.
/// </summary>
public static class MacComputerInfo
{
    /// <summary>How long <c>system_profiler</c> gets: «Enviar» waits for it if the summary goes along.</summary>
    private static readonly TimeSpan ProfilerWait = TimeSpan.FromSeconds(4);

    /// <summary>
    /// <see cref="Read"/> away from the window's thread: <c>system_profiler</c>
    /// can take seconds, and the window would stand still meanwhile.
    /// </summary>
    public static Task<ComputerInfo> ReadAsync(IReadOnlyList<DisplayInfo> screens) => Task.Run(() => Read(screens));

    public static ComputerInfo Read(IReadOnlyList<DisplayInfo> screens) => new(
        ReadProcessor(),
        Environment.ProcessorCount,
        ReadMemory(),
        ReadVideoCards(),
        screens);

    private static string ReadProcessor() =>
        Sysctl("machdep.cpu.brand_string") is { } bytes
            ? Encoding.UTF8.GetString(bytes).TrimEnd('\0')
            : "";

    private static long ReadMemory() =>
        Sysctl("hw.memsize") is { Length: 8 } bytes
            ? BitConverter.ToInt64(bytes)
            : GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;

    private static IReadOnlyList<string> ReadVideoCards()
    {
        if (!OperatingSystem.IsMacOS())
            return [];

        try
        {
            var info = new ProcessStartInfo("/usr/sbin/system_profiler")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            info.ArgumentList.Add("SPDisplaysDataType");
            using var process = Process.Start(info);
            if (process is null)
                return [];

            var output = process.StandardOutput.ReadToEndAsync();
            if (!output.Wait(ProfilerWait))
            {
                process.Kill();
                return [];
            }

            return VideoCardsIn(output.Result);
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo leer la placa de video");
            return [];
        }
    }

    /// <summary>The names on the «Chipset Model:» lines of <c>system_profiler SPDisplaysDataType</c>.</summary>
    internal static IReadOnlyList<string> VideoCardsIn(string profile)
    {
        const string label = "Chipset Model:";
        return profile.Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.StartsWith(label, StringComparison.Ordinal))
            .Select(line => line[label.Length..].Trim())
            .Where(name => name.Length > 0)
            .Distinct()
            .ToList();
    }

    private static byte[]? Sysctl(string name)
    {
        if (!OperatingSystem.IsMacOS())
            return null;

        nint length = 0;
        if (sysctlbyname(name, null, ref length, IntPtr.Zero, 0) != 0 || length <= 0)
            return null;

        var value = new byte[length];
        return sysctlbyname(name, value, ref length, IntPtr.Zero, 0) == 0 ? value : null;
    }

    [DllImport("/usr/lib/libSystem.dylib", CharSet = CharSet.Ansi)]
    private static extern int sysctlbyname(string name, byte[]? oldp, ref nint oldlenp, IntPtr newp, nint newlen);
}
