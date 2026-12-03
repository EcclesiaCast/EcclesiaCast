using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The rectangle dragged over the empty space of the media bar to pick
/// several cards, the same on Windows and on the Mac (WPF's MediaScroll_…,
/// before). The window gives the pointer and, once the rectangle starts, where
/// every card is; this says which cards to pick, where to draw the rectangle
/// and whether a press that did not move clears what was picked. Picking is
/// MainViewModel's (<c>SelectMediaIn</c>, <c>ClearMediaSelection</c>).
/// All the points are measured within the panel of the cards.
/// </summary>
/// <param name="startDistance">
/// How far the pointer travels, across or down, before the rectangle starts:
/// the system's drag distance (4 in Windows).
/// </param>
public sealed class MediaBand(double startDistance = MediaBand.DefaultStartDistance)
{
    public const double DefaultStartDistance = 4;

    private (double X, double Y)? _start;
    private bool _additive;
    private IReadOnlyList<MediaItem> _base = [];
    private IReadOnlyList<(MediaItem Item, SlideBox Box)> _cards = [];
    private HashSet<int> _lastHits = [];

    /// <summary>True from the press on the empty space until it is released.</summary>
    public bool IsPressed => _start is not null;

    /// <summary>True once the pointer travelled enough: it is a rectangle, not a click.</summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// A press on the empty space. With Ctrl (⌘ on the Mac) what was picked
    /// stays and the rectangle adds to it: <paramref name="picked"/> is kept.
    /// </summary>
    public void Press(double x, double y, bool additive, IEnumerable<MediaItem> picked)
    {
        _start = (x, y);
        IsActive = false;
        _additive = additive;
        _base = additive ? picked.ToList() : [];
    }

    /// <summary>
    /// The pointer moved with the button down. <paramref name="cards"/> is
    /// asked once, when the rectangle starts: where every card is. Returns the
    /// cards to pick (null when they are the same as at the last move) and the
    /// rectangle to draw (null while it is still a click).
    /// </summary>
    public (IReadOnlyList<MediaItem>? Pick, SlideBox? Rectangle) Move(
        double x, double y, Func<IReadOnlyList<(MediaItem Item, SlideBox Box)>> cards)
    {
        if (_start is not var (startX, startY))
            return (null, null);

        if (!IsActive)
        {
            if (Math.Abs(x - startX) < startDistance && Math.Abs(y - startY) < startDistance)
                return (null, null);

            // Where every card is, taken once: the rectangle is compared with
            // these on each move instead of asking the layout again.
            IsActive = true;
            _cards = cards();
            _lastHits = [];
        }

        var rectangle = new SlideBox(
            Math.Min(startX, x), Math.Min(startY, y), Math.Abs(x - startX), Math.Abs(y - startY));
        var hits = _cards.Where(c => Touches(c.Box, rectangle)).Select(c => c.Item).ToList();
        var ids = hits.Select(m => m.Id).ToHashSet();
        if (ids.SetEquals(_lastHits))
            return (null, rectangle);

        _lastHits = ids;
        return (hits.Concat(_base).ToList(), rectangle);
    }

    /// <summary>
    /// The button is let go. True when it was a plain click on the empty space,
    /// which lets go of what was picked, as in the Explorer (not with Ctrl).
    /// </summary>
    public bool Release()
    {
        if (_start is null)
            return false;

        var clears = !IsActive && !_additive;
        _start = null;
        return clears;
    }

    /// <summary>The rectangle goes away without changing what was picked (the pointer was taken elsewhere).</summary>
    public void Cancel()
    {
        _start = null;
        IsActive = false;
    }

    /// <summary>Two boxes overlap or touch, as WPF's Rect.IntersectsWith says.</summary>
    public static bool Touches(SlideBox a, SlideBox b) =>
        a.Left <= b.Left + b.Width && a.Left + a.Width >= b.Left
        && a.Top <= b.Top + b.Height && a.Top + a.Height >= b.Top;
}
