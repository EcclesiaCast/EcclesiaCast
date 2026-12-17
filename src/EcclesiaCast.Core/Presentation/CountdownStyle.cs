using System.Text.Json;

namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// How the countdown looks: the line on top («Empezamos en») and the number.
/// The operator picks one of the ready ones and can change the typeface and
/// the colour of each line. Rules only; the projector and the stream page draw it.
/// </summary>
public sealed record CountdownStyle
{
    public const string SettingKey = "countdown.style";

    public string Name { get; init; } = "Clásico";

    public string HeadingFont { get; init; } = "Segoe UI";
    public string HeadingColor { get; init; } = "#DCE6F7";

    public string ClockFont { get; init; } = "Segoe UI";
    public string ClockColor { get; init; } = "#FFFFFF";

    /// <summary>The number in bold (semibold) or light.</summary>
    public bool ClockBold { get; init; } = true;

    /// <summary>The glow around the letters, so they read over any background.</summary>
    public string GlowColor { get; init; } = "#000000";

    /// <summary>A dark rounded box behind the words, for busy backgrounds.</summary>
    public bool Panel { get; init; }

    /// <summary>The number's size against the classic one (1 = 260 px over 1920×1080).</summary>
    public double ClockScale { get; init; } = 1;

    /// <summary>The heading in capitals.</summary>
    public bool Uppercase { get; init; }

    /// <summary>The same style with every value inside what the program can draw.</summary>
    public CountdownStyle Normalized() => this with
    {
        Name = string.IsNullOrWhiteSpace(Name) ? "Clásico" : Name.Trim(),
        HeadingFont = string.IsNullOrWhiteSpace(HeadingFont) ? "Segoe UI" : HeadingFont.Trim(),
        ClockFont = string.IsNullOrWhiteSpace(ClockFont) ? "Segoe UI" : ClockFont.Trim(),
        HeadingColor = NamePlateStyle.Hex(HeadingColor, "#DCE6F7"),
        ClockColor = NamePlateStyle.Hex(ClockColor, "#FFFFFF"),
        GlowColor = NamePlateStyle.Hex(GlowColor, "#000000"),
        ClockScale = double.IsFinite(ClockScale) ? Math.Clamp(ClockScale, 0.5, 1.4) : 1,
    };

    // ── Estilos listos ───────────────────────────────────────────

    public static CountdownStyle Classic { get; } = new();

    /// <summary>The styles that come with the program.</summary>
    public static IReadOnlyList<CountdownStyle> Presets { get; } =
    [
        Classic,
        new()
        {
            Name = "Grande", HeadingFont = "Bahnschrift", ClockFont = "Bahnschrift", HeadingColor = "#FFFFFF",
            ClockScale = 1.35, Uppercase = true,
        },
        new()
        {
            Name = "Elegante", HeadingFont = "Georgia", ClockFont = "Georgia", HeadingColor = "#E8C77A",
            ClockColor = "#FFF8E8", ClockBold = false, GlowColor = "#1A1206",
        },
        new()
        {
            Name = "Moderno", HeadingFont = "Segoe UI", ClockFont = "Segoe UI", HeadingColor = "#7FD3FF",
            ClockColor = "#FFFFFF", Panel = true, ClockScale = 0.9, Uppercase = true,
        },
        new()
        {
            Name = "Neón", HeadingFont = "Segoe UI", ClockFont = "Consolas", HeadingColor = "#B6FFD9",
            ClockColor = "#5CFFA8", GlowColor = "#00C46A",
        },
        new()
        {
            Name = "Sobrio", HeadingFont = "Segoe UI", ClockFont = "Segoe UI", HeadingColor = "#C9D3E6",
            ClockColor = "#F2F4F8", ClockBold = false, ClockScale = 0.75,
        },
    ];

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    /// <summary>The saved style; the classic one when nothing (or nothing readable) was saved.</summary>
    public static CountdownStyle Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return Classic;

        try
        {
            return JsonSerializer.Deserialize<CountdownStyle>(json, Json)?.Normalized() ?? Classic;
        }
        catch (JsonException)
        {
            return Classic;
        }
    }

    public string ToSetting() => JsonSerializer.Serialize(Normalized(), Json);
}

/// <summary>What shows behind the countdown on the projector.</summary>
public enum CountdownBackdrop
{
    /// <summary>The background that is on the screen, as before.</summary>
    Current,

    /// <summary>The logo of the Logo button.</summary>
    Logo,

    /// <summary>A picture or video of the library.</summary>
    Library,
}

/// <summary>Where the countdown goes: the main screen, the stream, or both.</summary>
public enum CountdownPlace
{
    Both,
    Screen,
    Stream,
}

public static class CountdownPlaces
{
    /// <summary>The place that the two switches («on the screen» and «📡 on the stream») describe.</summary>
    public static CountdownPlace From(bool screen, bool stream) => (screen, stream) switch
    {
        (true, true) => CountdownPlace.Both,
        (false, true) => CountdownPlace.Stream,
        _ => CountdownPlace.Screen,
    };

    public static bool OnScreen(this CountdownPlace place) => place != CountdownPlace.Stream;

    public static bool OnStream(this CountdownPlace place) => place != CountdownPlace.Screen;
}
