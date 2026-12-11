using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EcclesiaCast.App.Controls;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.App.Views;

/// <summary>
/// «Color o degradé…» of the background button over the slides (tanda R,
/// 11/12/2026): a plain colour, or a gradient of two colours and a direction,
/// with a preview. The colours offered look good on a projector; «Otro
/// color…» opens the full colour picker for any other.
/// </summary>
public partial class BackgroundFillWindow : Window
{
    private string _first;
    private string _second;
    private double _angle;
    private bool _ready;

    /// <param name="forWhat">«la canción «Santo»», «el sermón «…»» or «la Biblia».</param>
    /// <param name="current">The colour or gradient it has, to start from it.</param>
    /// <param name="textColor">The colour of the letters of its theme, for the preview.</param>
    public BackgroundFillWindow(string forWhat, BackgroundFill? current, string? textColor)
    {
        InitializeComponent();
        IntroText.Text = $"Fondo propio para {forWhat}. Le gana al fondo del tema y, cuando se proyecta, "
                         + "saca la imagen o el video que esté puesto.";
        PreviewText.Foreground = SlideDecor.Brush(textColor) ?? Brushes.White;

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
                Style = (Style)FindResource("SegRadio"),
                // They wrap in the column of the colours: one row did not fit.
                Margin = new Thickness(0, 0, 6, 6),
                IsChecked = i == BackgroundFill.DirectionIndex(_angle),
            };
            radio.Checked += (_, _) =>
            {
                _angle = angle;
                Refresh();
            };
            DirectionPanel.Children.Add(radio);
        }

        foreach (var (name, fill) in BackgroundFill.SuggestedGradients)
        {
            var tile = new Button
            {
                Style = (Style)FindResource("DarkButton"),
                Padding = new Thickness(3),
                Margin = new Thickness(0, 0, 6, 6),
                ToolTip = name,
                Cursor = System.Windows.Input.Cursors.Hand,
                Content = new Border
                {
                    Width = 52,
                    Height = 30,
                    CornerRadius = new CornerRadius(3),
                    Background = FillPicture.Brush(fill),
                },
            };
            System.Windows.Automation.AutomationProperties.SetName(tile, name);
            tile.Click += (_, _) =>
            {
                _first = fill.Color;
                _second = fill.Color2!;
                _angle = fill.Angle;
                foreach (var radio in DirectionPanel.Children.OfType<RadioButton>().Select((r, i) => (r, i)))
                    radio.r.IsChecked = radio.i == BackgroundFill.DirectionIndex(_angle);
                Refresh();
            };
            ReadyPanel.Children.Add(tile);
        }

        _ready = true;
        Refresh();
    }

    /// <summary>What was chosen, once the window closes with «Usar este fondo».</summary>
    public BackgroundFill? Fill { get; private set; }

    private bool IsGradient => GradientRadio.IsChecked == true;

    private BackgroundFill Current => IsGradient
        ? new BackgroundFill(_first, _second, _angle)
        : new BackgroundFill(_first);

    private void Kind_Checked(object sender, RoutedEventArgs e) => Refresh();

    private void Refresh()
    {
        if (!_ready)
            return;

        GradientPanel.Visibility = IsGradient ? Visibility.Visible : Visibility.Collapsed;
        FirstCaption.Text = IsGradient ? "Primer color" : "Color";
        FillPalette(FirstPalette, _first, hex => _first = hex);
        FillPalette(SecondPalette, _second, hex => _second = hex);

        var fill = Current;
        Preview.Background = FillPicture.Brush(fill);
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
            panel.Children.Add(Swatch(name, hex, isChosen, () => choose(hex)));
        }

        // A colour picked with «Otro color…» shows framed at the end of the row.
        if (!inPalette)
            panel.Children.Add(Swatch($"Elegido: {chosen}", chosen, true, () => { }));

        var other = new Button
        {
            Content = "Otro color…",
            Style = (Style)FindResource("DarkButton"),
            Padding = new Thickness(10, 4, 10, 4),
            Margin = new Thickness(0, 0, 6, 6),
            ToolTip = "Elegir cualquier color",
        };
        other.Click += (_, _) =>
        {
            if (ColorPickerHelper.Pick(chosen) is { } picked && BackgroundFill.Normal(picked) is { } hex)
            {
                choose(hex);
                Refresh();
            }
        };
        panel.Children.Add(other);
    }

    private Button Swatch(string name, string hex, bool chosen, Action choose)
    {
        var button = new Button
        {
            Width = 30,
            Height = 30,
            Margin = new Thickness(0, 0, 4, 6),
            Padding = new Thickness(0),
            ToolTip = $"{name} ({hex})",
            Cursor = System.Windows.Input.Cursors.Hand,
            Template = SwatchTemplate,
            Content = new Border
            {
                CornerRadius = new CornerRadius(4),
                Background = SlideDecor.Brush(hex) ?? Brushes.Transparent,
                BorderBrush = chosen ? (Brush)FindResource("AccentBrush") : (Brush)FindResource("LineBrush"),
                BorderThickness = new Thickness(chosen ? 3 : 1),
            },
        };
        System.Windows.Automation.AutomationProperties.SetName(button, name);
        button.Click += (_, _) =>
        {
            choose();
            Refresh();
        };
        return button;
    }

    /// <summary>A button that is only its content: the little square of colour.</summary>
    private static readonly ControlTemplate SwatchTemplate = MakeSwatchTemplate();

    private static ControlTemplate MakeSwatchTemplate()
    {
        var template = new ControlTemplate(typeof(Button))
        {
            VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)),
        };
        template.Seal();
        return template;
    }

    // ── Siempre entera en la pantalla (tanda S de la 1.6.1) ─────

    private void Window_Loaded(object sender, RoutedEventArgs e) => KeepOnScreen();

    /// <summary>
    /// Choosing «Degradé» makes it taller: it moves up by itself so the buttons
    /// never end up below the edge, without the person having to drag it.
    /// </summary>
    private void Window_SizeChanged(object sender, SizeChangedEventArgs e) => KeepOnScreen();

    private void KeepOnScreen()
    {
        if (WorkAreaHere() is not { } area)
            return;

        // Never taller or wider than the screen: past that, the column of the
        // colours scrolls and the buttons stay in sight.
        MaxHeight = Math.Max(300, area.Height - 16);
        MaxWidth = Math.Max(500, area.Width - 16);

        var height = ActualHeight > 0 ? ActualHeight : Height;
        var width = ActualWidth > 0 ? ActualWidth : Width;
        if (double.IsNaN(height) || double.IsNaN(width))
            return;

        if (Top + height > area.Bottom)
            Top = Math.Max(area.Top, area.Bottom - height);
        if (Top < area.Top)
            Top = area.Top;
        if (Left + width > area.Right)
            Left = Math.Max(area.Left, area.Right - width);
        if (Left < area.Left)
            Left = area.Left;
    }

    /// <summary>The usable part (without the taskbar) of the screen the window is on, in WPF units.</summary>
    private Rect? WorkAreaHere()
    {
        try
        {
            var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            if (handle == IntPtr.Zero)
                return SystemParameters.WorkArea;

            var screen = System.Windows.Forms.Screen.FromHandle(handle).WorkingArea;
            var dpi = VisualTreeHelper.GetDpi(this);
            return new Rect(
                screen.Left / dpi.DpiScaleX, screen.Top / dpi.DpiScaleY,
                screen.Width / dpi.DpiScaleX, screen.Height / dpi.DpiScaleY);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return SystemParameters.WorkArea;
        }
    }

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        Fill = Current;
        DialogResult = true;
    }
}
