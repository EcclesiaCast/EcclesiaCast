using Avalonia;
using Avalonia.Media;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// Pointing at the words with the mouse, for the operator's Live preview
/// (WPF's <c>ShowSelection</c>, <c>ClearSelection</c> and
/// <c>PhraseBetween</c>). Here only the letter under each point is asked to
/// Avalonia; which words that takes is <see cref="PointedWords"/>', as in WPF.
/// </summary>
public partial class SlideView
{
    private static readonly IBrush SelectionBrush = new SolidColorBrush(Color.FromArgb(0xB0, 0x2F, 0x63, 0xC9));

    private TextSpan? _selection;

    /// <summary>The main text: as written (with its casing), and as drawn (lines broken by hand).</summary>
    private (string? Written, string? Shown) _mainText;

    /// <summary>
    /// Where in the main text the words between two points (in this control's
    /// coordinates) are, widened to whole words: a click gives the word under
    /// it, a drag the phrase it swept. Null when neither point is on the text,
    /// or what is under them has no letters.
    /// </summary>
    public TextSpan? PhraseBetween(Point from, Point to)
    {
        var (a, b) = OffsetsAt(from, to);
        return PointedWords.Marked(_mainText.Written ?? string.Empty, a, b);
    }

    /// <summary>
    /// Paints the words between two points as selected, the way a text box
    /// shows a selection while the mouse drags. Only this view shows it.
    /// </summary>
    public void ShowSelection(Point from, Point to)
    {
        var (a, b) = OffsetsAt(from, to);
        Select(PointedWords.Swept(_mainText.Written ?? string.Empty, a, b));
    }

    public void ClearSelection() => Select(null);

    private void Select(TextSpan? span)
    {
        if (span == _selection)
            return;

        _selection = span;
        RenderWithHighlight(MainText, _mainText.Shown, _mainText.Written, isMain: true);
        UpdateBands();
    }

    private (int? From, int? To) OffsetsAt(Point from, Point to)
    {
        if (string.IsNullOrEmpty(_mainText.Written))
            return (null, null);

        // Painting a selection rebuilds the text: its lines are laid out
        // again before asking which letter is under the mouse.
        UpdateLayout();
        return (OffsetAt(from), OffsetAt(to));
    }

    /// <summary>The place between two letters of the main text under a point, or null off the text.</summary>
    private int? OffsetAt(Point point)
    {
        if (!MainText.IsVisible || this.TranslatePoint(point, MainText) is not { } local
            || local.X < 0 || local.Y < 0 || local.X > MainText.Bounds.Width || local.Y > MainText.Bounds.Height)
            return null;

        return MainText.TextLayout.HitTestPoint(local).TextPosition;
    }
}
