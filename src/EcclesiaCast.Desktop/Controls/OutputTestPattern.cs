using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The test pattern for an LED screen (Ajustes → Pantallas), as WPF's
/// <c>OutputTestPattern</c>: a red border all round, orange corners, a grid of
/// square cells, the diagonals and a circle, with the size in the middle. A
/// border side missing is a picture cut or shifted that way; black past the
/// border is an area bigger than the screen; an oval instead of a circle is a
/// controller that stretches the picture.
/// </summary>
public sealed class OutputTestPattern : Control
{
    public static readonly StyledProperty<int> PixelWidthProperty =
        AvaloniaProperty.Register<OutputTestPattern, int>(nameof(PixelWidth), 1920);

    public static readonly StyledProperty<int> PixelHeightProperty =
        AvaloniaProperty.Register<OutputTestPattern, int>(nameof(PixelHeight), 1080);

    static OutputTestPattern() => AffectsRender<OutputTestPattern>(PixelWidthProperty, PixelHeightProperty);

    /// <summary>The width of the area in pixels of the output: what the middle says.</summary>
    public int PixelWidth { get => GetValue(PixelWidthProperty); set => SetValue(PixelWidthProperty, value); }

    public int PixelHeight { get => GetValue(PixelHeightProperty); set => SetValue(PixelHeightProperty, value); }

    private static readonly IBrush Back = new SolidColorBrush(Color.FromRgb(0x14, 0x14, 0x14)).ToImmutable();
    private static readonly IBrush GridLine = new SolidColorBrush(Color.FromRgb(0x5F, 0x5E, 0x5A)).ToImmutable();
    private static readonly IBrush Circle = new SolidColorBrush(Color.FromRgb(0xD3, 0xD1, 0xC7)).ToImmutable();
    private static readonly IBrush Edge = new SolidColorBrush(Color.FromRgb(0xE2, 0x4B, 0x4A)).ToImmutable();
    private static readonly IBrush Corner = new SolidColorBrush(Color.FromRgb(0xEF, 0x9F, 0x27)).ToImmutable();
    private static readonly IBrush Muted = new SolidColorBrush(Color.FromRgb(0xB4, 0xB2, 0xA9)).ToImmutable();

    public override void Render(DrawingContext dc)
    {
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (w <= 0 || h <= 0)
            return;

        // One pixel of the output, in the units Avalonia draws with: lines are
        // given in pixels of the LED, whatever the scale of the system.
        var px = h / Math.Max(1, PixelHeight);
        var shortSide = Math.Min(w, h);

        dc.DrawRectangle(Back, null, new Rect(0, 0, w, h));

        // Square cells: eight rows, and as many columns as fit whole.
        const int rows = 8;
        var columns = Math.Max(1, (int)Math.Round(w / (h / rows)));
        var thin = new Pen(GridLine, Math.Max(1, 2 * px));
        for (var c = 1; c < columns; c++)
            dc.DrawLine(thin, new Point(w * c / columns, 0), new Point(w * c / columns, h));
        for (var r = 1; r < rows; r++)
            dc.DrawLine(thin, new Point(0, h * r / rows), new Point(w, h * r / rows));

        dc.DrawLine(thin, new Point(0, 0), new Point(w, h));
        dc.DrawLine(thin, new Point(w, 0), new Point(0, h));

        var radius = shortSide * 0.4;
        dc.DrawEllipse(null, new Pen(Circle, Math.Max(1, 4 * px)), new Point(w / 2, h / 2), radius, radius);

        // The border: drawn inside, so every one of its pixels is on the screen.
        var edge = Math.Max(2, 8 * px);
        dc.DrawRectangle(null, new Pen(Edge, edge), new Rect(edge / 2, edge / 2, w - edge, h - edge));

        var arm = shortSide * 0.1;
        var cornerWidth = Math.Max(3, 14 * px);
        var corner = new Pen(Corner, cornerWidth, lineCap: PenLineCap.Square);
        var i = cornerWidth / 2;
        DrawCorner(dc, corner, new Point(i, i + arm), new Point(i, i), new Point(i + arm, i));
        DrawCorner(dc, corner, new Point(w - i - arm, i), new Point(w - i, i), new Point(w - i, i + arm));
        DrawCorner(dc, corner, new Point(w - i, h - i - arm), new Point(w - i, h - i), new Point(w - i - arm, h - i));
        DrawCorner(dc, corner, new Point(i + arm, h - i), new Point(i, h - i), new Point(i, h - i - arm));

        var big = Text($"{PixelWidth} × {PixelHeight}", h * 0.085, Brushes.White, bold: true);
        var ratio = Text(OutputArea.RatioText(PixelWidth, PixelHeight), h * 0.05, Muted, bold: false);
        var hint = Text(Textos.Salida_Patron_Ayuda, h * 0.032, Muted, bold: false);
        hint.MaxTextWidth = Math.Max(10, w * 0.8);
        hint.TextAlignment = TextAlignment.Center;

        var gap = h * 0.015;
        var blockWidth = Math.Max(big.Width, Math.Max(ratio.Width, hint.Width)) + h * 0.06;
        var blockHeight = big.Height + ratio.Height + hint.Height + 2 * gap + h * 0.05;
        var top = (h - blockHeight) / 2;
        dc.DrawRectangle(Back, null, new Rect((w - blockWidth) / 2, top, blockWidth, blockHeight), 8 * px, 8 * px);
        var y = top + h * 0.025;
        dc.DrawText(big, new Point((w - big.Width) / 2, y));
        y += big.Height + gap;
        dc.DrawText(ratio, new Point((w - ratio.Width) / 2, y));
        y += ratio.Height + gap;
        // Centred text: its origin is the left of the box MaxTextWidth gives it.
        dc.DrawText(hint, new Point((w - hint.MaxTextWidth) / 2, y));

        // Each side says which it is: «falta Derecha» is easier than «falta un borde».
        var size = h * 0.04;
        var inset = edge + h * 0.02;
        var upper = Text(Textos.Salida_Patron_Arriba, size, Brushes.White, bold: false);
        var lower = Text(Textos.Salida_Patron_Abajo, size, Brushes.White, bold: false);
        var left = Text(Textos.Salida_Patron_Izquierda, size, Brushes.White, bold: false);
        var right = Text(Textos.Salida_Patron_Derecha, size, Brushes.White, bold: false);
        dc.DrawText(upper, new Point((w - upper.Width) / 2, inset));
        dc.DrawText(lower, new Point((w - lower.Width) / 2, h - inset - lower.Height));
        dc.DrawText(left, new Point(inset, (h - left.Height) / 2));
        dc.DrawText(right, new Point(w - inset - right.Width, (h - right.Height) / 2));
    }

    private static void DrawCorner(DrawingContext dc, IPen pen, Point a, Point b, Point c)
    {
        dc.DrawLine(pen, a, b);
        dc.DrawLine(pen, b, c);
    }

    private static FormattedText Text(string text, double size, IBrush brush, bool bold) =>
        new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            AvaloniaFontCatalog.Current.Face("Segoe UI", bold ? 600 : 400, false).Typeface, Math.Max(1, size), brush); // no se traduce
}
