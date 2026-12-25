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
/// On Windows every request is the system's: there is no Dock, and Avalonia
/// says «no» to it when the session is being logged off (ENDSESSION_LOGOFF)
/// and when an installer asks for its files (ENDSESSION_CLOSEAPP, the Restart
/// Manager of Inno Setup). Held, the update would say it cannot close the program.
/// </summary>
public static class SystemEnding
{
    private static readonly PropertyInfo? IsOSShutdown = typeof(ShutdownRequestedEventArgs)
        .GetProperty("IsOSShutdown", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    /// <summary>True when Avalonia says whether it is the system (for the tests).</summary>
    public static bool CanTell => IsOSShutdown?.PropertyType == typeof(bool);

    public static bool Of(ShutdownRequestedEventArgs e) => Of(e, OperatingSystem.IsWindows());

    internal static bool Of(ShutdownRequestedEventArgs e, bool onWindows)
    {
        ArgumentNullException.ThrowIfNull(e);
        return onWindows || !CanTell || IsOSShutdown!.GetValue(e) is not false;
    }
}
