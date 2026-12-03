namespace EcclesiaCast.Presentation.Services;

/// <summary>The keys the box of the Bible («juan 3 16») does something with.</summary>
public enum BibleBoxKey
{
    Enter,
    Down,
}

/// <summary>What a key typed in the box of the Bible does.</summary>
public enum BibleBoxAction
{
    /// <summary>Not the box's: it goes on to what it always does.</summary>
    LeaveIt,

    /// <summary>The verse typed goes on screen (MainViewModel.ProjectReference).</summary>
    Project,

    /// <summary>The window opens the history of projected verses.</summary>
    OpenHistory,
}

/// <summary>The keys the opened history of the Bible does something with.</summary>
public enum BibleHistoryListKey
{
    Enter,
    Escape,
}

/// <summary>What a key pressed in the opened history does.</summary>
public enum BibleHistoryListAction
{
    LeaveIt,

    /// <summary>The history closes and the box gets the keys again.</summary>
    Close,

    /// <summary>The history closes and the chosen verse goes on screen.</summary>
    Project,
}

/// <summary>
/// The keys of the Bible tab, the same on Windows and on the Mac: Enter in the
/// box projects what was typed; ↓ in the empty box, with no other key held,
/// opens the history when there is one. In the history, Enter projects the
/// chosen verse and Esc closes it. Each window only says which key it was,
/// read before the box moves its caret.
/// </summary>
public static class BibleSearchKeys
{
    public static BibleBoxAction ForBox(BibleBoxKey key, bool withoutModifiers, bool boxIsEmpty, bool hasHistory) =>
        key switch
        {
            BibleBoxKey.Enter when withoutModifiers => BibleBoxAction.Project,
            BibleBoxKey.Down when withoutModifiers && boxIsEmpty && hasHistory => BibleBoxAction.OpenHistory,
            _ => BibleBoxAction.LeaveIt,
        };

    public static BibleHistoryListAction ForHistory(BibleHistoryListKey key, bool hasChosen) =>
        key switch
        {
            BibleHistoryListKey.Escape => BibleHistoryListAction.Close,
            BibleHistoryListKey.Enter when hasChosen => BibleHistoryListAction.Project,
            _ => BibleHistoryListAction.LeaveIt,
        };
}
