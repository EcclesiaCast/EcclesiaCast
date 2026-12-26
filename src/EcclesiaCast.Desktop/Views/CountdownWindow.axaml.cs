using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// Sets up the "we start in 5:00" screen. Everything it decides is in
/// <see cref="CountdownViewModel"/>.
/// </summary>
public sealed partial class CountdownWindow : Window
{
    private readonly CountdownViewModel _countdown;
    private bool _loading = true;

    public CountdownWindow(CountdownViewModel countdown)
    {
        InitializeComponent();
        _countdown = countdown;
        DataContext = countdown;

        MinutesBox.AddHandler(TextInputEvent, Digits_Only, RoutingStrategies.Tunnel);
        ClockBox.GotFocus += (_, _) => _countdown.ByClock = true;
        Opened += (_, _) =>
        {
            MinutesBox.Focus();
            MinutesBox.SelectAll();
        };

        // No words, and a see-through screen: the preview is the black of its frame, as in WPF.
        Preview.Slide = new SlideContent(string.Empty, Theme: new SlideTheme { TransparentBackground = true });
        BuildPresets();
        HeadingFontBox.SelectionChanged += (_, _) => FontChosen(HeadingFontBox, value => _countdown.HeadingFont = value);
        ClockFontBox.SelectionChanged += (_, _) => FontChosen(ClockFontBox, value => _countdown.ClockFont = value);
        HeadingFontBox.LostFocus += (_, _) => FontTyped(HeadingFontBox, value => _countdown.HeadingFont = value);
        ClockFontBox.LostFocus += (_, _) => FontTyped(ClockFontBox, value => _countdown.ClockFont = value);
        _countdown.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(CountdownViewModel.Style) or nameof(CountdownViewModel.PreviewCountdown))
                ShowStyle();
        };
        ShowStyle();
        _loading = false;

        // «Poner un video» without one chosen yet opens the list of the library.
        _countdown.ChooseEndRequested += (_, _) => Dispatcher.UIThread.Post(() => ChooseEnd_Click(ChooseEndButton, new RoutedEventArgs()));

        // «Uno de la biblioteca» without one chosen yet opens the list; the picture behind the preview follows the choice.
        _countdown.ChooseBackdropRequested += (_, _) => Dispatcher.UIThread.Post(() => ChooseBackdrop_Click(ChooseBackdropButton, new RoutedEventArgs()));
        _countdown.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(CountdownViewModel.Backdrop) or nameof(CountdownViewModel.BackdropMedia))
                ShowBackdrop();
        };
        ShowBackdrop();

        // The preview's clock ticks four times a second while it is up: it stops with the window.
        Closed += (_, _) => Preview.Countdown = null;
    }

    // ── Fondo ────────────────────────────────────────────────────

    private int _backdropVersion;

    /// <summary>«Elegir…» of the background: the backgrounds of the library by folder.</summary>
    private void ChooseBackdrop_Click(object? sender, RoutedEventArgs e) =>
        OpenMediaMenu(ChooseBackdropButton, _countdown.BackdropMenu(), _countdown.BackdropMenuClosed);

    /// <summary>The picture of the library behind the preview, when that is the choice (the corner says it otherwise).</summary>
    private async void ShowBackdrop()
    {
        var version = ++_backdropVersion;
        PreviewBackdrop.Source = null;
        if (_countdown.Backdrop != CountdownBackdrop.Library || _countdown.BackdropMedia is not { } media)
            return;

        // An image is its own picture; a video has its thumbnail.
        var path = media.Type == MediaType.Image ? media.Path : media.ThumbnailPath;
        var picture = await Task.Run(() => LoadSmall(path));
        if (version == _backdropVersion)
            PreviewBackdrop.Source = picture;
    }

    private static Bitmap? LoadSmall(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return null;

        try
        {
            using var stream = File.OpenRead(path);
            return Bitmap.DecodeToWidth(stream, 480);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    // ── Al llegar a cero ─────────────────────────────────────────

    /// <summary>«Elegir…»: the backgrounds of the library by folder; the one clicked is the one that goes up at zero.</summary>
    private void ChooseEnd_Click(object? sender, RoutedEventArgs e) =>
        OpenMediaMenu(ChooseEndButton, _countdown.EndMenu(), _countdown.EndMenuClosed);

    /// <summary>The rows as a menu under the button; <paramref name="closed"/> runs once it closes (picked or not).</summary>
    private static void OpenMediaMenu(Control anchor, IReadOnlyList<EcclesiaCast.Presentation.ViewModels.MenuRow> rows, Action closed)
    {
        var menu = MainWindow.MenuOf(rows);
        AddPictures(menu, rows);
        // A click on a row runs after Closed would otherwise be seen: look at it a moment later.
        menu.Closed += (_, _) => Dispatcher.UIThread.Post(closed);
        menu.Open(anchor);
    }

    /// <summary>
    /// The small picture before each media's name, as WPF's menu has. Those of
    /// a folder are read when its submenu opens, away from the screen's thread.
    /// </summary>
    internal static void AddPictures(ContextMenu menu, IReadOnlyList<EcclesiaCast.Presentation.ViewModels.MenuRow> rows)
    {
        var folders = menu.Items.OfType<MenuItem>().ToList();
        for (var i = 0; i < folders.Count && i < rows.Count; i++)
        {
            var pending = new List<(MediaItem Media, Image Picture)>();
            var entries = folders[i].Items.OfType<MenuItem>().ToList();
            for (var j = 0; j < entries.Count && j < (rows[i].Rows?.Count ?? 0); j++)
            {
                if (rows[i].Rows![j].Media is not { } media)
                    continue;

                var picture = new Image { Stretch = Stretch.UniformToFill };
                pending.Add((media, picture));
                var name = new TextBlock { Text = media.Name, VerticalAlignment = VerticalAlignment.Center };
                entries[j].Header = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        new Border
                        {
                            Width = 44, Height = 25, Margin = new Thickness(0, 0, 8, 0),
                            Background = Brushes.Black, ClipToBounds = true, Child = picture,
                        },
                        name,
                    },
                };
                AutomationProperties.SetName(entries[j], media.Name);
            }

            if (pending.Count == 0)
                continue;

            folders[i].SubmenuOpened += async (_, _) =>
            {
                var toLoad = pending.ToList();
                pending.Clear();
                foreach (var (media, picture) in toLoad)
                {
                    var path = media.Type == MediaType.Image ? media.Path : media.ThumbnailPath;
                    picture.Source = await Task.Run(() => LoadSmall(path));
                }
            };
        }
    }

    // ── Estilo ───────────────────────────────────────────────────

    /// <summary>One small picture per ready style; a click puts it.</summary>
    private void BuildPresets()
    {
        foreach (var preset in _countdown.Presets)
        {
            var name = FactoryNames.Name(FactoryKind.Countdown, preset.Name);
            var glow = Color.Parse(preset.GlowColor);
            var heading = new TextBlock
            {
                Text = preset.Uppercase ? Textos.Cuenta_Ventana_EmpezandoEnMayusculas : Textos.Cuenta_Ventana_EmpezandoEn,
                Foreground = Brush(preset.HeadingColor),
                FontSize = 9,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            AvaloniaFontCatalog.Current.Face(preset.HeadingFont, (int)FontWeight.Normal, false).ApplyTo(heading);
            var clock = new TextBlock
            {
                Text = "5:00",
                Foreground = Brush(preset.ClockColor),
                FontSize = 26 * preset.ClockScale,
                HorizontalAlignment = HorizontalAlignment.Center,
                Effect = new DropShadowEffect { BlurRadius = 6, OffsetX = 0, OffsetY = 0, Opacity = 0.9, Color = glow },
            };
            AvaloniaFontCatalog.Current.Face(
                preset.ClockFont, (int)(preset.ClockBold ? FontWeight.SemiBold : FontWeight.Light), false).ApplyTo(clock);
            var words = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Children = { heading, clock },
            };

            var box = new Border
            {
                Width = 120,
                Height = 62,
                Background = new SolidColorBrush(Color.FromRgb(0x2A, 0x33, 0x48)),
                Child = new Border
                {
                    Background = preset.Panel ? Brush(CountdownLook.PanelColor) : Brushes.Transparent,
                    CornerRadius = new CornerRadius(5),
                    Padding = preset.Panel ? new Thickness(8, 2, 8, 3) : new Thickness(0),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = words,
                },
            };

            var button = new Button
            {
                Theme = (ControlTheme)this.FindResource("DarkButton")!,
                Padding = new Thickness(4),
                Margin = new Thickness(0, 0, 6, 6),
                Content = new StackPanel
                {
                    Children =
                    {
                        box,
                        new TextBlock
                        {
                            Text = name,
                            Foreground = Brushes.White,
                            FontSize = 11,
                            Margin = new Thickness(0, 4, 0, 0),
                            HorizontalAlignment = HorizontalAlignment.Center,
                        },
                    },
                },
            };
            ToolTip.SetTip(button, string.Format(Textos.Cuenta_Ventana_PonerEstilo, name));
            AutomationProperties.SetName(button, name);
            button.Click += (_, _) => _countdown.UseStyle(preset);
            PresetPanel.Children.Add(button);
        }
    }

    /// <summary>The style in the boxes and the swatches, and the preview drawn again.</summary>
    private void ShowStyle()
    {
        var loading = _loading;
        _loading = true;
        HeadingFontBox.Text = _countdown.HeadingFont;
        ClockFontBox.Text = _countdown.ClockFont;
        HeadingSwatch.Background = Brush(_countdown.HeadingColor);
        ClockSwatch.Background = Brush(_countdown.ClockColor);
        Preview.Countdown = _countdown.PreviewCountdown;
        _loading = loading;
    }

    private void FontChosen(ComboBox box, Action<string> set)
    {
        if (!_loading && box.SelectedItem is string name)
            set(name);
    }

    private void FontTyped(ComboBox box, Action<string> set)
    {
        if (!_loading && !string.IsNullOrWhiteSpace(box.Text))
            set(box.Text);
    }

    private void HeadingColor_Click(object? sender, RoutedEventArgs e) => _countdown.PickHeadingColor();

    private void ClockColor_Click(object? sender, RoutedEventArgs e) => _countdown.PickClockColor();

    private static IBrush Brush(string hex) =>
        Color.TryParse(hex, out var color) ? new SolidColorBrush(color) : Brushes.White;

    /// <summary>True when the operator decided something: <see cref="CountdownViewModel.Choice"/> says what.</summary>
    public bool Accepted { get; private set; }

    private void Preset_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: string minutes })
            _countdown.UsePreset(minutes);
    }

    private void Digits_Only(object? sender, TextInputEventArgs e) =>
        e.Handled = !CountdownViewModel.IsDigits(e.Text ?? string.Empty);

    /// <summary>
    /// A typeface written and not left yet counts too: Enter presses «Proyectar»
    /// without taking the focus off the box, and WPF reads the boxes at that moment.
    /// </summary>
    private void TakeTypedFonts()
    {
        FontTyped(HeadingFontBox, value => _countdown.HeadingFont = value);
        FontTyped(ClockFontBox, value => _countdown.ClockFont = value);
    }

    private void Start_Click(object? sender, RoutedEventArgs e)
    {
        TakeTypedFonts();
        if (_countdown.Start())
            Accept();
    }

    private void Keep_Click(object? sender, RoutedEventArgs e)
    {
        TakeTypedFonts();
        _countdown.Keep();
        Accept();
    }

    private void Stop_Click(object? sender, RoutedEventArgs e)
    {
        _countdown.Stop();
        Accept();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();

    private void Accept()
    {
        Accepted = true;
        Close();
    }
}
