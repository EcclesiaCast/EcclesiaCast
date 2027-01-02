using System.Globalization;
using System.Windows;
using System.Windows.Media;
using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// The test pattern for an LED screen (Ajustes → Pantallas): a red border all
/// round, orange corners, a grid of square cells, the diagonals and a circle,
/// with the size in the middle. On the screen it says at a glance what is
/// wrong: a border side missing is a picture cut or shifted that way; black
/// past the border is an area bigger than the screen; an oval instead of a
/// circle is a controller that stretches the picture.
/// </summary>
public sealed class OutputTestPattern : FrameworkElement
{
    public static readonly DependencyProperty PixelWidthProperty =
        DependencyProperty.Register(nameof(PixelWidth), typeof(int), typeof(OutputTestPattern),
            new FrameworkPropertyMetadata(1920, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty PixelHeightProperty =
        DependencyProperty.Register(nameof(PixelHeight), typeof(int), typeof(OutputTestPattern),
            new FrameworkPropertyMetadata(1080, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The width of the area in pixels of the output: what the middle says.</summary>
    public int PixelWidth
    {
        get => (int)GetValue(PixelWidthProperty);
        set => SetValue(PixelWidthProperty, value);
    }

    public int PixelHeight
    {
        get => (int)GetValue(PixelHeightProperty);
        set => SetValue(PixelHeightProperty, value);
    }

    private static readonly Brush Back = Frozen(Color.FromRgb(0x14, 0x14, 0x14));
    private static readonly Brush GridLine = Frozen(Color.FromRgb(0x5F, 0x5E, 0x5A));
    private static readonly Brush Circle = Frozen(Color.FromRgb(0xD3, 0xD1, 0xC7));
    private static readonly Brush Border = Frozen(Color.FromRgb(0xE2, 0x4B, 0x4A));
    private static readonly Brush Corner = Frozen(Color.FromRgb(0xEF, 0x9F, 0x27));
    private static readonly Brush Label = Frozen(Colors.White);
    private static readonly Brush Muted = Frozen(Color.FromRgb(0xB4, 0xB2, 0xA9));

    private static Brush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    protected override void OnRender(DrawingContext dc)
    {
        var w = ActualWidth;
        var h = ActualHeight;
        if (w <= 0 || h <= 0)
            return;

        // One pixel of the output, in the units WPF draws with: lines are
        // given in pixels of the LED, whatever the scale of Windows.
        var px = h / Math.Max(1, PixelHeight);
        var shortSide = Math.Min(w, h);

        dc.DrawRectangle(Back, null, new Rect(0, 0, w, h));

        // Square cells: eight rows, and as many columns as fit whole.
        var rows = 8;
        var columns = Math.Max(1, (int)Math.Round(w / (h / rows)));
        var thin = new Pen(GridLine, Math.Max(1, 2 * px));
        thin.Freeze();
        for (var c = 1; c < columns; c++)
        {
            var x = w * c / columns;
            dc.DrawLine(thin, new Point(x, 0), new Point(x, h));
        }

        for (var r = 1; r < rows; r++)
        {
            var y = h * r / rows;
            dc.DrawLine(thin, new Point(0, y), new Point(w, y));
        }

        dc.DrawLine(thin, new Point(0, 0), new Point(w, h));
        dc.DrawLine(thin, new Point(w, 0), new Point(0, h));

        var round = new Pen(Circle, Math.Max(1, 4 * px));
        round.Freeze();
        var radius = shortSide * 0.4;
        dc.DrawEllipse(null, round, new Point(w / 2, h / 2), radius, radius);

        // The border: drawn inside, so every one of its pixels is on the screen.
        var edge = Math.Max(2, 8 * px);
        var border = new Pen(Border, edge);
        border.Freeze();
        dc.DrawRectangle(null, border, new Rect(edge / 2, edge / 2, w - edge, h - edge));

        var arm = shortSide * 0.1;
        var cornerWidth = Math.Max(3, 14 * px);
        var corner = new Pen(Corner, cornerWidth) { StartLineCap = PenLineCap.Square, EndLineCap = PenLineCap.Square };
        corner.Freeze();
        var i = cornerWidth / 2;
        DrawCorner(dc, corner, new Point(i, i + arm), new Point(i, i), new Point(i + arm, i));
        DrawCorner(dc, corner, new Point(w - i - arm, i), new Point(w - i, i), new Point(w - i, i + arm));
        DrawCorner(dc, corner, new Point(w - i, h - i - arm), new Point(w - i, h - i), new Point(w - i - arm, h - i));
        DrawCorner(dc, corner, new Point(i + arm, h - i), new Point(i, h - i), new Point(i, h - i - arm));

        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var big = Text($"{PixelWidth} × {PixelHeight}", h * 0.085, Label, bold: true, dpi);
        var ratio = Text(OutputArea.RatioText(PixelWidth, PixelHeight), h * 0.05, Muted, bold: false, dpi);
        var hint = Text("Tiene que verse el borde rojo entero y el círculo redondo", h * 0.032, Muted, bold: false, dpi);
        hint.MaxTextWidth = Math.Max(10, w * 0.8);
        hint.TextAlignment = TextAlignment.Center;

        var gap = h * 0.015;
        var blockWidth = Math.Max(big.Width, Math.Max(ratio.Width, hint.Width)) + h * 0.06;
        var blockHeight = big.Height + ratio.Height + hint.Height + 2 * gap + h * 0.05;
        var top = (h - blockHeight) / 2;
        dc.DrawRoundedRectangle(Back, null, new Rect((w - blockWidth) / 2, top, blockWidth, blockHeight), 8 * px, 8 * px);
        var y0 = top + h * 0.025;
        dc.DrawText(big, new Point((w - big.Width) / 2, y0));
        y0 += big.Height + gap;
        dc.DrawText(ratio, new Point((w - ratio.Width) / 2, y0));
        y0 += ratio.Height + gap;
        // Centred text: its origin is the left of the box MaxTextWidth gives it.
        dc.DrawText(hint, new Point((w - hint.MaxTextWidth) / 2, y0));

        // Each side says which it is: «falta Derecha» is easier than «falta un borde».
        var size = h * 0.04;
        var inset = edge + h * 0.02;
        var upper = Text("Arriba", size, Label, bold: false, dpi);
        var lower = Text("Abajo", size, Label, bold: false, dpi);
        var left = Text("Izquierda", size, Label, bold: false, dpi);
        var right = Text("Derecha", size, Label, bold: false, dpi);
        dc.DrawText(upper, new Point((w - upper.Width) / 2, inset));
        dc.DrawText(lower, new Point((w - lower.Width) / 2, h - inset - lower.Height));
        dc.DrawText(left, new Point(inset, (h - left.Height) / 2));
        dc.DrawText(right, new Point(w - inset - right.Width, (h - right.Height) / 2));
    }

    private static void DrawCorner(DrawingContext dc, Pen pen, Point a, Point b, Point c)
    {
        dc.DrawLine(pen, a, b);
        dc.DrawLine(pen, b, c);
    }

    private static FormattedText Text(string text, double size, Brush brush, bool bold, double dpi) =>
        new(text, CultureInfo.GetCultureInfo("es-AR"), FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, bold ? FontWeights.SemiBold : FontWeights.Normal,
                FontStretches.Normal),
            Math.Max(1, size), brush, dpi);
}
