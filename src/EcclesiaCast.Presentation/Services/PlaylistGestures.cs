namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// What the operator's window decides about the pointer and the keys on the
/// playlist, the same on Windows and on the Mac. What each gesture then does is
/// MainViewModel's.
/// </summary>
public static class PlaylistGestures
{
    /// <summary>
    /// How far a press on a row has to travel, across or down, to become a
    /// drag on the Mac: what WPF asks for on Windows (twice the system's drag
    /// distance, which there is 4).
    /// </summary>
    public const double DragDistance = 8;

    /// <summary>The thickness of the line that marks where a drop lands.</summary>
    public const double DropLineHeight = 3;

    /// <summary>Whether a press that moved this much is a drag, and not a click.</summary>
    public static bool IsDrag(double movedX, double movedY) =>
        Math.Abs(movedX) >= DragDistance || Math.Abs(movedY) >= DragDistance;

    /// <summary>
    /// Where a drop lands: before the row whose upper half is under the
    /// pointer, or after the last one. <paramref name="rows"/> has the top and
    /// the height of every row of the list, null for the ones not on show
    /// (they keep their place in the list). Returns that position in the list
    /// and the height where the line marking it goes, measured as the rows.
    /// </summary>
    public static (int Index, double LineY) DropPoint(IReadOnlyList<(double Top, double Height)?> rows, double pointer)
    {
        var lineY = 0d;
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i] is not { } row)
                continue;

            if (pointer < row.Top + row.Height / 2)
                return (i, row.Top);
            lineY = row.Top + row.Height;
        }

        return (rows.Count, lineY);
    }

    /// <summary>Where the top of the line goes so that it is centred on <paramref name="lineY"/>, without leaving the list.</summary>
    public static double DropLineTop(double lineY) => Math.Max(0, lineY - DropLineHeight / 2);

    /// <summary>
    /// The row left selected after removing the one at
    /// <paramref name="removed"/>: the one that took its place, or the last one
    /// when it was at the end, so pressing the key again goes on removing.
    /// -1 when <paramref name="left"/> rows are none.
    /// </summary>
    public static int SelectedAfterRemoving(int removed, int left) => Math.Min(removed, left - 1);
}
