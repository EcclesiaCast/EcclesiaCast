using EcclesiaCast.Presentation.Rendering;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Services;

/// <summary>What the window of an announcement with a QR code asks before it accepts.</summary>
public static class QrAnnouncementRules
{
    /// <summary>
    /// What is still wrong with the fields, in the program's language; null
    /// when they can be accepted. Only the code is asked when it is the link
    /// of a slide already made (<paramref name="onlyCode"/>).
    /// </summary>
    public static string? Problem(bool onlyCode, string? title, string? content, bool keep, string? name) =>
        !onlyCode && string.IsNullOrWhiteSpace(title) ? Textos.Qr_Ventana_SinTitulo
        : string.IsNullOrWhiteSpace(content) ? Textos.Qr_Ventana_SinEnlace
        : QrCodes.PngDataUri(content).Length == 0 ? Textos.Qr_Ventana_DemasiadoLargo
        : keep && string.IsNullOrWhiteSpace(name) ? Textos.Qr_Ventana_SinNombre
        : null;
}
