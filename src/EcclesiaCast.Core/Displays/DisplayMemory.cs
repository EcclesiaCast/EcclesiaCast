namespace EcclesiaCast.Core.Displays;

/// <summary>
/// Finding again the screen remembered for the output or the stage. A screen
/// goes by the system's name (<c>\\.\DISPLAY2</c> on Windows, the same one the
/// WPF program keeps) and, where it differs, by the monitor's own name too.
/// </summary>
public static class DisplayMemory
{
    /// <summary>
    /// The <see cref="DisplayInfo.DeviceName"/> of the screen a saved value
    /// means: itself when a screen (or an entry such as the window) has it,
    /// else the only screen whose monitor is called that. Anything else comes
    /// back unchanged, matching nothing: with two monitors of that name there
    /// is no telling which one was meant.
    /// </summary>
    public static string? Resolve(string? saved, IReadOnlyList<DisplayInfo> screens)
    {
        if (saved is null || screens.Any(s => s.DeviceName == saved))
            return saved;

        var named = screens.Where(s => s.Monitor == saved).Take(2).ToList();
        return named.Count == 1 ? named[0].DeviceName : saved;
    }

    /// <summary>
    /// A screen to take when the remembered one is not there, never the
    /// operator's: the first that is not the main one, else any other. Null
    /// when every screen left holds the operator.
    /// </summary>
    public static DisplayInfo? Spare(IEnumerable<DisplayInfo> screens, Func<DisplayInfo, bool> holdsOperator)
    {
        var free = screens.Where(s => !holdsOperator(s)).ToList();
        return free.FirstOrDefault(s => !s.IsPrimary) ?? free.FirstOrDefault();
    }
}
