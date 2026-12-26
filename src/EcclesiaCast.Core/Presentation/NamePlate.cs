using EcclesiaCast.Core.Localization;
using System.Text.Json;

namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// A name plate (a «lower third», asked for in GitHub #37): who is speaking or
/// singing, in a card at the bottom left, over the picture — «Pastor Juan
/// Pérez / Predicación». It rides over everything like the «aviso al pie», on
/// the projector and on the stream.
/// </summary>
/// <param name="ImagePath">
/// A picture or a short video beside the words (the church's logo, a photo, a
/// moving logo); null for words only. A video loops with no sound.
/// </param>
/// <param name="ImageRight">The picture goes on the right of the words instead of the left.</param>
/// <param name="StyleName">The name of its <see cref="NamePlateStyle"/> (look and movement).</param>
/// <param name="StreamOnly">Seen only on the stream (OBS): the projector keeps its words.</param>
public sealed record NamePlate(
    string Name,
    string Role = "",
    string? ImagePath = null,
    bool ImageRight = false,
    string StyleName = "",
    bool StreamOnly = false)
{
    /// <summary>A small third line the ready designs show («El mensaje de hoy», a ministry).</summary>
    public string Tag { get; init; } = "";

    /// <summary>What the QR code of the «Redes con QR» design opens; empty, no code.</summary>
    public string Link { get; init; } = "";

    /// <summary>The smallest and largest size of one plate, in percent of its style's.</summary>
    public const int MinSize = 50, MaxSize = 160;

    /// <summary>Size of this plate alone, in percent of its style's (100: as the style says).</summary>
    public int Size { get; init; } = 100;

    /// <summary>A QR code and a picture do not go together: with a picture, there is no code.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string QrLink => HasImage ? "" : Link;

    /// <summary>
    /// The style itself, filled in when the plate goes on the screen (the list
    /// keeps only its name, so changing a style changes every plate that uses it).
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public NamePlateStyle? Style { get; init; }

    /// <summary>The style to draw it with (its own, or the classic one), at this plate's size.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public NamePlateStyle Look
    {
        get
        {
            var style = Style ?? NamePlateStyle.Classic;
            return Size == 100 ? style : style with { Scale = (int)Math.Round(style.Scale * Size / 100d) };
        }
    }

    /// <summary>The stream always shows a plate; the projector, unless it is for the stream only.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool OnProjector => !StreamOnly;

    public bool IsEmpty => string.IsNullOrWhiteSpace(Name) && string.IsNullOrWhiteSpace(Role);

    public bool HasImage => !string.IsNullOrWhiteSpace(ImagePath);

    /// <summary>The picture beside the words is a video (by its extension).</summary>
    public bool ImageIsVideo => HasImage && NamePlateMedia.IsVideo(ImagePath);

    /// <summary>«Juan Pérez · Predicación», for lists and the status bar.</summary>
    public override string ToString() =>
        string.IsNullOrWhiteSpace(Role) ? Name.Trim() : $"{Name.Trim()} · {Role.Trim()}";

    /// <summary>Both lines trimmed; null when nothing is left.</summary>
    public static NamePlate? Clean(string? name, string? role) => Clean(name, role, null, false, null);

    /// <inheritdoc cref="Clean(string?, string?)"/>
    public static NamePlate? Clean(
        string? name, string? role, string? imagePath, bool imageRight, string? styleName, bool streamOnly = false,
        string? tag = null, string? link = null, int size = 100)
    {
        var plate = new NamePlate(
            (name ?? "").Trim(),
            (role ?? "").Trim(),
            string.IsNullOrWhiteSpace(imagePath) ? null : imagePath.Trim(),
            imageRight,
            (styleName ?? "").Trim(),
            streamOnly)
        {
            Tag = (tag ?? "").Trim(),
            Link = (link ?? "").Trim(),
            Size = Math.Clamp(size, MinSize, MaxSize),
        };
        return plate.IsEmpty ? null : plate;
    }
}

/// <summary>How a name plate comes on the screen.</summary>
public enum NamePlateAnimation
{
    /// <summary>Slides in from the left while it fades in.</summary>
    Slide,

    /// <summary>Rises a little from below.</summary>
    Rise,

    /// <summary>Opens from its left edge, like a blind.</summary>
    Wipe,

    /// <summary>Only fades in.</summary>
    Fade,
}

