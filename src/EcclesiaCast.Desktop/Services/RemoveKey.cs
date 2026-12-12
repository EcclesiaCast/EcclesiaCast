using Avalonia.Controls;
using Avalonia.Input;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The Mac's way to take something out of a list, read from a key press:
/// ⌘ + borrar. Supr (and fn + borrar, which sends Supr) is each list's own,
/// as it always was; this is only what a Mac keyboard adds.
/// </summary>
public static class RemoveKey
{
    /// <summary>
    /// True for ⌘ + borrar on a Mac. Inside a text box that key is the box's
    /// (it deletes the line), so there it is never the list's.
    /// </summary>
    public static bool IsCommandBackspace(KeyEventArgs e)
    {
        if (e.Key != Key.Back || e.Source is TextBox)
            return false;

        var command = CommandKey.Modifiers;
        return RemoveKeys.BackspaceRemoves(
            CommandKey.System, (e.KeyModifiers & command) != 0, (e.KeyModifiers & ~command) != 0);
    }
}
