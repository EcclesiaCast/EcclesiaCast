using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// What the mouse and the arrow keys do over the picture of a media or of a
/// logo: they write the «Correr» and «Zoom» fields, in % of the screen.
/// </summary>
public static class FramingGestures
{
    /// <summary>What a notch of the wheel adds to the zoom, in points.</summary>
    public const double WheelZoomStep = 5;

    /// <summary>
    /// What an arrow moves the picture: 0.1 % of the screen (about two pixels
    /// on a 1920-wide one), or 1 % with Shift — the fine adjustment a drag
    /// cannot give.
    /// </summary>
    public static double ArrowStep(bool big) => big ? 1.0 : 0.1;

    /// <summary>
    /// The shift after a drag: it is a fraction of the screen, so the same
    /// fraction of the screen as it is drawn is the same distance.
    /// </summary>
    public static double Dragged(double start, double moved, double screenSize) => start + moved / screenSize * 100;

    /// <summary>How wide the 16:9 screen is drawn inside a frame of any shape.</summary>
    public static double ScreenWidthIn(double width, double height) => Math.Min(width, height * 16.0 / 9.0);
}

/// <summary>
/// The list of pictures that can fill the borders of a logo or a media, grouped
/// by the tab they live in: with only the names, two pictures from different
/// tabs (or the same name in two) could not be told apart.
/// </summary>
public static class FillOptionGroups
{
    private static string SpecialGroup => Textos.Medios_Relleno_SinImagen;

    /// <summary>
    /// <paramref name="options"/> in the order the list shows them: the special
    /// choices first, as they come, and the library by tab and then by name.
    /// </summary>
    public static IReadOnlyList<MediaItem> Order(IEnumerable<MediaItem> options)
    {
        var all = options.ToList();
        return
        [
            .. all.Where(m => m.Id <= 0),
            .. all.Where(m => m.Id > 0)
                .OrderBy(TabOf, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(m => m.Name, StringComparer.CurrentCultureIgnoreCase),
        ];
    }

    /// <summary>The heading an option goes under.</summary>
    public static string GroupOf(MediaItem item) =>
        item.Id > 0 ? string.Format(Textos.Medios_Relleno_Pestana, TabOf(item)) : SpecialGroup;

    private static string TabOf(MediaItem item) =>
        string.IsNullOrWhiteSpace(item.Category) ? Textos.Medios_Relleno_SinPestana : item.Category!;
}
