namespace EcclesiaCast.Presentation.Services;

/// <summary>A card's place, or a bar's, measured within the scrolling grid.</summary>
public readonly record struct SlideBox(double Left, double Top, double Width, double Height);

/// <summary>
/// What the operator's window decides about a slide card being dragged to
/// another place of the grid, the same on Windows and on the Mac. When a press
/// becomes a drag is <see cref="PlaylistGestures"/>' on the Mac; moving the
/// slide is MainViewModel's.
/// </summary>
public static class SlideGestures
{
    /// <summary>How opaque the card stays in its place while it is carried.</summary>
    public const double CarriedCardOpacity = 0.35;

    /// <summary>How close to the top or bottom edge the grid starts to scroll.</summary>
    public const double ScrollEdge = 36;

    /// <summary>How far it scrolls at each move of the pointer there.</summary>
    public const double ScrollStep = 12;

    public const double BarWidth = 4;

    /// <summary>What the bar leaves free above and below, of the card's height.</summary>
    private const double BarInset = 8;

    /// <summary>
    /// The gap a dragged card would fall into: before the card under the
    /// pointer when it is on that card's left half, after it on the right half,
    /// after the last card on empty space (<paramref name="hovered"/> null).
    /// Returns that position in the list and the bar that marks it, in the
    /// middle of the gap: the boxes include the margin around each card, so
    /// their edge is that middle. Null with no cards, or when the card's place
    /// is not known (<paramref name="boxOf"/> gives null).
    /// </summary>
    public static (int Index, SlideBox Bar)? DropGap(
        int count, int? hovered, double pointerX, Func<int, SlideBox?> boxOf)
    {
        if (count == 0)
            return null;

        var index = hovered ?? count - 1;
        if (boxOf(index) is not { } card)
            return null;

        var after = hovered is null || pointerX - card.Left > card.Width / 2;
        var x = after ? card.Left + card.Width : card.Left;
        var bar = new SlideBox(x - BarWidth / 2, card.Top + BarInset, BarWidth, Math.Max(0, card.Height - BarInset * 2));
        return (after ? index + 1 : index, bar);
    }

    /// <summary>
    /// How much the grid scrolls with the pointer at <paramref name="pointerY"/>
    /// of a view <paramref name="height"/> tall, so a slide can be carried to a
    /// place that is not in sight: up (below zero), down, or nothing.
    /// </summary>
    public static double EdgeScroll(double pointerY, double height) =>
        EdgeScroll(pointerY, height, ScrollEdge, ScrollStep);

    /// <summary>The slide list of the song designer: WPF's starts closer to the edge and goes slower.</summary>
    public const double DesignerListScrollEdge = 30;

    /// <summary>How far the designer's slide list scrolls at each move of the pointer near its edge.</summary>
    public const double DesignerListScrollStep = 10;

    /// <summary>The same with another edge and step: <see cref="DesignerListScrollEdge"/> and its step for the designer's list.</summary>
    public static double EdgeScroll(double pointerY, double height, double edge, double step) =>
        pointerY < edge ? -step
        : pointerY > height - edge ? step
        : 0;
}
