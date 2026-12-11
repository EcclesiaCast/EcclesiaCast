using System.Globalization;

namespace EcclesiaCast.Core.Remote;

/// <summary>How the words of the stream come in or go away.</summary>
public enum BroadcastTextEffect
{
    /// <summary>Only fades.</summary>
    Fade,

    /// <summary>Comes up from below while it fades in; goes on up while it fades out.</summary>
    Rise,

    /// <summary>Slides in from the left while it fades in; goes on to the right while it fades out.</summary>
    Slide,

    /// <summary>No movement at all: the words are simply there, or gone.</summary>
    Cut,

    /// <summary>Settles in from a little bigger; grows a little while it fades out.</summary>
    Zoom,
}

/// <summary>One movement of the words: what it does, and in how many seconds.</summary>
public readonly record struct BroadcastMove(BroadcastTextEffect Effect, double Seconds)
{
    public BroadcastMove Clamp() => new(
        Enum.IsDefined(Effect) ? Effect : BroadcastTextEffect.Fade,
        BroadcastTransitions.ClampSeconds(Seconds, BroadcastTransitions.DefaultTextSeconds));

    /// <summary>True when the words are simply there, or gone.</summary>
    public bool IsCutMove() => Effect == BroadcastTextEffect.Cut || Seconds <= 0;
}

/// <summary>
/// The three movements of the words of one layer, as in the themes: the
/// entrance (words on a stream that had none), the change from one text to the
/// next, and the exit (the words go and nothing takes their place).
/// </summary>
public sealed record BroadcastLayerTransitions(BroadcastMove Enter, BroadcastMove Change, BroadcastMove Exit)
{
    /// <summary>What a styled layer always did: a fade of 0.2 s in, between texts and out.</summary>
    public static BroadcastLayerTransitions Default { get; } = Same(BroadcastTextEffect.Fade, BroadcastTransitions.DefaultTextSeconds);

    public static BroadcastLayerTransitions Same(BroadcastTextEffect effect, double seconds) =>
        new(new(effect, seconds), new(effect, seconds), new(effect, seconds));

    public BroadcastLayerTransitions Clamp() => new(Enter.Clamp(), Change.Clamp(), Exit.Clamp());
}

/// <summary>
/// The transitions of the stream, apart from the ones of the projector
/// («Transmisión → Estilos de la transmisión… → Transiciones»): the words of
/// each layer (Bible, songs, announcements) with their own entrance, change
/// and exit, and how long the pictures and videos, and the «aviso al pie» with
/// the countdown, take to fade. In seconds; 0 cuts. Name plates keep the
/// movement of their own style.
/// </summary>
public sealed record BroadcastTransitions(
    BroadcastLayerTransitions Bible,
    BroadcastLayerTransitions Songs,
    BroadcastLayerTransitions Announcements,
    double MediaSeconds = 0,
    double OverlaySeconds = 0)
{
    /// <summary>
    /// Setting that holds the values, e.g. <c>bible.enter=rise:0.6;bible.change=fade:0.4;…;media=0;overlay=0</c>.
    /// The same one the window of before (one set for everything) wrote, so what
    /// was set there is read into the three layers.
    /// </summary>
    public const string SettingKey = "broadcast.transitions";

    public const double MaxSeconds = 5;

    public const double DefaultTextSeconds = 0.2;

    /// <summary>
    /// What the stream did before this could be set. While nothing is changed
    /// the page is not told anything, so it keeps doing exactly that.
    /// </summary>
    public static BroadcastTransitions Default { get; } = new(
        BroadcastLayerTransitions.Default, BroadcastLayerTransitions.Default, BroadcastLayerTransitions.Default);

    /// <summary>
    /// The words of a layer. The page with everything and the plates count as
    /// announcements; the sermons move as the songs do (they share the setting).
    /// </summary>
    public BroadcastLayerTransitions For(OutputChannel channel) => channel switch
    {
        OutputChannel.Bible => Bible,
        OutputChannel.Songs or OutputChannel.Sermons => Songs,
        _ => Announcements,
    };

    public BroadcastTransitions With(OutputChannel channel, BroadcastLayerTransitions layer) => channel switch
    {
        OutputChannel.Bible => this with { Bible = layer },
        OutputChannel.Songs or OutputChannel.Sermons => this with { Songs = layer },
        _ => this with { Announcements = layer },
    };

    public BroadcastTransitions Clamp() => new(
        (Bible ?? BroadcastLayerTransitions.Default).Clamp(),
        (Songs ?? BroadcastLayerTransitions.Default).Clamp(),
        (Announcements ?? BroadcastLayerTransitions.Default).Clamp(),
        ClampSeconds(MediaSeconds, 0),
        ClampSeconds(OverlaySeconds, 0));

    private static readonly (string Name, OutputChannel Channel)[] Layers =
    [
        ("bible", OutputChannel.Bible),
        ("songs", OutputChannel.Songs),
        ("announcements", OutputChannel.Announcements),
    ];

    /// <summary>What to store: always with a point for the decimals, whatever the language of Windows.</summary>
    public string ToSetting()
    {
        var c = Clamp();
        var parts = new List<string>();
        foreach (var (name, channel) in Layers)
        {
            var layer = c.For(channel);
            parts.Add($"{name}.enter={Write(layer.Enter)}");
            parts.Add($"{name}.change={Write(layer.Change)}");
            parts.Add($"{name}.exit={Write(layer.Exit)}");
        }

        parts.Add($"media={Format(c.MediaSeconds)}");
        parts.Add($"overlay={Format(c.OverlaySeconds)}");
        return string.Join(';', parts);
    }

    /// <summary>
    /// Reads what <see cref="ToSetting"/> wrote; anything missing or unreadable
    /// keeps its default, alone. Also reads what the window of before wrote
    /// (<c>effect=rise;text=0.5;media=1;overlay=0</c>): its effect and time go
    /// to the entrance and the change of the three layers, and its time to
    /// their exit, which was always a plain fade.
    /// </summary>
    public static BroadcastTransitions Parse(string? setting)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in (setting ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = part.Split('=', 2);
            if (pair.Length == 2)
                values[pair[0].Trim()] = pair[1].Trim();
        }

        var result = Default;

        // The one set of before, for the three layers.
        var oldEffect = values.TryGetValue("effect", out var e) && TryEffect(e, out var parsedEffect)
            ? parsedEffect
            : BroadcastTextEffect.Fade;
        var oldSeconds = values.TryGetValue("text", out var t) && TryNumber(t, out var parsedSeconds)
            ? parsedSeconds
            : DefaultTextSeconds;
        if (values.ContainsKey("effect") || values.ContainsKey("text"))
        {
            var old = new BroadcastLayerTransitions(
                new(oldEffect, oldSeconds), new(oldEffect, oldSeconds), new(BroadcastTextEffect.Fade, oldSeconds));
            result = result with { Bible = old, Songs = old, Announcements = old };
        }

        foreach (var (name, channel) in Layers)
        {
            var layer = result.For(channel);
            layer = layer with
            {
                Enter = ReadMove(values, name + ".enter", layer.Enter),
                Change = ReadMove(values, name + ".change", layer.Change),
                Exit = ReadMove(values, name + ".exit", layer.Exit),
            };
            result = result.With(channel, layer);
        }

        if (values.TryGetValue("media", out var media) && TryNumber(media, out var mediaSeconds))
            result = result with { MediaSeconds = mediaSeconds };
        if (values.TryGetValue("overlay", out var overlay) && TryNumber(overlay, out var overlaySeconds))
            result = result with { OverlaySeconds = overlaySeconds };

        return result.Clamp();
    }

    /// <summary>«rise:0.6»; a broken half keeps the half of <paramref name="fallback"/>.</summary>
    private static BroadcastMove ReadMove(Dictionary<string, string> values, string key, BroadcastMove fallback)
    {
        if (!values.TryGetValue(key, out var text))
            return fallback;

        var pair = text.Split(':', 2);
        var effect = TryEffect(pair[0], out var parsed) ? parsed : fallback.Effect;
        var seconds = pair.Length == 2 && TryNumber(pair[1], out var number) ? number : fallback.Seconds;
        return new BroadcastMove(effect, seconds);
    }

    private static string Write(BroadcastMove move) =>
        $"{move.Effect.ToString().ToLowerInvariant()}:{Format(move.Seconds)}";

    private static bool TryEffect(string text, out BroadcastTextEffect effect) =>
        Enum.TryParse(text.Trim(), true, out effect) && Enum.IsDefined(effect)
        // A number is not a name: «Enum.TryParse» would take «7» as an effect.
        && !char.IsDigit(text.Trim().FirstOrDefault()) && text.Trim().FirstOrDefault() != '-';

    private static bool TryNumber(string text, out double value) =>
        double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    internal static double ClampSeconds(double value, double fallback) =>
        double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Clamp(value, 0, MaxSeconds);

    private static string Format(double value) =>
        Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);
}

