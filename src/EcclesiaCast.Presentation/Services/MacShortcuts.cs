using EcclesiaCast.Core.Ui;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// Ajustes → Atajos on a Mac. A shortcut is saved as on Windows (so a copy of
/// the library carries it from one to the other): ⌘ does the work of Ctrl.
/// The keys that are taken are others (⌘1 to ⌘4 are the screen buttons, ⌘Q
/// quits), so <see cref="ShortcutRules"/> alone is not enough there.
/// </summary>
public static class MacShortcuts
{
    /// <summary>
    /// Null when the key can be given to an action; otherwise, in words for the
    /// operator, why not. <paramref name="key"/> is as <see cref="ShortcutRules.Check(bool, bool, bool, string)"/> takes it.
    /// </summary>
    public static string? Check(bool command, bool shift, bool option, bool control, string key)
    {
        key = (key ?? string.Empty).Trim().ToUpperInvariant();
        var allowed = Textos.Atajos_Mac_Permitidas;
        if (option || control)
            return string.Format(Textos.Atajos_Mac_Modificador, allowed);

        if (key is "F1" or "F2" or "F3" or "F4")
            return string.Format(Textos.Atajos_Mac_Pantalla, key, allowed);

        if (key.Length is 2 or 3 && key[0] == 'F' && int.TryParse(key.AsSpan(1), out var number))
        {
            // F10 is Windows' menu (the library may go back there), F11 shows
            // the desktop of a Mac and ⌘F5 turns VoiceOver on.
            var free = number is >= 5 and <= 12 and not (10 or 11) && !(command && number == 5);
            return free ? null : string.Format(Textos.Atajos_Mac_Ocupada, allowed);
        }

        var letterOrDigit = key.Length == 1 && (key[0] is >= 'A' and <= 'Z' || char.IsAsciiDigit(key[0]));
        if (!letterOrDigit)
            return string.Format(Textos.Atajos_Mac_Ocupada, allowed);

        if (!command)
            return string.Format(Textos.Atajos_Mac_SoloLetra, allowed);

        var gesture = new ShortcutGesture(command, shift, key);
        if (!shift && key is "1" or "2" or "3" or "4")
            return string.Format(Textos.Atajos_Mac_Pantalla, Display(gesture), allowed);

        // The program's (search, undo, copy and paste, find next) and the
        // system's (quit, close, hide, minimize, log out, pictures of the screen).
        var taken = shift
            ? key is "Z" or "G" or "Q" or "3" or "4" or "5" or "6"
            : key is "K" or "F" or "Z" or "Y" or "A" or "C" or "V" or "X" or "G" or "Q" or "W" or "H" or "M";
        return taken ? string.Format(Textos.Atajos_Mac_YaEs, Display(gesture), allowed) : null;
    }

    /// <summary>False for a shortcut chosen on Windows (Ctrl+1) that a Mac keeps for something else (⌘1 is Black).</summary>
    public static bool Works(ShortcutGesture gesture) =>
        Check(gesture.Ctrl, gesture.Shift, option: false, control: false, gesture.Key) is null;

    /// <summary>A saved shortcut as a Mac writes it: «⌘⇧3», «F7».</summary>
    public static string Display(ShortcutGesture gesture) =>
        (gesture.Ctrl ? "⌘" : string.Empty) + (gesture.Shift ? "⇧" : string.Empty) + gesture.Key;
}
