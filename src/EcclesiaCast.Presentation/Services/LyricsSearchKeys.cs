namespace EcclesiaCast.Presentation.Services;

/// <summary>The keys «Buscar en la letra» does something with.</summary>
public enum LyricsSearchKey
{
    Enter,
    Up,
    Down,

    /// <summary>F3 on Windows; ⌘G (⇧⌘G with Shift) on a Mac, where F3 alone opens Mission Control.</summary>
    F3,
    Escape,
}

/// <summary>What a key typed in «Buscar en la letra» does.</summary>
public enum LyricsSearchAction
{
    /// <summary>Not the box's: it goes on to what it always does.</summary>
    LeaveIt,
    Project,
    Next,
    Previous,
    Clear,
}

/// <summary>
/// Enter projects the slide found, ↓ and F3 go to the next one, ↑ and
/// Shift+F3 to the previous one, Esc clears the box. The same on Windows and on
/// the Mac: each window only says which key it was, and takes it before the
/// window's own shortcuts (F3 is Logo, the arrows move the slides).
/// </summary>
public static class LyricsSearchKeys
{
    public static LyricsSearchAction For(LyricsSearchKey key, bool withoutModifiers, bool onlyShift, bool boxIsEmpty) =>
        key switch
        {
            LyricsSearchKey.Enter => LyricsSearchAction.Project,
            LyricsSearchKey.Down => LyricsSearchAction.Next,
            LyricsSearchKey.Up => LyricsSearchAction.Previous,
            LyricsSearchKey.F3 when withoutModifiers => LyricsSearchAction.Next,
            LyricsSearchKey.F3 when onlyShift => LyricsSearchAction.Previous,
            // An empty box lets Esc do what it always does.
            LyricsSearchKey.Escape when !boxIsEmpty => LyricsSearchAction.Clear,
            _ => LyricsSearchAction.LeaveIt,
        };
}
