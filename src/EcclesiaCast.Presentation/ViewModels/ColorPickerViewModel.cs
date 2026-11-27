using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Ui;
using Serilog;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// Reads a colour written as text («#2F63C9», «#fff», a name), or gives null
/// when it is not one (yet). Each interface passes the reader of its own
/// toolkit, so the box takes what it always took.
/// </summary>
public delegate (byte R, byte G, byte B)? ColorReader(string text);

/// <summary>
/// Backs the colour picker: the colour chosen with its code, the big palette
/// (tones by lightness plus greys), the colours used lately and the fine
/// adjustment with hue, intensity and lightness. The window only paints what
/// is here and tells what the operator did; <see cref="Changed"/> says when
/// to paint again.
/// </summary>
public sealed class ColorPickerViewModel
{
    /// <summary>Returned when the operator picks «Transparente».</summary>
    public const string Transparent = "TRANSPARENT";

    /// <summary>Hues of the palette columns, in degrees.</summary>
    private static readonly double[] Hues = [0, 25, 50, 90, 150, 185, 215, 255, 285, 325];

    /// <summary>Saturation and value of each palette row, from light to dark.</summary>
    private static readonly (double S, double V)[] Rows =
    [
        (0.25, 1.0), (0.5, 1.0), (0.8, 1.0), (1.0, 0.85), (1.0, 0.62), (1.0, 0.4),
    ];

    private readonly ISettingsStore? _settings;
    private readonly ColorReader _read;

    public ColorPickerViewModel(
        ISettingsStore? settings, ColorReader read, string? currentHex, bool allowTransparent = false)
    {
        _settings = settings;
        _read = read;
        AllowTransparent = allowTransparent;
        RecentlyUsed = RecentColors.Parse(settings?.Get(RecentColors.SettingKey));
        Put(ReadOrWhite(currentHex), keepSliders: false);
    }

    /// <summary>The colour or the sliders changed: the window paints them again.</summary>
    public event Action? Changed;

    /// <summary>The swatches of the big palette, ten to a row: six rows of tones and one of greys.</summary>
    public static IReadOnlyList<string> Palette { get; } = BuildPalette();

    /// <summary>The colours used lately, the last one first; none hides their row.</summary>
    public IReadOnlyList<string> RecentlyUsed { get; }

    /// <summary>Whether «Transparente» is offered.</summary>
    public bool AllowTransparent { get; }

    public (byte R, byte G, byte B) Color { get; private set; }

    /// <summary>The colour as «#RRGGBB».</summary>
    public string Hex => Text(Color);

    /// <summary>The fine adjustment: hue 0–360, intensity and lightness 0–100.</summary>
    public double Hue { get; private set; }

    public double Saturation { get; private set; }

    public double Lightness { get; private set; }

    /// <summary>What the window answers once it is accepted.</summary>
    public string Result { get; private set; } = "#FFFFFF";

    /// <summary>A swatch was clicked.</summary>
    public void Choose(string hex) => Put(ReadOrWhite(hex), keepSliders: false);

    /// <summary>A colour taken from somewhere else (the dropper).</summary>
    public void Choose(byte r, byte g, byte b) => Put((r, g, b), keepSliders: false);

    /// <summary>
    /// The operator is writing the code. A text that is not a colour yet is
    /// left alone; one that is becomes the colour (and its «#RRGGBB»).
    /// </summary>
    public void Type(string text)
    {
        if (_read(text.Trim()) is { } color)
            Put(color, keepSliders: false);
    }

    /// <summary>A fine slider moved: the sliders stay where the operator left them.</summary>
    public void Adjust(double hue, double saturation, double lightness)
    {
        Hue = hue;
        Saturation = saturation;
        Lightness = lightness;
        Put(ColorMath.HsvToRgb(hue, saturation / 100, lightness / 100), keepSliders: true);
    }

    /// <summary>
    /// «Aceptar»: the answer is what the code box says, and a real colour is
    /// kept in the «used lately» row for next time.
    /// </summary>
    public void Accept(string typed)
    {
        Result = typed.Trim();
        Remember(Result);
    }

    /// <summary>«Transparente».</summary>
    public void PickTransparent() => Result = Transparent;

    private void Put((byte R, byte G, byte B) color, bool keepSliders)
    {
        Color = color;
        Result = Hex;
        if (!keepSliders)
        {
            var (h, s, v) = ColorMath.RgbToHsv(color.R, color.G, color.B);
            Hue = h;
            Saturation = s * 100;
            Lightness = v * 100;
        }

        Changed?.Invoke();
    }

    private (byte R, byte G, byte B) ReadOrWhite(string? hex) => _read(hex ?? string.Empty) ?? (255, 255, 255);

    private void Remember(string hex)
    {
        if (_settings is null)
            return;

        try
        {
            var list = RecentColors.Add(RecentColors.Parse(_settings.Get(RecentColors.SettingKey)), hex);
            _settings.Set(RecentColors.SettingKey, RecentColors.Serialize(list));
        }
        catch (Exception ex)
        {
            // Not being able to remember a color must never stop the pick.
            Log.Warning(ex, "The recent colors could not be saved");
        }
    }

    private static string Text((byte R, byte G, byte B) color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private static IReadOnlyList<string> BuildPalette()
    {
        var palette = new List<string>();

        // Rows run light to dark, one column per hue.
        foreach (var (s, v) in Rows)
            palette.AddRange(Hues.Select(hue => Text(ColorMath.HsvToRgb(hue, s, v))));

        // The greys, from white to black.
        for (var i = 0; i < 10; i++)
        {
            var level = (byte)Math.Round(255 - i * 255d / 9);
            palette.Add(Text((level, level, level)));
        }

        return palette;
    }
}
