using Avalonia.Input;
using EcclesiaCast.Core.Ui;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// Turns a pressed key into the words the assignable shortcuts use, as
/// <c>ShortcutKeys</c> of WPF. On a Mac ⌘ is what a saved «Ctrl» means.
/// </summary>
public static class ShortcutKeys
{
    /// <summary>«F7», «B», «3» (top row or number pad); any other key by its name.</summary>
    public static string Name(Key key) => key switch
    {
        >= Key.A and <= Key.Z => key.ToString(),
        >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
        >= Key.NumPad0 and <= Key.NumPad9 => ((char)('0' + (key - Key.NumPad0))).ToString(),
        _ => key.ToString(),
    };

    /// <summary>A key alone (Ctrl, ⌘, Shift, Alt) is not a shortcut yet: the operator is still pressing.</summary>
    public static bool IsModifierOnly(Key key) =>
        key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift
            or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin or Key.None;

    /// <summary>Why this press cannot be given to an action, or null when it can.</summary>
    public static string? Problem(KeyEventArgs e)
    {
        var (command, shift, option, control) = Modifiers(e);
        return CommandKey.IsMac
            ? MacShortcuts.Check(command, shift, option, control, Name(e.Key))
            // The Windows key is not a shortcut either, as in WPF.
            : ShortcutRules.Check(command, shift, option || control, Name(e.Key));
    }

    /// <summary>The shortcut of this press, or null when it is not one that can be given.</summary>
    public static ShortcutGesture? Gesture(KeyEventArgs e)
    {
        if (IsModifierOnly(e.Key) || Problem(e) is not null)
            return null;

        var (command, shift, _, _) = Modifiers(e);
        return new ShortcutGesture(command, shift, Name(e.Key));
    }

    /// <summary>A saved shortcut as this keyboard writes it.</summary>
    public static string Display(ShortcutGesture gesture) =>
        CommandKey.IsMac ? MacShortcuts.Display(gesture) : gesture.ToString();

    /// <summary>False for one that came in a library from Windows and does nothing on this keyboard.</summary>
    public static bool Works(ShortcutGesture gesture) => !CommandKey.IsMac || MacShortcuts.Works(gesture);

    private static (bool Command, bool Shift, bool Option, bool Control) Modifiers(KeyEventArgs e)
    {
        var held = e.KeyModifiers;
        return (
            held.HasFlag(CommandKey.Modifiers),
            held.HasFlag(KeyModifiers.Shift),
            held.HasFlag(KeyModifiers.Alt),
            // The other of Ctrl and ⌘: it is not the command key of this keyboard.
            (held & (KeyModifiers.Control | KeyModifiers.Meta) & ~CommandKey.Modifiers) != 0);
    }
}
