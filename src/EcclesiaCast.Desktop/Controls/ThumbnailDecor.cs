using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Presentation.Rendering;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// What a card of the grid draws around its words, in Avalonia: the WPF
/// <c>SlideDecor</c> (a sermon design's card and accent stroke, the short rule
/// under the words, the extra boxes of a slide). The numbers are WPF's and
/// <c>ThumbnailTests</c> reads them from its source.
/// </summary>
internal static partial class ThumbnailDecor
{
    /// <summary>How thick the accent stroke of words of this size is.</summary>
    public static double StrokeOf(double fontSize) => Math.Clamp(fontSize * 0.11, 6, 18);

    /// <summary>The room between a card's edge and its words, or between a side bar and the words.</summary>
    public static Thickness PaddingOf(double fontSize, bool fill, BarPlace place)
    {
        if (fill)
            return new Thickness(fontSize * 0.5, fontSize * 0.16, fontSize * 0.5, fontSize * 0.2);
        return place == BarPlace.Left ? new Thickness(fontSize * 0.42, 0, 0, 0) : new Thickness(0);
    }

    /// <summary>A brush for «#RRGGBB» or «#AARRGGBB»; null when it is not a colour.</summary>
    public static IBrush? Brush(string? hex) =>
        !string.IsNullOrWhiteSpace(hex) && Color.TryParse(hex.Trim(), out var color) ? new SolidColorBrush(color) : null;

    /// <summary>The short rule under a block of words, on its side: what <see cref="BarPlace.Under"/> draws.</summary>
    public static Rectangle Rule(IBrush brush, double fontSize, HAlign align) => new()
    {
        Fill = brush,
        Height = StrokeOf(fontSize),
        Width = Math.Max(110, fontSize * 2.1),
        Margin = new Thickness(0, fontSize * 0.22, 0, 0),
        HorizontalAlignment = align switch
        {
            HAlign.Left => HorizontalAlignment.Left,
            HAlign.Right => HorizontalAlignment.Right,
            _ => HorizontalAlignment.Center,
        },
    };

    /// <summary>Puts a card and a side bar on <paramref name="card"/>, the border that holds a block of words.</summary>
    public static void Dress(Border card, string? fill, string? bar, BarPlace place, double fontSize)
    {
        var fillBrush = Brush(fill);
        var barBrush = place == BarPlace.Left ? Brush(bar) : null;
        card.Background = fillBrush;
        card.BorderBrush = barBrush;
        card.BorderThickness = barBrush is null ? new Thickness(0) : new Thickness(StrokeOf(fontSize), 0, 0, 0);
        card.Padding = PaddingOf(fontSize, fillBrush is not null, barBrush is null ? BarPlace.None : place);
    }

    /// <summary>
    /// An extra box of a slide drawn whole: its card filling the box, its words
    /// (in a side bar or over a rule, if it has one) where the box puts them.
    /// </summary>
    public static Control Box(SlideTextBox box, string mainFont, TextCase textCase)
    {
        if (box.Qr)
        {
            // As big as fits the box, in its middle.
            var holder = new Grid { Width = Math.Max(20, box.Width), Height = Math.Max(20, box.Height) };
            var side = Math.Max(20, Math.Min(box.Width, box.Height));
            if (QrArt.Draw(box.Text, side) is { } code)
            {
                var framed = Framed(code, new Rectangle { Fill = Brushes.White }, side, side, box.Shadow, box.Border);
                framed.HorizontalAlignment = HorizontalAlignment.Center;
                framed.VerticalAlignment = VerticalAlignment.Center;
                holder.Children.Add(framed);
            }

            return holder;
        }

        var size = Math.Max(8, box.FontSize);
        var align = box.AlignH;
        var shown = SlideTextFit.ApplyCase(box.Text, box.Case ?? textCase) ?? string.Empty;
        var family = string.IsNullOrWhiteSpace(box.FontFamily) ? mainFont : box.FontFamily;
        // A box's bold is a real bold, unlike the semibold of the main words.
        var weight = box.Bold ? 700 : SlideTextFit.NormalWeight;

        // The second version of a verse is as long as the verse: it shrinks to
        // fit its box, as the main words do, instead of spilling out of it.
        if (box.SecondVersion)
            size = FittingSize(shown, family, weight, box, size);

        var text = new TextBlock
        {
            Text = shown,
            FontSize = size,
            FontStyle = box.Italic ? FontStyle.Italic : FontStyle.Normal,
            Foreground = Brush(box.Color) ?? Brushes.White,
            TextWrapping = TextWrapping.Wrap,
            ClipToBounds = false,
            TextAlignment = align switch
            {
                HAlign.Left => TextAlignment.Left,
                HAlign.Right => TextAlignment.Right,
                _ => TextAlignment.Center,
            },
        };
        AvaloniaFontCatalog.Current.Face(family, weight, box.Italic).ApplyTo(text);

        var words = new StackPanel
        {
            VerticalAlignment = box.AlignV switch
            {
                VAlign.Top => VerticalAlignment.Top,
                VAlign.Bottom => VerticalAlignment.Bottom,
                _ => VerticalAlignment.Center,
            },
        };
        var barBrush = Brush(box.Bar);
        if (box.BarPlace == BarPlace.Left && barBrush is not null)
        {
            // The bar goes beside the words, as tall as they are, on their side of the box.
            words.HorizontalAlignment = align switch
            {
                HAlign.Right => HorizontalAlignment.Right,
                HAlign.Center => HorizontalAlignment.Center,
                _ => HorizontalAlignment.Left,
            };
            words.Children.Add(new Border
            {
                BorderBrush = barBrush,
                BorderThickness = new Thickness(StrokeOf(size), 0, 0, 0),
                Padding = PaddingOf(size, false, BarPlace.Left),
                Child = text,
            });
        }
        else
        {
            words.Children.Add(text);
        }

        if (box.BarPlace == BarPlace.Under && barBrush is not null)
            words.Children.Add(Rule(barBrush, size, align));

        var fill = Brush(box.Fill);
        var width = Math.Max(20, box.Width);
        var height = Math.Max(20, box.Height);
        var card = new Border
        {
            Width = width,
            Height = height,
            Background = fill,
            Padding = fill is null ? new Thickness(0) : new Thickness(size * 0.5, 0, size * 0.5, 0),
            Child = words,
        };
        return Framed(card, fill is null ? null : new Rectangle { Fill = fill }, width, height, box.Shadow, box.Border);
    }

    /// <summary>
    /// The biggest letter, up to <paramref name="size"/>, at which the words fit
    /// the box: its width (less the card's sides, if it has one) and its height.
    /// Never under 16.
    /// </summary>
    private static double FittingSize(string text, string family, int weight, SlideTextBox box, double size)
    {
        if (string.IsNullOrWhiteSpace(text))
            return size;

        var face = AvaloniaFontCatalog.Current.Face(family, weight, box.Italic);
        var typeface = face.Typeface;
        while (size > 16)
        {
            var sides = string.IsNullOrWhiteSpace(box.Fill) ? 0 : size;
            using var layout = new TextLayout(text, typeface, size, Brushes.White,
                textWrapping: TextWrapping.Wrap, maxWidth: Math.Max(20, box.Width - sides));
            if (layout.Height <= Math.Max(20, box.Height))
                break;
            size = Math.Max(16, size * 0.94);
        }

        return size;
    }
}
