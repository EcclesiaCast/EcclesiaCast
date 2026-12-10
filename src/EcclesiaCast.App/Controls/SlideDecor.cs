using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// What the screen (<see cref="SlideView"/>) and the cards (<see cref="SlideThumbnail"/>)
/// draw the same way, so a card is the screen in small (tanda I, 10/12/2026):
/// the theme's background (a colour or a gradient), and around a block of
/// words its card and its accent stroke.
/// </summary>
public static class SlideDecor
{
    /// <summary>The theme's background: its colour, or the gradient from it to its second colour.</summary>
    public static Brush Background(SlideTheme theme, Brush fallback)
    {
        var first = Brush(theme.BackgroundColor) as SolidColorBrush;
        if (first is null)
            return fallback;
        if (string.IsNullOrWhiteSpace(theme.BackgroundColor2) || Brush(theme.BackgroundColor2) is not SolidColorBrush second)
            return first;

        var radians = theme.BackgroundAngle * Math.PI / 180;
        var dx = Math.Cos(radians) / 2;
        var dy = Math.Sin(radians) / 2;
        var gradient = new LinearGradientBrush(first.Color, second.Color,
            new Point(0.5 - dx, 0.5 - dy), new Point(0.5 + dx, 0.5 + dy));
        gradient.Freeze();
        return gradient;
    }

    /// <summary>A frozen brush for «#RRGGBB» or «#AARRGGBB»; null when it is not a colour.</summary>
    public static Brush? Brush(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return null;
        try
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex.Trim()));
            brush.Freeze();
            return brush;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>How thick the accent stroke of words of this size is.</summary>
    public static double StrokeOf(double fontSize) => Math.Clamp(fontSize * 0.11, 6, 18);

    /// <summary>
    /// The room between a card's edge and its words, or between a side bar
    /// and the words: in proportion to the letter, so a title and a
    /// reference look alike.
    /// </summary>
    public static Thickness PaddingOf(double fontSize, bool fill, BarPlace place)
    {
        if (fill)
            return new Thickness(fontSize * 0.5, fontSize * 0.16, fontSize * 0.5, fontSize * 0.2);
        return place == BarPlace.Left ? new Thickness(fontSize * 0.42, 0, 0, 0) : new Thickness(0);
    }

    /// <summary>
    /// The short rule under a block of words, on its side: what <see cref="BarPlace.Under"/> draws.
    /// </summary>
    public static Rectangle Rule(Brush brush, double fontSize, HAlign align) => new()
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

    /// <summary>
    /// Puts a card and a side bar on <paramref name="card"/>, the border that
    /// holds a block of words. With neither it is left bare.
    /// </summary>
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
    /// An extra box of a slide drawn whole: its card filling the box, its
    /// words (in a side bar or over a rule, if it has one) where the box puts
    /// them. <paramref name="effect"/> is the outline of the screen (null on
    /// the cards, which leave it out to stay light).
    /// </summary>
    public static FrameworkElement Box(SlideTextBox box, FontFamily mainFont, TextCase textCase, Effect? effect = null)
    {
        var size = Math.Max(8, box.FontSize);
        var align = box.AlignH;
        var text = new TextBlock
        {
            Text = SlideTextFit.ApplyCase(box.Text, box.Case ?? textCase) ?? string.Empty,
            FontFamily = string.IsNullOrWhiteSpace(box.FontFamily) ? mainFont : new FontFamily(box.FontFamily),
            FontSize = size,
            FontWeight = box.Bold ? FontWeights.Bold : FontWeights.Normal,
            FontStyle = box.Italic ? FontStyles.Italic : FontStyles.Normal,
            Foreground = Brush(box.Color) ?? Brushes.White,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = align switch
            {
                HAlign.Left => TextAlignment.Left,
                HAlign.Right => TextAlignment.Right,
                _ => TextAlignment.Center,
            },
            Effect = effect,
        };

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
        var sideBar = box.BarPlace == BarPlace.Left && barBrush is not null;
        if (sideBar)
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
        return new Border
        {
            Width = Math.Max(20, box.Width),
            Height = Math.Max(20, box.Height),
            Background = fill,
            Padding = fill is null ? new Thickness(0) : new Thickness(size * 0.5, 0, size * 0.5, 0),
            Child = words,
        };
    }
}
