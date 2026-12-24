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
    /// The screen of <paramref name="wanted"/> in a new list, whatever its size
    /// now (the projector came back in another mode); null when it is gone.
    /// Windows may give its numbers out again after a cable is pulled, so the
    /// monitor has to be the same one, and the one that bears the name now may
    /// be another. Of two monitors of one name, when one of them is gone, what
    /// is left is taken only if it is plainly the wanted one (same name of the
    /// system, same place): otherwise it could be the operator's.
    /// </summary>
    public static DisplayInfo? Find(DisplayInfo wanted, IReadOnlyList<DisplayInfo> now)
    {
        var same = now.Where(d => Same(d.Monitor ?? d.DeviceName, wanted.Monitor ?? wanted.DeviceName)).ToList();
        var named = same.FirstOrDefault(d => Same(d.DeviceName, wanted.DeviceName));
        if (wanted.Twins <= 1)
            return named ?? (same.Count == 1 ? same[0] : null);

        if (named is null || named.IsPrimary != wanted.IsPrimary)
            return null;
        var inPlace = named.X == wanted.X && named.Y == wanted.Y
            && named.Width == wanted.Width && named.Height == wanted.Height;
        return same.Count >= wanted.Twins || inPlace ? named : null;
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>What is kept beside the name of the chosen screen: which monitor it was. Null where there is no more to say.</summary>
    public static string? MonitorNote(DisplayInfo chosen) =>
        chosen.Monitor is null ? null : $"{chosen.DeviceName}|{chosen.Twins}|{chosen.Monitor}";

    /// <summary>
    /// <see cref="Resolve"/>, and with the note of <see cref="MonitorNote"/> a
    /// look at whether that name is still that monitor's: Windows gives its
    /// numbers out again between one service and the next. The only screen with
    /// that monitor is the one, whatever its number. With no such screen the one
    /// that has the name now is taken (a new projector), and so it is with one of
    /// two equal monitors missing, but as a guess: it may be the operator's.
    /// </summary>
    /// <returns>The name to look for, and whether it is a guess.</returns>
    public static (string? Name, bool Guess) Recall(string? saved, string? note, IReadOnlyList<DisplayInfo> screens)
    {
        var name = Resolve(saved, screens);
        // The WPF program writes the name alone: a note of another choice is not this one's.
        if (saved is null || note is null || !note.StartsWith(saved + "|", StringComparison.Ordinal)
            || note[(saved.Length + 1)..].Split('|', 2) is not [var count, var monitor]
            || !int.TryParse(count, out var twins))
            return (name, false);

        var same = screens.Where(s => Same(s.Monitor ?? s.DeviceName, monitor)).ToList();
        if (twins <= 1 && same.Count == 1)
            return (same[0].DeviceName, false);
        return (name, same.Count < twins || same.All(s => s.DeviceName != saved));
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
