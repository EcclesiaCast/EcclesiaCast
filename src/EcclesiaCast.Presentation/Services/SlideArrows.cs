namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// Whether ← and → in the operator's window move the slides
/// (<c>MainViewModel.Navigate</c>) or belong to what has the keyboard. The
/// same answer in Windows and Mac: each window only says where the focus is.
/// </summary>
public static class SlideArrows
{
    /// <summary>
    /// The arrows are left alone while the operator is typing: in a box, or
    /// in the web page, whose arrows scroll it and move its cursor. The one
    /// exception is the Bible search box right after Enter projected a verse
    /// (<c>ArrowsDriveSlidesFromSearch</c>): there, without Ctrl, Shift or
    /// Alt, the arrows go on to the next verse until a key is typed.
    /// </summary>
    public static bool MoveSlides(
        bool focusInTextBox,
        bool focusInBibleSearch,
        bool arrowsDriveSlidesFromSearch,
        bool withModifiers,
        bool webHasKeyboard)
    {
        if (webHasKeyboard)
            return false;
        if (!focusInTextBox)
            return true;
        return focusInBibleSearch && arrowsDriveSlidesFromSearch && !withModifiers;
    }

    /// <summary>→ goes forward, ← back.</summary>
    public static int Step(bool right) => right ? +1 : -1;
}
