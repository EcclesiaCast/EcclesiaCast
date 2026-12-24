namespace EcclesiaCast.Core.Bible;

/// <summary>What the centre does when the operator clicks the Songs or Bible tab.</summary>
public enum TabCenterAction
{
    /// <summary>Leave the centre as it is.</summary>
    None,

    /// <summary>Bring back the chapter that was open.</summary>
    ReloadPassage,

    /// <summary>Bring back the song that was open.</summary>
    ReloadSong,

    /// <summary>Take off a song (or sermon) of the other tab, with nothing of this one to bring back.</summary>
    ClearSong,
}

/// <summary>
/// The small decisions behind the Bible's reading mode, apart from the
/// window so they can be tested: which arrows step through the verses, and
/// when changing tabs changes the centre.
/// </summary>
public static class BibleCenterRules
{
    /// <summary>
    /// Verses to move for an arrow key: ← → always; ↑ ↓ only while the
    /// chapter is read one verse per row. Null: the key is not ours.
    /// </summary>
    public static int? ArrowStep(string key, bool bibleReading) => key switch
    {
        "Right" => +1,
        "Left" => -1,
        "Down" when bibleReading => +1,
        "Up" when bibleReading => -1,
        _ => null,
    };

    /// <summary>
    /// Clicking a tab brings that section's last thing to the centre, but
    /// only when the centre shows the other one: a section already in place,
    /// a presentation or nothing to bring back leave it alone.
    /// </summary>
    public static TabCenterAction OnTabChosen(
        bool bibleTab,
        bool bibleOpen,
        bool songOpen,
        bool presentationOpen,
        bool hasLastPassage,
        bool hasLastSong,
        bool songSelected,
        bool otherKindSelected = false)
    {
        if (presentationOpen)
            return TabCenterAction.None;

        // Songs and sermons are two tabs: a song left chosen is not «in place»
        // under Sermones, nor the other way round.
        if (!bibleTab && otherKindSelected)
            return hasLastSong ? TabCenterAction.ReloadSong : TabCenterAction.ClearSong;

        if (bibleTab)
            return !bibleOpen && hasLastPassage ? TabCenterAction.ReloadPassage : TabCenterAction.None;

        return !songOpen && !songSelected && hasLastSong ? TabCenterAction.ReloadSong : TabCenterAction.None;
    }
}
