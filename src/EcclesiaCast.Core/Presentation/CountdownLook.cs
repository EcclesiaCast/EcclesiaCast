namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// The measures of the countdown over a 1920×1080 screen, the same on every
/// screen that draws it (WPF's SlideView, Avalonia's, the preview of the
/// countdown window). A test reads WPF's own numbers and compares them.
/// </summary>
public static class CountdownLook
{
    /// <summary>The line on top («Empezamos en»).</summary>
    public const double HeadingSize = 72;

    /// <summary>The number, before the style's scale.</summary>
    public const double ClockSize = 260;

    /// <summary>The closing words once it reached zero; they are words, not digits.</summary>
    public const double FinishedSize = 150;

    /// <summary>What the closing words leave free on both sides, so they wrap before the edge.</summary>
    public const double FinishedSideRoom = 220;

    public const double ClockTopMargin = 10;

    public const double HeadingGlowBlur = 18;
    public const double HeadingGlowOpacity = 0.85;
    public const double ClockGlowBlur = 26;
    public const double ClockGlowOpacity = 0.9;

    /// <summary>The dark box behind the words, when the style has one.</summary>
    public const string PanelColor = "#B80C1018";

    public const double PanelCorner = 36;
    public const double PanelPaddingSide = 90;
    public const double PanelPaddingTop = 50;
    public const double PanelPaddingBottom = 60;

    /// <summary>The size of the number: the style's scale, or the closing words' size once it reached zero.</summary>
    public static double ClockFontSize(CountdownStyle style, bool finished) =>
        finished ? FinishedSize : ClockSize * style.Normalized().ClockScale;

    /// <summary>The line on top as the style writes it (in capitals or not).</summary>
    public static string HeadingText(CountdownStyle style, string? heading, System.Globalization.CultureInfo culture)
    {
        var text = heading ?? string.Empty;
        return style.Uppercase ? text.ToUpper(culture) : text;
    }
}
