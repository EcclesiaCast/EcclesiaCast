namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// What the operator's window decides about the pointer and the keys on the
/// playlist, the same on Windows and on the Mac. What each gesture then does is
/// MainViewModel's.
/// </summary>
public static class PlaylistGestures
{
    /// <summary>
    /// The row left selected after removing the one at
    /// <paramref name="removed"/>: the one that took its place, or the last one
    /// when it was at the end, so pressing the key again goes on removing.
    /// -1 when <paramref name="left"/> rows are none.
    /// </summary>
    public static int SelectedAfterRemoving(int removed, int left) => Math.Min(removed, left - 1);
}
