using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The strip over a design editor that says in which shape it is drawing, with
/// a button to change it (tanda U; the WPF control of the same name). Hidden
/// while the screen is 16:9.
/// </summary>
public sealed class DesignShapeBar : Border
{
    private readonly TextBlock _text = new()
    {
        Foreground = Brushes.White,
        FontSize = 13,
        FontWeight = FontWeight.SemiBold,
        VerticalAlignment = VerticalAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
    };

    private readonly PathIcon _sign = new()
    {
        Width = 13,
        Height = 13,
        Foreground = Brushes.White,
        Margin = new Thickness(0, 0, 7, 0),
        VerticalAlignment = VerticalAlignment.Center,
    };

    private readonly Button _switch = new()
    {
        Padding = new Thickness(12, 4, 12, 4),
        FontSize = 12,
        Margin = new Thickness(12, 0, 0, 0),
        VerticalAlignment = VerticalAlignment.Center,
    };

    private bool _onScreenShape;

    public DesignShapeBar()
    {
        CornerRadius = new CornerRadius(6);
        BorderThickness = new Thickness(2);
        Background = new SolidColorBrush(Color.FromArgb(0x33, 0xFF, 0xC8, 0x3D));
        BorderBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xC8, 0x3D));
        Padding = new Thickness(10, 6, 10, 6);
        Margin = new Thickness(0, 0, 0, 8);
        IsVisible = false;

        var panel = new DockPanel();
        DockPanel.SetDock(_switch, Dock.Right);
        DockPanel.SetDock(_sign, Dock.Left);
        panel.Children.Add(_switch);
        panel.Children.Add(_sign);
        panel.Children.Add(_text);
        Child = panel;

        if (Application.Current is { } app)
        {
            _switch.Theme = app.FindResource("DarkButton") as ControlTheme;
            if (app.FindResource("SetSquareSign") is Geometry sign)
                _sign.Data = sign;
        }

        _switch.Click += (_, _) => Chosen?.Invoke(!_onScreenShape);
    }

    /// <summary>The other shape was asked for: true the screen's, false 16:9.</summary>
    public event Action<bool>? Chosen;

    /// <summary>What it says, and its button, for the tests.</summary>
    internal string? Says => _text.Text;

    internal Button Switch => _switch;

    /// <summary>Says the shape of <paramref name="canvas"/>; without a way to change it in a gallery.</summary>
    public void Show(SlideCanvas canvas, bool canSwitch = true)
    {
        var screen = DesignShapes.Screen;
        IsVisible = !screen.IsDesign;
        _onScreenShape = !canvas.IsDesign;
        _text.Text = _onScreenShape
            ? string.Format(canSwitch ? Textos.FormaDiseno_Barra_EnPantalla : Textos.FormaDiseno_Barra_MuestraEnPantalla,
                DesignShapes.NameOf(canvas))
            : string.Format(canSwitch ? Textos.FormaDiseno_Barra_En169 : Textos.FormaDiseno_Barra_MuestraEn169,
                DesignShapes.NameOf(screen));
        var other = string.Format(Textos.FormaDiseno_Barra_Cambiar, DesignShapes.NameOf(_onScreenShape ? SlideCanvas.Design : screen));
        _switch.Content = other;
        AutomationProperties.SetName(_switch, other);
        _switch.IsVisible = canSwitch;
    }
}
