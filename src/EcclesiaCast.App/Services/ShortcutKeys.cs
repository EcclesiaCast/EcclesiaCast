using System.Windows.Input;
using EcclesiaCast.Core.Ui;

namespace EcclesiaCast.App.Services;

/// <summary>Turns a pressed key into the words the assignable shortcuts use.</summary>
public static class ShortcutKeys
{
    /// <summary>The real key: with Alt held, WPF reports it as <see cref="Key.System"/>.</summary>
    public static Key RealKey(KeyEventArgs e) => e.Key == Key.System ? e.SystemKey : e.Key;

    /// <summary>«F7», «B», «3» (top row or number pad); any other key by its name.</summary>
    public static string Name(Key key) => key switch
    {
        >= Key.A and <= Key.Z => key.ToString(),
        >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
        >= Key.NumPad0 and <= Key.NumPad9 => ((char)('0' + (key - Key.NumPad0))).ToString(),
        _ => key.ToString(),
    };

    /// <summary>A key alone (Ctrl, Shift, Alt, Windows) is not a shortcut yet: the operator is still pressing.</summary>
    public static bool IsModifierOnly(Key key) =>
        key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift
            or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin or Key.None;

    /// <summary>The gesture of this press, or null when Alt or the Windows key is held.</summary>
    public static ShortcutGesture? Gesture(KeyEventArgs e)
    {
        var key = RealKey(e);
        var modifiers = Keyboard.Modifiers;
        if (IsModifierOnly(key) || (modifiers & (ModifierKeys.Alt | ModifierKeys.Windows)) != 0)
            return null;

        return new ShortcutGesture(
            (modifiers & ModifierKeys.Control) != 0,
            (modifiers & ModifierKeys.Shift) != 0,
            Name(key));
    }
}
