using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// «Color o degradé…» of the background button over the slides: a plain
/// colour, or a gradient of two colours and a direction, with a preview. The
/// colours offered look good on a projector; «Otro color…» opens the full
/// colour picker for any other.
/// </summary>
public sealed partial class BackgroundFillWindow : Window
{
    private readonly IColorPicker? _picker;
    private string _first;
    private string _second;
    private double _angle;
    private readonly bool _ready;

    /// <param name="forWhat">«la canción «Santo»», «el sermón «…»» or «la Biblia».</param>
    /// <param name="current">The colour or gradient it has, to start from it.</param>
    /// <param name="textColor">The colour of the letters of its theme, for the preview.</param>
    /// <param name="picker">The full colour picker behind «Otro color…».</param>
    public BackgroundFillWindow(string forWhat, BackgroundFill? current, string? textColor, IColorPicker? picker = null)
    {
        InitializeComponent();
        _picker = picker;
        IntroText.Text = string.Format(Textos.Fondo_Ventana_Intro, forWhat);
        PreviewText.Foreground = Color.TryParse(textColor ?? string.Empty, out var color)
            ? new SolidColorBrush(color)
            : Brushes.White;

        var ready = BackgroundFill.SuggestedGradients[0].Fill;
        _first = current?.Color ?? "#0B1A33";
        _second = current?.Color2 ?? ready.Color2!;
        _angle = current?.IsGradient == true ? current.Angle : ready.Angle;
        if (current?.IsGradient == true)
            GradientRadio.IsChecked = true;

        for (var i = 0; i < BackgroundFill.Directions.Count; i++)
        {
            var (name, angle) = BackgroundFill.Directions[i];
            var radio = new RadioButton
            {
                Content = name,
                GroupName = "Direction",
                // They wrap in the column of the colours: one row did not fit.
                Margin = new Thickness(0, 0, 6, 6),
                IsChecked = i == BackgroundFill.DirectionIndex(_angle),
            };
            radio.Classes.Add("seg");
            radio.IsCheckedChanged += (_, _) =>
            {
                if (radio.IsChecked != true)
                    return;
                _angle = angle;
                Refresh();
            };
            DirectionPanel.Children.Add(radio);
        }

        foreach (var (name, fill) in BackgroundFill.SuggestedGradients)
        {
            var tile = new Button
            {
                Theme = (Avalonia.Styling.ControlTheme?)this.FindResource("DarkButton"),
                Padding = new Thickness(3),
                Margin = new Thickness(0, 0, 6, 6),
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                Content = new Border
                {
                    Width = 52,
                    Height = 30,
                    CornerRadius = new CornerRadius(3),
                    Background = BackgroundBrush.Of(fill),
                },
            };
            ToolTip.SetTip(tile, name);
            AutomationProperties.SetName(tile, name);
            tile.Click += (_, _) =>
            {
                _first = fill.Color;
                _second = fill.Color2!;
                _angle = fill.Angle;
                for (var i = 0; i < DirectionPanel.Children.Count; i++)
                    ((RadioButton)DirectionPanel.Children[i]).IsChecked = i == BackgroundFill.DirectionIndex(_angle);
                Refresh();
            };
            ReadyPanel.Children.Add(tile);
        }

        GradientRadio.IsCheckedChanged += (_, _) => Refresh();
        _ready = true;
        Refresh();
        WpfEnter.ReachesTheDefaultButton(this, Accept);
        Opened += (_, _) => KeepOnScreen();
        SizeChanged += (_, _) => KeepOnScreen();
    }

    /// <summary>What was chosen, once the window closes with «Usar este fondo».</summary>
    public BackgroundFill? Fill { get; private set; }

    private bool IsGradient => GradientRadio.IsChecked == true;

    private BackgroundFill Current => IsGradient
        ? new BackgroundFill(_first, _second, _angle)
        : new BackgroundFill(_first);

    private void Refresh()
    {
        if (!_ready)
            return;

        GradientPanel.IsVisible = IsGradient;
        FirstCaption.Text = IsGradient ? Textos.Fondo_Ventana_PrimerColor : Textos.Fondo_Ventana_Color;
        FillPalette(FirstPalette, _first, hex => _first = hex);
        FillPalette(SecondPalette, _second, hex => _second = hex);

        var fill = Current;
        Preview.Background = BackgroundBrush.Of(fill);
        PreviewHex.Text = fill.Color2 is { } second ? $"{fill.Color} → {second}" : fill.Color;
    }

    /// <summary>A row of the colours of the palette, the chosen one framed, and «Otro color…» at the end.</summary>
    private void FillPalette(WrapPanel panel, string chosen, Action<string> choose)
    {
        panel.Children.Clear();
        var inPalette = false;
        foreach (var (name, hex) in BackgroundFill.Palette)
        {
            var isChosen = string.Equals(hex, chosen, StringComparison.OrdinalIgnoreCase);
            inPalette |= isChosen;
            panel.Children.Add(Swatch(name, $"{name} ({hex})", hex, isChosen, () => choose(hex)));
        }

        // A colour picked with «Otro color…» shows framed at the end of the row.
        if (!inPalette)
        {
            var label = string.Format(Textos.Fondo_Ventana_Elegido, chosen);
            panel.Children.Add(Swatch(label, label, chosen, true, () => { }));
        }

        var other = new Button
        {
            Content = Textos.Fondo_Ventana_OtroColor,
            Theme = (Avalonia.Styling.ControlTheme?)this.FindResource("DarkButton"),
            Padding = new Thickness(10, 4),
            Margin = new Thickness(0, 0, 6, 6),
        };
        ToolTip.SetTip(other, Textos.Fondo_Ventana_OtroColorAyuda);
        other.Click += (_, _) =>
        {
            if (_picker?.Pick(chosen) is { } picked && BackgroundFill.Normal(picked) is { } hex)
            {
                choose(hex);
                Refresh();
            }
        };
        panel.Children.Add(other);
    }

    private Button Swatch(string name, string tip, string hex, bool chosen, Action choose)
    {
        var button = new Button
        {
            Content = new Border
            {
                CornerRadius = new CornerRadius(4),
                Background = Color.TryParse(hex, out var color) ? new SolidColorBrush(color) : Brushes.Transparent,
                BorderBrush = (IBrush?)this.FindResource(chosen ? "AccentBrush" : "LineBrush"),
                BorderThickness = new Thickness(chosen ? 3 : 1),
            },
        };
        button.Classes.Add("swatch");
        ToolTip.SetTip(button, tip);
        AutomationProperties.SetName(button, name);
        button.Click += (_, _) =>
        {
            choose();
            Refresh();
        };
        return button;
    }

    /// <summary>
    /// Choosing «Degradé» makes it taller: it is never taller than the screen
    /// (past that the column of the colours scrolls) and it moves up by itself
    /// so the buttons never end up below the edge.
    /// </summary>
    private void KeepOnScreen()
    {
        if ((Screens.ScreenFromWindow(this) ?? Screens.Primary) is not { } screen)
            return;

        var area = screen.WorkingArea;
        // Room for the window's title bar.
        MaxHeight = Math.Max(300, area.Height / screen.Scaling - 48);
        var height = (int)((Bounds.Height + 32) * screen.Scaling);
        if (Position.Y + height > area.Bottom)
            Position = new PixelPoint(Position.X, Math.Max(area.Y, area.Bottom - height));
    }

    private void Accept() => Accept_Click(this, new RoutedEventArgs());

    private void Accept_Click(object? sender, RoutedEventArgs e)
    {
        Fill = Current;
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();
}
