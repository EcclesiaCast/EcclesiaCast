using EcclesiaCast.Core.Stage;

namespace EcclesiaCast.ScreenSamples;

/// <summary>
/// The boxes of the stage screen with their frames and fills (batch 28k), one of
/// each kind, drawn by both benches over a black 1920×1080 canvas at half size.
/// The two screen benches compile this same file.
/// </summary>
internal static class StageFrameSamples
{
    public static IReadOnlyList<StageBox> Boxes() =>
    [
        Box(StageBoxKind.FixedText, 40, 40, "Sin marco ni relleno"),
        Box(StageBoxKind.FixedText, 40, 300, "Con borde", b => { b.BorderWidth = 8; b.BorderColor = "#4A5266"; }),
        Box(StageBoxKind.FixedText, 40, 560, "Relleno sólido", b => { b.Fill = StageFill.Solid; b.FillColor = "#1B2436"; }),
        Box(StageBoxKind.FixedText, 40, 820, "Relleno al 50 %", b => { b.Fill = StageFill.Solid; b.FillColor = "#2F63C9"; b.FillOpacity = 0.5; }),
        Box(StageBoxKind.FixedText, 960, 40, "Degradé y borde", b =>
        {
            b.Fill = StageFill.Gradient;
            b.FillColor = "#2F63C9";
            b.FillColor2 = "#0C1018";
            b.BorderWidth = 6;
            b.BorderColor = "#E8B931";
        }),
        Box(StageBoxKind.FixedText, 960, 300, "Del color del borde", b => { b.Fill = StageFill.Border; b.BorderWidth = 14; b.BorderColor = "#7A4048"; }),
        Box(StageBoxKind.Clock, 960, 560, null, b => { b.BorderWidth = 5; b.BorderColor = "#4A5266"; b.Fill = StageFill.Solid; b.FillColor = "#0C1018"; }),
        Box(StageBoxKind.Overlay, 960, 820, null, b => { b.Fill = StageFill.Solid; b.FillColor = "#1B2436"; b.BorderWidth = 4; b.BorderColor = "#2F63C9"; }),
    ];

    private static StageBox Box(StageBoxKind kind, double x, double y, string? text, Action<StageBox>? change = null)
    {
        var box = new StageBox
        {
            Id = $"muestra-{x}-{y}",
            Kind = kind,
            X = x,
            Y = y,
            Width = 880,
            Height = 220,
            FontSize = 72,
            Color = "#FFFFFF",
            Text = text ?? string.Empty,
        };
        change?.Invoke(box);
        return box;
    }
}
