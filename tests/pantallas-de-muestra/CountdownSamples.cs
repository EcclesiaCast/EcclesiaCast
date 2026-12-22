using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.ScreenSamples;

/// <summary>
/// The countdown of the main screen in each ready style (batch 28l), drawn by both
/// benches in the slide view of each program, at one sixth of the screen. The
/// time is frozen (a paused countdown reads the same at any hour), so the
/// pictures do not change by themselves. The last one is a style after zero,
/// with its closing words. The two screen benches compile this same file.
/// </summary>
internal static class CountdownSamples
{
    /// <summary>The columns of the sample.</summary>
    public const int Columns = 4;

    /// <summary>The size of each screen: a sixth of 1920×1080.</summary>
    public const double CellWidth = 320;

    public const double CellHeight = 180;

    /// <summary>The ready styles at 4:27, and «Moderno» once it reached zero.</summary>
    public static IReadOnlyList<(string Name, Countdown Countdown)> Screens()
    {
        var frozen = TimeSpan.FromMinutes(4) + TimeSpan.FromSeconds(27);
        var list = CountdownStyle.Presets
            .Select(style => (style.Name, Frozen(style, frozen)))
            .ToList();
        list.Add(("Moderno al llegar a cero", Frozen(CountdownStyle.Presets.Single(s => s.Name == "Moderno"), TimeSpan.Zero)));
        list.Add(("Grande al llegar a cero", Frozen(CountdownStyle.Presets.Single(s => s.Name == "Grande"), TimeSpan.Zero)));
        return list;
    }

    private static Countdown Frozen(CountdownStyle style, TimeSpan left) =>
        new(DateTimeOffset.UnixEpoch, "Empezamos en", "¡Bienvenidos!") { Style = style, PausedLeft = left };
}
