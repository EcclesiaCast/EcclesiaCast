using EcclesiaCast.Presentation.Strings;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The program's colour picker. What it offers and what it answers is in
/// <see cref="ColorPickerViewModel"/>; this window paints it.
/// </summary>
public sealed partial class ColorPickerWindow : Window
{
    private readonly ColorPickerViewModel _viewModel;
    private bool _painting;

    public ColorPickerWindow(ISettingsStore? settings, string? currentHex, bool allowTransparent = false)
    {
        InitializeComponent();
        _viewModel = new ColorPickerViewModel(settings, Read, currentHex, allowTransparent);
        TransparentButton.IsVisible = _viewModel.AllowTransparent;

        foreach (var hex in ColorPickerViewModel.Palette)
            PaletteGrid.Children.Add(MakeSwatch(hex));
        foreach (var hex in _viewModel.RecentlyUsed)
            RecentGrid.Children.Add(MakeSwatch(hex));
        RecentPanel.IsVisible = _viewModel.RecentlyUsed.Count > 0;

        _viewModel.Changed += Paint;
        Paint();

        HexBox.TextChanged += Hex_Changed;
        foreach (var slider in new[] { HueSlider, SatSlider, ValSlider })
            slider.PropertyChanged += Slider_Changed;
        WpfEnter.ReachesTheDefaultButton(this, Accept);
    }

    /// <summary>True when the operator chose a colour (WPF's DialogResult).</summary>
    public bool Accepted { get; private set; }

    /// <summary>The colour chosen, or <see cref="ColorPickerViewModel.Transparent"/>.</summary>
    public string Result => _viewModel.Result;

    /// <summary>What Avalonia takes as a colour; null when the text is not one.</summary>
    internal static (byte R, byte G, byte B)? Read(string text) =>
        Color.TryParse(text, out var color) ? (color.R, color.G, color.B) : null;

    private Button MakeSwatch(string hex)
    {
        var (r, g, b) = Read(hex) ?? (255, 255, 255);
        var button = new Button
        {
            Tag = hex,
            Background = new ImmutableSolidColorBrush(Color.FromRgb(r, g, b)),
        };
        button.Classes.Add("swatch");
        ToolTip.SetTip(button, hex);
        AutomationProperties.SetName(button, string.Format(Textos.Color_Muestra, hex));
        button.Click += (_, _) => _viewModel.Choose(hex);
        return button;
    }

    /// <summary>Puts the color everywhere: preview, code and the three fine sliders.</summary>
    private void Paint()
    {
        _painting = true;
        var (r, g, b) = _viewModel.Color;
        Preview.Background = new ImmutableSolidColorBrush(Color.FromRgb(r, g, b));
        HexBox.Text = _viewModel.Hex;
        HueSlider.Value = _viewModel.Hue;
        SatSlider.Value = _viewModel.Saturation;
        ValSlider.Value = _viewModel.Lightness;

        HueValue.Text = $"{(int)HueSlider.Value}";
        SatValue.Text = $"{(int)SatSlider.Value}";
        ValValue.Text = $"{(int)ValSlider.Value}";
        _painting = false;
    }

    private void Slider_Changed(object? sender, Avalonia.AvaloniaPropertyChangedEventArgs e)
    {
        if (!_painting && e.Property == RangeBase.ValueProperty)
            _viewModel.Adjust(HueSlider.Value, SatSlider.Value, ValSlider.Value);
    }

    private void Hex_Changed(object? sender, TextChangedEventArgs e)
    {
        // Avalonia raises this later than WPF: what the window wrote itself is
        // told apart by being the code of the colour it holds.
        if (!_painting && HexBox.Text != _viewModel.Hex)
            _viewModel.Type(HexBox.Text ?? string.Empty);
    }

    private void Accept()
    {
        _viewModel.Accept(HexBox.Text ?? string.Empty);
        Accepted = true;
        Close();
    }

    private void Accept_Click(object? sender, RoutedEventArgs e) => Accept();

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();

    private void Transparent_Click(object? sender, RoutedEventArgs e)
    {
        _viewModel.PickTransparent();
        Accepted = true;
        Close();
    }
}
