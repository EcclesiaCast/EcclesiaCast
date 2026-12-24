using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The shape of the stream (tanda T, puntos 9 y 30 de la 1.7.0-prueba.1):
/// horizontal 16:9, as always, or vertical 9:16 for a stream to the phone
/// (Instagram, TikTok, the vertical of YouTube). Chosen in «Transmisión →
/// Salida para OBS o vMix…», apart from the screens: an LED of 3:2 does not
/// change the stream, and a vertical stream does not change the screens. The
/// pages for OBS draw everything in this shape.
/// </summary>
public static class BroadcastShapeSettings
{
    public const string SettingKey = "broadcast.shape";

    private const string VerticalValue = "vertical";

    /// <summary>The stream is vertical (9:16).</summary>
    public static bool IsVertical { get; private set; }

    /// <summary>Width over height of the stream.</summary>
    public static double Ratio => IsVertical ? 9.0 / 16.0 : AspectFit.DefaultRatio;

    /// <summary>The size to give the Browser Source in OBS, in words.</summary>
    public static string SizeText => IsVertical ? "1080×1920" : "1920×1080";

    /// <summary>Raised on the UI thread when the shape changes.</summary>
    public static event EventHandler? Changed;

    public static void Load(ISettingsStore settings)
    {
        IsVertical = settings.Get(SettingKey) == VerticalValue;
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Applies and saves; the pages pick it up on their next poll.</summary>
    public static void Set(bool vertical, ISettingsStore settings)
    {
        if (vertical == IsVertical)
            return;

        IsVertical = vertical;
        settings.Set(SettingKey, vertical ? VerticalValue : string.Empty);
        Changed?.Invoke(null, EventArgs.Empty);
    }
}
