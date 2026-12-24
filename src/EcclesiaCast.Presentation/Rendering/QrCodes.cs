using QRCoder;
using Serilog;

namespace EcclesiaCast.Presentation.Rendering;

/// <summary>
/// The QR codes of the announcements and the name plates: their modules, for
/// each interface to draw them, and the same code as a picture for the pages
/// of the stream. Always dark on white with their margin, whatever is around
/// them: a phone has to read them.
/// </summary>
public static class QrCodes
{
    private static (string Content, string Uri)? _last;

    /// <summary>
    /// The modules of the code of a link or a text, rows first and with the
    /// margin of four on each side; null when there is none to make.
    /// </summary>
    public static IReadOnlyList<System.Collections.BitArray>? Modules(string? content)
    {
        using var data = Data(content);
        return data?.ModuleMatrix;
    }

    /// <summary>The same code as a PNG inside an address, for the stream's page; empty when there is none.</summary>
    public static string PngDataUri(string? content)
    {
        content = content?.Trim() ?? string.Empty;
        if (_last is { } made && made.Content == content)
            return made.Uri;

        using var data = Data(content);
        if (data is null)
            return string.Empty;

        var uri = "data:image/png;base64," + Convert.ToBase64String(new PngByteQRCode(data).GetGraphic(10));
        _last = (content, uri);
        return uri;
    }

    private static QRCodeData? Data(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return null;

        try
        {
            using var generator = new QRCodeGenerator();
            return generator.CreateQrCode(content.Trim(), QRCodeGenerator.ECCLevel.M);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo armar el código QR");
            return null;
        }
    }
}
