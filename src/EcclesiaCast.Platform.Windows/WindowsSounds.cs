using System.Runtime.InteropServices;

namespace EcclesiaCast.Platform.Windows;

/// <summary>The sounds of the system, as the person has them set in Windows.</summary>
public static class WindowsSounds
{
    /// <summary>
    /// The sound of a notice, the same three the WPF program plays
    /// (<c>SystemSounds.Hand</c>, <c>Exclamation</c> and <c>Asterisk</c>).
    /// </summary>
    public static void Notice(bool error, bool warning) =>
        MessageBeep(error ? 0x10u : warning ? 0x30u : 0x40u);

    // No sound device: it answers false and the notice still shows.
    [DllImport("user32.dll")]
    private static extern bool MessageBeep(uint type);
}
