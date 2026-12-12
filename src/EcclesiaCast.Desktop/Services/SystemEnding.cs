using System.Reflection;
using Avalonia.Controls.ApplicationLifetimes;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// Whether a request to end the program comes from the system shutting down
/// or logging out (and not from «Salir» of the Mac's Dock). Avalonia 12.1.6
/// knows it (<c>ShutdownRequestedEventArgs.IsOSShutdown</c>) but does not
/// make it public, so it is read by name. If it is ever not there, the
/// request counts as the system ending: the program never holds up a
/// shutdown, and ⌘Q still asks, because it goes through the row «Salir».
/// </summary>
public static class SystemEnding
{
    private static readonly PropertyInfo? IsOSShutdown = typeof(ShutdownRequestedEventArgs)
        .GetProperty("IsOSShutdown", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    /// <summary>True when Avalonia says whether it is the system (for the tests).</summary>
    public static bool CanTell => IsOSShutdown?.PropertyType == typeof(bool);

    public static bool Of(ShutdownRequestedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        return !CanTell || IsOSShutdown!.GetValue(e) is not false;
    }
}
