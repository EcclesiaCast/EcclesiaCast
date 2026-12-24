using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// The strip over a design editor that says in which shape it is drawing, with
/// a button to change it (tanda U). Hidden while the screen is 16:9.
/// </summary>
public sealed class DesignShapeBar : Border
{
    private readonly TextBlock _text = new()
    {
        Foreground = Brushes.White,
        FontSize = 13,
        FontWeight = FontWeights.SemiBold,
        VerticalAlignment = VerticalAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
    };

    private readonly Button _switch = new() { Padding = new Thickness(12, 4, 12, 4), FontSize = 12, Margin = new Thickness(12, 0, 0, 0) };

    private bool _onScreenShape;

    public DesignShapeBar()
    {
        CornerRadius = new CornerRadius(6);
        BorderThickness = new Thickness(2);
        Background = new SolidColorBrush(Color.FromArgb(0x33, 0xFF, 0xC8, 0x3D));
        BorderBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xC8, 0x3D));
        Padding = new Thickness(10, 6, 10, 6);
        Margin = new Thickness(0, 0, 0, 8);
        Visibility = Visibility.Collapsed;

        var panel = new DockPanel();
        DockPanel.SetDock(_switch, Dock.Right);
        panel.Children.Add(_switch);
        panel.Children.Add(_text);
        Child = panel;

        _switch.SetResourceReference(StyleProperty, "DarkButton");
        _switch.Click += (_, _) => Chosen?.Invoke(!_onScreenShape);
    }

    /// <summary>The other shape was asked for: true the screen's, false 16:9.</summary>
    public event Action<bool>? Chosen;

    /// <summary>Says the shape of <paramref name="canvas"/>; without a way to change it in a gallery.</summary>
    public void Show(SlideCanvas canvas, bool canSwitch = true)
    {
        var screen = DesignShapes.Screen;
        Visibility = screen.IsDesign ? Visibility.Collapsed : Visibility.Visible;
        _onScreenShape = !canvas.IsDesign;
        var doing = canSwitch ? "Diseñando" : "Se muestra";
        _text.Text = _onScreenShape
            ? $"📐 {doing} en la forma de tu pantalla ({canvas.ShapeName})"
            : $"📐 {doing} en 16:9 · tu pantalla es {screen.ShapeName}";
        _switch.Content = _onScreenShape ? "Cambiar a 16:9" : $"Cambiar a {screen.ShapeName}";
        _switch.Visibility = canSwitch ? Visibility.Visible : Visibility.Collapsed;
    }
}
