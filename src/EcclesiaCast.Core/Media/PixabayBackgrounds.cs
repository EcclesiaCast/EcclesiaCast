using EcclesiaCast.Core.Localization;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EcclesiaCast.Core.IO;

namespace EcclesiaCast.Core.Media;

/// <summary>The file of a result that the program downloads.</summary>
public sealed record PixabayFile(
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("ancho")] int Width,
    [property: JsonPropertyName("alto")] int Height);

/// <summary>A video or a photo found on Pixabay, as our service hands it over.</summary>
public sealed record PixabayHit(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("tipo")] string Kind,
    [property: JsonPropertyName("ancho")] int Width,
    [property: JsonPropertyName("alto")] int Height,
    [property: JsonPropertyName("duracion")] double Duration,
    [property: JsonPropertyName("miniatura")] string Thumbnail,
    [property: JsonPropertyName("autor")] string? Author,
    [property: JsonPropertyName("autorUrl")] string? AuthorUrl,
    [property: JsonPropertyName("paginaUrl")] string? PageUrl,
    [property: JsonPropertyName("archivo")] PixabayFile? File,
    [property: JsonPropertyName("vistaPrevia")] string? Preview = null)
{
    public bool IsVideo => Kind == "video";

    /// <summary>«0:12» for a video; empty for a photo.</summary>
    public string DurationText =>
        IsVideo && Duration > 0 ? TimeSpan.FromSeconds(Math.Round(Duration)).ToString(@"m\:ss", CultureInfo.InvariantCulture) : string.Empty;
}

/// <summary>A page of results.</summary>
public sealed record PixabayPage(
    [property: JsonPropertyName("resultados")] IReadOnlyList<PixabayHit> Hits,
    [property: JsonPropertyName("hayMas")] bool HasMore);

/// <summary>
/// The rules for backgrounds from Pixabay: what our service answers, which
/// addresses the program accepts to download from, and the file name each
/// one gets in the library.
/// </summary>
public static partial class PixabayBackgrounds
{
    /// <summary>What the search window shows under the results, as Pixabay asks.</summary>
    public static string Credit => Say.T("Fotos y videos de Pixabay");

    public const string Site = "https://pixabay.com";

    /// <summary>
    /// Reads a page of results. Throws <see cref="FormatException"/> when the
    /// answer is not one. Results without a file or a thumbnail, or whose
    /// file is not on Pixabay, are left out.
    /// </summary>
    public static PixabayPage ParsePage(string json)
    {
        PixabayPage? page;
        try
        {
            page = JsonSerializer.Deserialize<PixabayPage>(json);
        }
        catch (JsonException ex)
        {
            throw new FormatException(Say.T("La respuesta de la búsqueda no se pudo leer."), ex);
        }

        if (page?.Hits is null)
            throw new FormatException(Say.T("La respuesta de la búsqueda no se pudo leer."));

        var usable = page.Hits
            .Where(h => h.File is { } f && IsPixabayAddress(f.Url) && IsPixabayAddress(h.Thumbnail))
            .ToList();
        return page with { Hits = usable };
    }

    /// <summary>The error our service explains in its answer («Probá en un rato»), if any.</summary>
    public static string? ErrorOf(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("error", out var error) ? error.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// The small video played while the mouse is on a result: the one our service
    /// names, or else the same file at Pixabay's smallest size («…_tiny.mp4»;
    /// answers kept 24 hours by the service do not name it yet). Null for a
    /// photo, or when the address is not Pixabay's. Never the file that is
    /// downloaded: a few seconds of preview must not cost the whole video.
    /// </summary>
    public static string? PreviewUrl(PixabayHit hit)
    {
        if (!hit.IsVideo || hit.File?.Url is not { } file || !IsPixabayAddress(file))
            return null;

        var preview = IsPixabayAddress(hit.Preview) ? hit.Preview! : SizeSuffix().Replace(file, "_tiny.mp4");
        return string.Equals(preview, file, StringComparison.OrdinalIgnoreCase) ? null : preview;
    }

    /// <summary>«…-12345_large.mp4»: the size Pixabay puts at the end of its video files.</summary>
    [GeneratedRegex(@"_(large|medium|small)\.mp4(?=$|\?)", RegexOptions.IgnoreCase)]
    private static partial Regex SizeSuffix();

    /// <summary>
    /// Only files from Pixabay are downloaded, over https: an answer that
    /// pointed somewhere else would not be followed.
    /// </summary>
    public static bool IsPixabayAddress(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && (uri.Host.Equals("pixabay.com", StringComparison.OrdinalIgnoreCase)
            || uri.Host.EndsWith(".pixabay.com", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The file name in the library: what was searched, who made it and its
    /// number on Pixabay, so it reads well in the media bar and can be found on
    /// Pixabay again. «Cruz atardecer · Ana López · Pixabay 12345.mp4».
    /// </summary>
    public static string FileName(PixabayHit hit, string query)
    {
        var what = Clean(query);
        what = what.Length == 0 ? (hit.IsVideo ? "Video" : "Foto") : char.ToUpper(what[0], CultureInfo.CurrentCulture) + what[1..];
        var who = Clean(hit.Author ?? string.Empty);
        var name = who.Length > 0 ? $"{what} · {who} · Pixabay {hit.Id}" : $"{what} · Pixabay {hit.Id}";
        return name + (hit.IsVideo ? ".mp4" : ".jpg");
    }

    /// <summary>Without what Windows does not allow in a file name, without doubled spaces, at most 40 letters.</summary>
    private static string Clean(string text)
    {
        var kept = new StringBuilder(text.Length);
        foreach (var ch in text.Trim())
        {
            if (FileNameRules.IsInvalid(ch) || char.IsControl(ch))
                continue;
            if (ch == ' ' && kept.Length > 0 && kept[^1] == ' ')
                continue;
            kept.Append(ch);
        }

        var clean = kept.ToString().Trim();
        return clean.Length > 40 ? clean[..40].TrimEnd() : clean;
    }
}
