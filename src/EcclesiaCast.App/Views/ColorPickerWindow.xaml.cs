using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EcclesiaCast.App.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Views;

/// <summary>
/// A themed color picker: the color chosen with its code, a big palette (tones
/// by lightness plus greys), the colors used lately, and a fine adjustment
/// with hue, intensity and lightness.
/// </summary>
public partial class ColorPickerWindow : Window
{
    /// <summary>Returned when the operator picks "Transparent".</summary>
    public const string Transparent = ColorPickerViewModel.Transparent;

    private readonly ColorPickerViewModel _viewModel;
    private bool _loading;

    public ColorPickerWindow(string? currentHex, bool allowTransparent = false)
    {
        _loading = true; // the sliders raise ValueChanged while the window is being built
        InitializeComponent();
        _viewModel = new ColorPickerViewModel(ColorPickerHelper.Settings, Read, currentHex, allowTransparent);
        TransparentButton.Visibility = _viewModel.AllowTransparent ? Visibility.Visible : Visibility.Collapsed;

        foreach (var hex in ColorPickerViewModel.Palette)
            PaletteGrid.Children.Add(MakeSwatch(hex));
        foreach (var hex in _viewModel.RecentlyUsed)
            RecentGrid.Children.Add(MakeSwatch(hex));
        RecentPanel.Visibility = _viewModel.RecentlyUsed.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        _viewModel.Changed += Paint;
        Paint();
    }

    public string ResultHex => _viewModel.Result;

    private Button MakeSwatch(string hex)
    {
        var button = new Button
        {
            Height = 24,
            Margin = new Thickness(2),
            MinWidth = 24,
            Cursor = System.Windows.Input.Cursors.Hand,
            Tag = hex,
            ToolTip = hex,
            Template = SwatchTemplate,
            Background = new SolidColorBrush(ToColor(Read(hex) ?? (255, 255, 255))),
        };
        AutomationProperties_SetName(button, hex);
        button.Click += Swatch_Click;
        return button;
    }

    private static void AutomationProperties_SetName(DependencyObject element, string name)
        => System.Windows.Automation.AutomationProperties.SetName(element, "Color " + name);

    private ControlTemplate SwatchTemplate { get; } = BuildSwatchTemplate();

    private static ControlTemplate BuildSwatchTemplate()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetBinding(Border.BackgroundProperty,
            new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(3));
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        return new ControlTemplate(typeof(Button)) { VisualTree = border };
    }

    /// <summary>What WPF takes as a colour; null when the text is not one.</summary>
    private static (byte R, byte G, byte B)? Read(string text)
    {
        try
        {
            var color = (Color)ColorConverter.ConvertFromString(text);
            return (color.R, color.G, color.B);
        }
        catch
        {
            // Texto incompleto/ inválido.
            return null;
        }
    }

    private static Color ToColor((byte R, byte G, byte B) color) => Color.FromRgb(color.R, color.G, color.B);

    /// <summary>Puts the color everywhere: preview, code and the three fine sliders.</summary>
    private void Paint()
    {
        _loading = true;
        Preview.Background = new SolidColorBrush(ToColor(_viewModel.Color));
        HexBox.Text = _viewModel.Hex;
        HueSlider.Value = _viewModel.Hue;
        SatSlider.Value = _viewModel.Saturation;
        ValSlider.Value = _viewModel.Lightness;

        HueValue.Text = $"{(int)HueSlider.Value}";
        SatValue.Text = $"{(int)SatSlider.Value}";
        ValValue.Text = $"{(int)ValSlider.Value}";
        _loading = false;
    }

    private void Hsv_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading)
            return;

        _viewModel.Adjust(HueSlider.Value, SatSlider.Value, ValSlider.Value);
    }

    private void Hex_Changed(object sender, TextChangedEventArgs e)
    {
        if (!_loading)
            _viewModel.Type(HexBox.Text);
    }

    /// <summary>The dropper: this window gets out of the way and the colour is taken from the screen.</summary>
    private void Dropper_Click(object sender, RoutedEventArgs e)
    {
        // Out of the way, off the screen: hiding a dialog would close it, and
        // a window without transparency ignores Opacity.
        var (left, top) = (Left, Top);
        Left = -32000;
        Top = -32000;
        try
        {
            if (EcclesiaCast.App.Services.ScreenColorPicker.Pick() is { } color)
                _viewModel.Choose(color.R, color.G, color.B);
        }
        finally
        {
            Left = left;
            Top = top;
            Activate();
        }
    }

    private void Swatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string hex })
            _viewModel.Choose(hex);
    }

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.Accept(HexBox.Text);
        DialogResult = true;
    }

    private void Transparent_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.PickTransparent();
        DialogResult = true;
    }
}