/// <summary>The words for each animation, and which files a plate can carry.</summary>
public static class NamePlateMedia
{
    public static readonly IReadOnlyList<(NamePlateAnimation Animation, string Label)> Animations =
    [
        (NamePlateAnimation.Slide, "Deslizar desde el costado"),
        (NamePlateAnimation.Rise, "Subir desde abajo"),
        (NamePlateAnimation.Wipe, "Abrirse como persiana"),
        (NamePlateAnimation.Fade, "Sólo aparecer"),
    ];

    public static readonly IReadOnlyList<(NamePlateExit Exit, string Label)> Exits =
    [
        (NamePlateExit.Fade, "Desvanecerse"),
        (NamePlateExit.Slide, "Irse hacia el costado"),
        (NamePlateExit.Drop, "Bajar"),
        (NamePlateExit.Wipe, "Cerrarse como persiana"),
    ];

    private static readonly HashSet<string> Images = new(StringComparer.OrdinalIgnoreCase)
        { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp" };

    private static readonly HashSet<string> Videos = new(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".webm", ".mov", ".m4v", ".wmv", ".avi", ".mkv" };

    /// <summary>For the file dialog: every picture and video a plate can carry.</summary>
    public static string DialogFilter =>
        Say.T("Imágenes y videos") + "|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp;*.mp4;*.webm;*.mov;*.m4v;*.wmv;*.avi;*.mkv";

    public static bool IsImage(string? path) => path is not null && Images.Contains(System.IO.Path.GetExtension(path));

    public static bool IsVideo(string? path) => path is not null && Videos.Contains(System.IO.Path.GetExtension(path));

    /// <summary>A file a plate can show beside its words.</summary>
    public static bool CanCarry(string? path) => IsImage(path) || IsVideo(path);
}

/// <summary>
/// The plates the church keeps ready (the pastor, the worship leader, a
/// visitor), saved in the settings so each Sunday they are one click away.
/// </summary>
public static class NamePlateList
{
    public const string SettingKey = "nameplates.list";

    /// <summary>How many plates the list keeps.</summary>
    public const int MaxPlates = 40;

    public static IReadOnlyList<NamePlate> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];

        try
        {
            return (JsonSerializer.Deserialize<List<NamePlate>>(json) ?? [])
                .Select(p => p is null
                    ? null
                    : NamePlate.Clean(p.Name, p.Role, p.ImagePath, p.ImageRight, p.StyleName, p.StreamOnly, p.Tag, p.Link, p.Size))
                .OfType<NamePlate>()
                .Take(MaxPlates)
                .ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static string ToSetting(IEnumerable<NamePlate> plates) =>
        JsonSerializer.Serialize(plates.Take(MaxPlates).ToList());

    /// <summary>
    /// The list with this plate saved. The order is the church's own: a plate
    /// already there (the one being edited, <paramref name="replacing"/>, or one
    /// with the same name and role) changes where it is, and only a new one
    /// goes in, at the top.
    /// </summary>
    public static IReadOnlyList<NamePlate> Saving(
        IReadOnlyList<NamePlate> list, NamePlate plate, NamePlate? replacing = null)
    {
        var result = list.ToList();
        var at = replacing is null ? -1 : result.FindIndex(p => Same(p, replacing));
        if (at < 0)
            at = result.FindIndex(p => Same(p, plate));

        if (at < 0)
        {
            result.Insert(0, plate);
        }
        else
        {
            // An edit may turn one plate into another that was already there:
            // only the edited one stays, in its place.
            var before = result.Take(at).Where(p => !Same(p, plate)).ToList();
            var after = result.Skip(at + 1).Where(p => !Same(p, plate)).ToList();
            result = [.. before, plate, .. after];
        }

        return result.Take(MaxPlates).ToList();
    }

    /// <summary>The list with this plate moved to the place <paramref name="index"/> (kept inside the list).</summary>
    public static IReadOnlyList<NamePlate> Moving(IReadOnlyList<NamePlate> list, NamePlate plate, int index)
    {
        var result = list.ToList();
        var from = result.FindIndex(p => Same(p, plate));
        if (from < 0)
            return result;

        var moved = result[from];
        result.RemoveAt(from);
        result.Insert(Math.Clamp(index, 0, result.Count), moved);
        return result;
    }

    public static IReadOnlyList<NamePlate> Removing(IReadOnlyList<NamePlate> list, NamePlate plate) =>
        list.Where(p => !Same(p, plate)).ToList();

    private static bool Same(NamePlate a, NamePlate b) =>
        string.Equals(a.Name.Trim(), b.Name.Trim(), StringComparison.CurrentCultureIgnoreCase)
        && string.Equals(a.Role.Trim(), b.Role.Trim(), StringComparison.CurrentCultureIgnoreCase);
}
