using EcclesiaCast.Core.Localization;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Songs;

/// <summary>
/// What the button over the slides says about the background of the open
/// song or sermon (tanda M, 11/12/2026). It used to say «Sin fondo propio»
/// whenever no picture or video of Medios was chosen, even on a sermon whose
/// design brings a colour or a gradient. Now it tells apart three cases: a
/// background of Medios of its own (as before); the background of its design
/// or its theme (a colour, a gradient or a picture), which shows while no
/// background of Medios is on the screen; and none at all.
/// </summary>
public static class SongBackgroundText
{
    /// <summary>The kind of background a theme brings: «color», «degradé», «imagen», or null when it has none.</summary>
    public static string? KindOf(SlideTheme theme)
    {
        if (theme.TransparentBackground)
            return null;
        if (!string.IsNullOrWhiteSpace(theme.BackgroundImagePath))
            return "imagen";
        if (IsClear(theme.BackgroundColor) && (theme.BackgroundColor2 is null || IsClear(theme.BackgroundColor2)))
            return null;
        return string.IsNullOrWhiteSpace(theme.BackgroundColor2) ? "color" : "degradé";
    }

    /// <summary>
    /// The label and the tooltip for a song or a sermon without a background
    /// of Medios of its own, from the theme it is drawn with.
    /// </summary>
    public static (string Label, string Hint) WithoutMedia(SlideTheme theme, bool isSermon, SongThemeState state)
    {
        var choose = Say.T("Clic para elegir un fondo propio de la biblioteca o usar el que está en pantalla "
                     + "(también: clic derecho en una imagen o video de Medios → «Usar como fondo de…»).");
        // Only a look of its own counts: one that follows the main theme or a
        // shared one has no background of its own, whatever that theme brings.
        if (state != SongThemeState.Own || KindOf(theme) is not { } kind)
        {
            return (Say.T("🖼 Sin fondo propio"), isSermon
                ? Say.F("Este sermón no tiene un fondo propio: se queda el que esté puesto. {0}", choose)
                : Say.F("Esta canción no tiene un fondo propio: se queda el que esté puesto. {0}", choose));
        }

        var shown = Say.T(kind);
        return isSermon
            ? (Say.F("🎨 Fondo del diseño: {0}", shown),
                Say.F("Este sermón lleva el fondo de su diseño ({0}): se ve mientras no haya un fondo de Medios en pantalla, que lo tapa. {1}", shown, choose))
            : (Say.F("🎨 Fondo de su tema: {0}", shown),
                Say.F("Esta canción lleva el fondo de su tema propio ({0}): se ve mientras no haya un fondo de Medios en pantalla, que lo tapa. {1}", shown, choose));
    }

    /// <summary>
    /// The label and the tooltip for a song or a sermon whose own background
    /// is a colour or a gradient (tanda R): «🎨 Fondo: color» / «🎨 Fondo: degradé».
    /// </summary>
    public static (string Label, string Hint) WithFill(BackgroundFill fill, bool isSermon) =>
        (Say.F("🎨 Fondo: {0}", fill.Kind), isSermon
            ? Say.F("Cuando proyectás este sermón se pone sola de fondo {0} (le gana al fondo del tema y saca la imagen o el video que hubiera). Clic para cambiarlo o quitarlo.", Described(fill))
            : Say.F("Cuando proyectás esta canción se pone sola de fondo {0} (le gana al fondo del tema y saca la imagen o el video que hubiera). Clic para cambiarlo o quitarlo.", Described(fill)));

    /// <summary>The same for the Bible's button: «🎨 Biblia: color» / «🎨 Biblia: degradé».</summary>
    public static (string Label, string Hint) BibleWithFill(BackgroundFill fill) =>
        (Say.F("🎨 Biblia: {0}", fill.Kind),
            Say.F("Cuando proyectás un versículo después de otra cosa, se pone solo de fondo {0} (le gana al fondo del tema y saca la imagen o el video que hubiera). Clic para cambiarlo o quitarlo.", Described(fill)));

    /// <summary>«un color (#0B1A33)» or «un degradé (#0B1A33 → #1E3A8A)», for the tooltips.</summary>
    public static string Described(BackgroundFill fill) => fill.Color2 is { } second
        ? Say.F("un degradé ({0} → {1})", fill.Color, second)
        : Say.F("un color ({0})", fill.Color);

    /// <summary>True for a colour that cannot be seen (fully transparent) or that is not a colour.</summary>
    private static bool IsClear(string? hex)
    {
        hex = hex?.Trim();
        if (string.IsNullOrEmpty(hex) || hex[0] != '#')
            return true;
        return hex.Length == 9 && hex[1..3] == "00";
    }
}
