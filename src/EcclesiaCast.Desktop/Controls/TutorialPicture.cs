using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The small drawings a tutorial card can carry (<c>dibujo:</c>): how the
/// phone looks when it asks for the PIN and when it drives the projection.
/// Drawn with the same colors as the real page (<c>RemotePage</c>), not a photo,
/// so they never go out of date with the window's look. The same drawing as
/// App/Controls/TutorialPicture.cs.
/// </summary>
public static class TutorialPicture
{
    private static readonly IBrush Screen = Of("#14161C");
    private static readonly IBrush Panel = Of("#232630");
    private static readonly IBrush Line = Of("#2A2E3A");
    private static readonly IBrush Accent = Of("#2F63C9");
    private static readonly IBrush Live = Of("#C43B3B");
    private static readonly IBrush Muted = Of("#9AA1B2");

    /// <summary>The drawing named in the tutorial file, or null if there is none by that name.</summary>
    public static Control? Create(string name) => name switch
    {
        "celular-pin" => Phone(PinScreen()),
        "celular-control" => Phone(ControlScreen()),
        _ => null,
    };

    private static Control Phone(Control screen) => new Border
    {
        Width = 150,
        Height = 232,
        CornerRadius = new CornerRadius(18),
        Background = Of("#0B0C10"),
        BorderBrush = Of("#5A6072"),
        BorderThickness = new Thickness(3),
        Padding = new Thickness(5, 12, 5, 10),
        Child = new Border { CornerRadius = new CornerRadius(8), Background = Screen, ClipToBounds = true, Child = screen },
    };

    private static Control PinScreen()
    {
        var stack = new StackPanel { Margin = new Thickness(12, 30, 12, 0) };
        stack.Children.Add(Text(Textos.Marca_EcclesiaCast, 12, Brushes.White, bold: true, center: true));
        stack.Children.Add(Text(Textos.Tutorial_Dibujo_EscribiPin, 9, Muted, center: true, top: 6));

        var dots = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 0) };
        for (var i = 0; i < 4; i++)
            dots.Children.Add(Key("●", 22, 28, Panel, margin: new Thickness(2, 0, 2, 0)));
        stack.Children.Add(dots);
        stack.Children.Add(Key(Textos.Remoto_Pagina_Entrar, double.NaN, 24, Accent, margin: new Thickness(0, 16, 0, 0)));
        return stack;
    }

    private static Control ControlScreen()
    {
        var stack = new StackPanel { Margin = new Thickness(6, 6, 6, 0) };

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
        header.Children.Add(new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(4), Background = Live, Margin = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        header.Children.Add(Text(Textos.Tutorial_Dibujo_Santo, 9, Brushes.White, bold: true));
        stack.Children.Add(header);

        stack.Children.Add(Card(Textos.Diapositivas_Barra_Insignia, Textos.Tutorial_Dibujo_SantoVerso));

        stack.Children.Add(Row(top: 4, Key("◀", double.NaN, 24, Accent), Key("▶", double.NaN, 24, Accent)));
        stack.Children.Add(Row(top: 3, Key(Textos.Menu_Proyeccion_Clear, double.NaN, 18, Panel, 8), Key(Textos.Menu_Proyeccion_Black, double.NaN, 18, Panel, 8), Key(Textos.Menu_Proyeccion_Logo, double.NaN, 18, Panel, 8)));
        stack.Children.Add(Row(top: 3, Key(Textos.Galeria_SinFondo, double.NaN, 18, Panel, 8), Key(Textos.Tutorial_Dibujo_Salida, double.NaN, 18, Panel, 8)));

        var slides = new UniformGrid { Columns = 3, Margin = new Thickness(0, 5, 0, 0) };
        for (var i = 0; i < 3; i++)
            slides.Children.Add(new Border
            {
                Height = 22,
                Margin = new Thickness(1),
                CornerRadius = new CornerRadius(3),
                Background = Panel,
                BorderBrush = i == 1 ? Accent : Line,
                BorderThickness = new Thickness(i == 1 ? 2 : 1),
            });
        stack.Children.Add(slides);
        return stack;
    }

    private static Border Card(string label, string body)
    {
        var inner = new StackPanel();
        inner.Children.Add(Text(label, 7, Muted));
        inner.Children.Add(Text(body, 9, Brushes.White, top: 1, wrap: true));
        return new Border { Background = Panel, CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 4, 6, 5), Child = inner };
    }

    private static Control Row(double top, params Control[] keys)
    {
        var grid = new Grid { Margin = new Thickness(0, top, 0, 0) };
        for (var i = 0; i < keys.Length; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            keys[i].Margin = new Thickness(i == 0 ? 0 : 2, 0, i == keys.Length - 1 ? 0 : 2, 0);
            Grid.SetColumn(keys[i], i);
            grid.Children.Add(keys[i]);
        }

        return grid;
    }

    private static Border Key(string text, double width, double height, IBrush fill, double size = 12, Thickness margin = default) => new()
    {
        Width = width,
        Height = height,
        CornerRadius = new CornerRadius(5),
        Background = fill,
        Margin = margin,
        Child = Text(text, size, Brushes.White, center: true, vcenter: true),
    };

    private static TextBlock Text(string text, double size, IBrush color, bool bold = false, bool center = false,
        double top = 0, bool wrap = false, bool vcenter = false) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = color,
        FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal,
        HorizontalAlignment = center ? HorizontalAlignment.Center : HorizontalAlignment.Left,
        VerticalAlignment = vcenter ? VerticalAlignment.Center : VerticalAlignment.Top,
        TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
        Margin = new Thickness(0, top, 0, 0),
    };

    private static SolidColorBrush Of(string hex) => new(Color.Parse(hex));
}