/// <summary>A ready-made set of the three movements of the words, for a layer.</summary>
public sealed record BroadcastTransitionPreset(string Name, string Description, BroadcastLayerTransitions Moves)
{
    public bool Matches(BroadcastLayerTransitions layer) => layer.Clamp() == Moves.Clamp();
}

/// <summary>The ready-made transitions of «Estilos de la transmisión → Transiciones».</summary>
public static class BroadcastTransitionPresets
{
    private static BroadcastLayerTransitions Moves(
        BroadcastTextEffect enter, double enterSeconds,
        BroadcastTextEffect change, double changeSeconds,
        BroadcastTextEffect exit, double exitSeconds) =>
        new(new(enter, enterSeconds), new(change, changeSeconds), new(exit, exitSeconds));

    public static IReadOnlyList<BroadcastTransitionPreset> All { get; } =
    [
        new("Ágil", "Un fundido corto en todo: la de fábrica.", BroadcastLayerTransitions.Default),
        new("Suave", "Fundidos lentos: la letra aparece y se va sin apuro.",
            Moves(BroadcastTextEffect.Fade, 0.6, BroadcastTextEffect.Fade, 0.5, BroadcastTextEffect.Fade, 0.6)),
        new("Elegante", "Entra subiendo despacio, cambia con un fundido y se va fundiéndose.",
            Moves(BroadcastTextEffect.Rise, 0.7, BroadcastTextEffect.Fade, 0.45, BroadcastTextEffect.Fade, 0.6)),
        new("Ascenso", "Cada texto nuevo sube desde abajo y el anterior sigue subiendo al irse.",
            Moves(BroadcastTextEffect.Rise, 0.5, BroadcastTextEffect.Rise, 0.45, BroadcastTextEffect.Rise, 0.45)),
        new("Noticiero", "Entra y cambia deslizándose desde la izquierda, como un zócalo de noticias.",
            Moves(BroadcastTextEffect.Slide, 0.4, BroadcastTextEffect.Slide, 0.35, BroadcastTextEffect.Fade, 0.3)),
        new("Cine", "Se acomoda desde un poco más grande, con fundidos largos.",
            Moves(BroadcastTextEffect.Zoom, 0.9, BroadcastTextEffect.Fade, 0.7, BroadcastTextEffect.Fade, 0.9)),
        new("Al corte", "Sin movimiento: la letra aparece y desaparece de golpe.",
            BroadcastLayerTransitions.Same(BroadcastTextEffect.Cut, 0)),
    ];
}
