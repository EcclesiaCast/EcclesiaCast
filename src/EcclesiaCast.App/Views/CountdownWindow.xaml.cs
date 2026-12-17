using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.Views;

/// <summary>
/// Sets up the "we start in 5:00" screen. Two ways to say when, because both
/// come up: a stretch of minutes when the band finishes the sound check, and
/// a time on the clock when the service has a fixed start. On the right, how
/// it looks: a ready style, the typeface and colour of each line, and what
/// goes behind it.
/// </summary>
public partial class CountdownWindow : Window
{
    private readonly IReadOnlyList<(string Tab, bool TabOnTop, IReadOnlyList<(MediaItem Media, bool OnTop)> Items)> _backgrounds;
    private CountdownStyle _style;
    private MediaItem? _backdropMedia;
    private MediaItem? _endMedia;
    private bool _loading = true;

    public CountdownWindow(
        CountdownSettings settings,
        bool isRunning,
        IReadOnlyList<(string Tab, bool TabOnTop, IReadOnlyList<(MediaItem Media, bool OnTop)> Items)> backgrounds)
    {
        InitializeComponent();
        _backgrounds = backgrounds;
        _style = settings.Style.Normalized();
        _backdropMedia = settings.BackdropMedia;
        _endMedia = settings.EndMedia;

        MinutesBox.Text = settings.Minutes.ToString(CultureInfo.InvariantCulture);
        ClockBox.Text = settings.Clock;
        HeadingBox.Text = settings.Heading;
        FinishedBox.Text = settings.FinishedMessage;
        StopButton.Visibility = isRunning ? Visibility.Visible : Visibility.Collapsed;
        KeepButton.Visibility = StopButton.Visibility;

        (settings.Place switch
        {
            CountdownPlace.Both => PlaceBoth,
            CountdownPlace.Stream => PlaceStream,
            _ => PlaceScreen,
        }).IsChecked = true;

        (settings.Backdrop switch
        {
            CountdownBackdrop.Logo => BackdropLogo,
            CountdownBackdrop.Library when _backdropMedia is not null => BackdropLibrary,
            _ => BackdropCurrent,
        }).IsChecked = true;
        StreamBackdropBox.IsChecked = settings.StreamBackdrop;

        var fonts = Fonts.SystemFontFamilies.Select(f => f.Source).OrderBy(n => n).ToList();
        HeadingFontBox.ItemsSource = fonts;
        ClockFontBox.ItemsSource = fonts;
        BuildPresets();
        ShowStyle();
        ShowBackdropChoice();
        ShowEndAction(settings.EndAction);
        UpdatePlace();
        _loading = false;
        UpdatePreview();

        MinutesBox.Focus();
        MinutesBox.SelectAll();
    }

    /// <summary>The countdown to run, or null when the operator asked to stop.</summary>
    public Countdown? Result { get; private set; }

    /// <summary>What to remember for next Sunday.</summary>
    public CountdownSettings Settings { get; private set; } = CountdownSettings.Default;

    /// <summary>True when the operator pressed "stop" instead of starting one.</summary>
    public bool StopRequested { get; private set; }

    /// <summary>True for «Cambiar sin reiniciar».</summary>
    public bool KeepTime { get; private set; }

    private CountdownPlace Place =>
        PlaceBoth.IsChecked == true ? CountdownPlace.Both
        : PlaceStream.IsChecked == true ? CountdownPlace.Stream
        : CountdownPlace.Screen;

    private CountdownBackdrop Backdrop =>
        BackdropLogo.IsChecked == true ? CountdownBackdrop.Logo
        : BackdropLibrary.IsChecked == true && _backdropMedia is not null ? CountdownBackdrop.Library
        : CountdownBackdrop.Current;

    // ── Estilo ───────────────────────────────────────────────────

    /// <summary>One small preview per ready style; a click puts it.</summary>
    private void BuildPresets()
    {
        foreach (var preset in CountdownStyle.Presets)
        {
            var heading = new TextBlock
            {
                Text = preset.Uppercase ? "EMPEZAMOS EN" : "Empezamos en",
                FontFamily = new FontFamily(preset.HeadingFont),
                Foreground = Brush(preset.HeadingColor),
                FontSize = 9,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            var clock = new TextBlock
            {
                Text = "5:00",
                FontFamily = new FontFamily(preset.ClockFont),
                Foreground = Brush(preset.ClockColor),
                FontWeight = preset.ClockBold ? FontWeights.SemiBold : FontWeights.Light,
                FontSize = 26 * preset.ClockScale,
                HorizontalAlignment = HorizontalAlignment.Center,
                Effect = new DropShadowEffect { BlurRadius = 6, ShadowDepth = 0, Opacity = 0.9, Color = ColorOf(preset.GlowColor) },
            };
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            words.Children.Add(heading);
            words.Children.Add(clock);

            var box = new Border
            {
                Width = 120,
                Height = 62,
                Background = new SolidColorBrush(Color.FromRgb(0x2A, 0x33, 0x48)),
                Child = new Border
                {
                    Background = preset.Panel ? new SolidColorBrush(Color.FromArgb(0xB8, 0x0C, 0x10, 0x18)) : Brushes.Transparent,
                    CornerRadius = new CornerRadius(5),
                    Padding = preset.Panel ? new Thickness(8, 2, 8, 3) : new Thickness(0),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = words,
                },
            };

            var content = new StackPanel();
            content.Children.Add(box);
            content.Children.Add(new TextBlock
            {
                Text = preset.Name,
                Foreground = Brushes.White,
                FontSize = 11,
                Margin = new Thickness(0, 4, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center,
            });

            var button = new Button
            {
                Content = content,
                Style = (Style)FindResource("DarkButton"),
                Padding = new Thickness(4),
                Margin = new Thickness(0, 0, 6, 6),
                ToolTip = $"Poner el estilo «{preset.Name}»",
            };
            button.Click += (_, _) =>
            {
                _style = preset;
                ShowStyle();
                UpdatePreview();
            };
            PresetPanel.Children.Add(button);
        }
    }

    /// <summary>Writes the style in the boxes.</summary>
    private void ShowStyle()
    {
        var loading = _loading;
        _loading = true;
        HeadingFontBox.Text = _style.HeadingFont;
        ClockFontBox.Text = _style.ClockFont;
        HeadingSwatch.Background = Brush(_style.HeadingColor);
        ClockSwatch.Background = Brush(_style.ClockColor);
        _loading = loading;
    }

    /// <summary>The style with what is typed in the boxes.</summary>
    private CountdownStyle StyleFromBoxes() => (_style with
    {
        HeadingFont = FontName(HeadingFontBox, _style.HeadingFont),
        ClockFont = FontName(ClockFontBox, _style.ClockFont),
    }).Normalized();

    private static string FontName(ComboBox box, string fallback) =>
        box.SelectedItem as string ?? (string.IsNullOrWhiteSpace(box.Text) ? fallback : box.Text.Trim());

    private void Look_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading)
            return;

        _style = StyleFromBoxes();
        UpdatePreview();
    }

    private void HeadingColor_Click(object sender, RoutedEventArgs e)
    {
        if (ColorPickerHelper.Pick(_style.HeadingColor) is { } picked && picked != ColorPickerHelper.Transparent)
        {
            _style = StyleFromBoxes() with { HeadingColor = picked };
            ShowStyle();
            UpdatePreview();
        }
    }

    private void ClockColor_Click(object sender, RoutedEventArgs e)
    {
        if (ColorPickerHelper.Pick(_style.ClockColor) is { } picked && picked != ColorPickerHelper.Transparent)
        {
            _style = StyleFromBoxes() with { ClockColor = picked };
            ShowStyle();
            UpdatePreview();
        }
    }

    private void UpdatePreview()
    {
        if (_loading)
            return;

        var style = _style;
        var heading = HeadingBox.Text.Trim();
        PreviewHeading.Text = style.Uppercase ? heading.ToUpper(CultureInfo.CurrentCulture) : heading;
        PreviewHeading.Visibility = string.IsNullOrWhiteSpace(heading) ? Visibility.Collapsed : Visibility.Visible;
        PreviewHeading.FontFamily = new FontFamily(style.HeadingFont);
        PreviewHeading.Foreground = Brush(style.HeadingColor);
        PreviewClock.FontFamily = new FontFamily(style.ClockFont);
        PreviewClock.Foreground = Brush(style.ClockColor);
        PreviewClock.FontWeight = style.ClockBold ? FontWeights.SemiBold : FontWeights.Light;
        PreviewClock.FontSize = 260 * style.ClockScale;
        if (PreviewHeading.Effect is DropShadowEffect headingGlow)
            headingGlow.Color = ColorOf(style.GlowColor);
        if (PreviewClock.Effect is DropShadowEffect clockGlow)
            clockGlow.Color = ColorOf(style.GlowColor);
        PreviewPanel.Background = style.Panel
            ? new SolidColorBrush(Color.FromArgb(0xB8, 0x0C, 0x10, 0x18))
            : Brushes.Transparent;
        PreviewPanel.Padding = style.Panel ? new Thickness(90, 50, 90, 60) : new Thickness(0);
    }

    // ── Fondo ────────────────────────────────────────────────────

    private void Backdrop_Changed(object sender, RoutedEventArgs e)
    {
        // «Uno de la biblioteca» with none chosen yet opens the list.
        if (!_loading && BackdropLibrary.IsChecked == true && _backdropMedia is null)
            ChooseBackdrop_Click(ChooseBackdropButton, e);

        ShowBackdropChoice();
    }

    /// <summary>The name of the chosen picture or video, and the preview behind the countdown.</summary>
    private async void ShowBackdropChoice()
    {
        BackdropLibraryText.Text = _backdropMedia is null
            ? "Uno de la biblioteca"
            : $"De la biblioteca: {_backdropMedia.Name}";

        PreviewBackdrop.Source = null;
        PreviewBackdropNote.Text = Backdrop switch
        {
            CountdownBackdrop.Logo => "Fondo: el logo",
            CountdownBackdrop.Library => string.Empty,
            _ => "Fondo: el que esté puesto",
        };

        if (Backdrop == CountdownBackdrop.Library && _backdropMedia is { } media)
        {
            var picture = await Task.Run(() => MediaThumbnails.LoadSmall(media));
            if (Backdrop == CountdownBackdrop.Library && ReferenceEquals(media, _backdropMedia))
                PreviewBackdrop.Source = picture;
        }
    }

    /// <summary>«Elegir…»: the backgrounds of the library by folder, with their pictures, like the songs' «Fondo».</summary>
    private void ChooseBackdrop_Click(object sender, RoutedEventArgs e) =>
        ShowMediaMenu(
            ChooseBackdropButton,
            _ => true,
            media =>
            {
                _backdropMedia = media;
                BackdropLibrary.IsChecked = true;
                ShowBackdropChoice();
            },
            () =>
            {
                // Closed without choosing: «Uno de la biblioteca» without one goes back to the background on screen.
                if (_backdropMedia is null && BackdropLibrary.IsChecked == true)
                    BackdropCurrent.IsChecked = true;
            });

    /// <summary>The library by folder, with pictures; only the media that pass <paramref name="accepts"/>.</summary>
    private void ShowMediaMenu(Button anchor, Func<MediaItem, bool> accepts, Action<MediaItem> picked, Action closedWithoutChoice)
    {
        var menu = new ContextMenu
        {
            PlacementTarget = anchor,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom,
        };
        var chose = false;

        foreach (var (tab, _, allItems) in _backgrounds)
        {
            var items = allItems.Where(i => accepts(i.Media)).ToList();
            if (items.Count == 0)
                continue;

            var tabItem = new MenuItem { Header = string.IsNullOrWhiteSpace(tab) ? "(sin carpeta)" : tab.Replace("_", "__") };
            var pending = new List<(MediaItem Media, Image Picture)>();
            foreach (var (media, _) in items.Take(60))
            {
                var picture = new Image { Stretch = Stretch.UniformToFill };
                pending.Add((media, picture));

                var row = new StackPanel { Orientation = Orientation.Horizontal };
                row.Children.Add(MainWindow.ChoiceThumbnail(picture, media.Type == MediaType.Video));
                row.Children.Add(new TextBlock { Text = media.Name, VerticalAlignment = VerticalAlignment.Center });

                var item = new MenuItem { Header = row };
                System.Windows.Automation.AutomationProperties.SetName(item, media.Name);
                item.Click += (_, _) =>
                {
                    chose = true;
                    picked(media);
                };
                tabItem.Items.Add(item);
            }

            tabItem.SubmenuOpened += async (_, _) =>
            {
                var toLoad = pending.ToList();
                pending.Clear();
                foreach (var (media, picture) in toLoad)
                    picture.Source = await Task.Run(() => MediaThumbnails.LoadSmall(media));
            };

            menu.Items.Add(tabItem);
        }

        if (menu.Items.Count == 0)
            menu.Items.Add(new MenuItem { Header = "No hay nada de este tipo en la biblioteca todavía", IsEnabled = false });

        // Click handlers run after Closed would otherwise be seen, so look at it a moment later.
        menu.Closed += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            if (!chose)
                closedWithoutChoice();
        });
        menu.IsOpen = true;
    }

    // ── Al llegar a cero ─────────────────────────────────────────

    private sealed record EndChoice(CountdownEndAction Action, string Text);

    private static readonly EndChoice[] EndChoices =
        [.. Enum.GetValues<CountdownEndAction>().Select(a => new EndChoice(a, CountdownEnd.Name(a)))];

    private void ShowEndAction(CountdownEndAction action)
    {
        var loading = _loading;
        _loading = true;
        EndActionBox.ItemsSource ??= EndChoices;
        EndActionBox.SelectedItem = EndChoices.First(c => c.Action == action);
        _loading = loading;
        UpdateEndMedia();
    }

    private CountdownEndAction EndAction =>
        (EndActionBox.SelectedItem as EndChoice)?.Action ?? CountdownEndAction.Nothing;

    private void UpdateEndMedia()
    {
        var needs = EndAction.NeedsMedia();
        ChooseEndButton.Visibility = needs ? Visibility.Visible : Visibility.Collapsed;
        EndMediaText.Visibility = Visibility.Visible;
        EndMediaText.Text = EndAction switch
        {
            CountdownEndAction.Nothing => "Queda el mensaje de cierre en la pantalla hasta que detengas la cuenta.",
            CountdownEndAction.Logo => "La cuenta se detiene y sale el logo.",
            CountdownEndAction.Black => "La cuenta se detiene y la pantalla queda en negro.",
            _ when _endMedia is null => "Todavía no elegiste cuál: apretá «Elegir…». Sin eso no pasa nada al llegar a cero.",
            CountdownEndAction.Background => $"La cuenta se detiene y se pone de fondo «{_endMedia.Name}».",
            _ => $"La cuenta se detiene y sale «{_endMedia.Name}» a pantalla completa.",
        };
    }

    private void EndAction_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || EndActionBox.SelectedItem is not EndChoice choice)
            return;

        // A picture chosen for the background does not do as a video.
        if (choice.Action == CountdownEndAction.Video && _endMedia is { Type: not MediaType.Video })
            _endMedia = null;

        UpdateEndMedia();
        // «Poner un video» without one chosen yet opens the list, like the library background does.
        if (choice.Action.NeedsMedia() && _endMedia is null)
            ChooseEnd_Click(ChooseEndButton, e);
    }

    private void ChooseEnd_Click(object sender, RoutedEventArgs e)
    {
        var action = EndAction;
        ShowMediaMenu(
            ChooseEndButton,
            media => action switch
            {
                CountdownEndAction.Video => media.Type == MediaType.Video,
                _ => media.Type is MediaType.Image or MediaType.Video,
            },
            media =>
            {
                _endMedia = media;
                UpdateEndMedia();
            },
            UpdateEndMedia);
    }

    // ── Lugar ────────────────────────────────────────────────────

    private void Place_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loading)
            UpdatePlace();
    }

    /// <summary>The box of the stream's background only means something when it goes to the stream.</summary>
    private void UpdatePlace() => StreamBackdropBox.IsEnabled = Place != CountdownPlace.Screen;

    // ── Tiempo ───────────────────────────────────────────────────

    private void Preset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string minutes })
        {
            MinutesBox.Text = minutes;
            ByMinutes.IsChecked = true;
        }
    }

    private void Clock_GotFocus(object sender, RoutedEventArgs e) => ByClock.IsChecked = true;

    private void Digits_Only(object sender, TextCompositionEventArgs e) =>
        e.Handled = !e.Text.All(char.IsDigit);

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        var heading = HeadingBox.Text.Trim();
        var finished = FinishedBox.Text.Trim();
        var now = DateTimeOffset.Now;

        if (ByClock.IsChecked == true)
        {
            if (!TimeOnly.TryParse(ClockBox.Text.Trim(), CultureInfo.CurrentCulture, out var clock))
            {
                Fail("Escribí la hora como 10:30 o 19:00.");
                return;
            }

            Result = Countdown.UntilClock(clock, now, heading, finished);
        }
        else
        {
            if (!int.TryParse(MinutesBox.Text.Trim(), out var minutes) || minutes <= 0)
            {
                Fail("Poné cuántos minutos faltan, por ejemplo 5.");
                return;
            }

            Result = Countdown.ForMinutes(minutes, now, heading, finished);
        }

        Finish(heading, finished);
    }

    private void Keep_Click(object sender, RoutedEventArgs e)
    {
        var heading = HeadingBox.Text.Trim();
        var finished = FinishedBox.Text.Trim();

        // Only the texts travel: the one that runs keeps its time.
        Result = new Countdown(DateTimeOffset.Now, heading, finished);
        KeepTime = true;
        Finish(heading, finished);
    }

    private void Finish(string heading, string finished)
    {
        _style = StyleFromBoxes();
        Result = Result! with { Style = _style, OnScreen = Place.OnScreen() };

        Settings = new CountdownSettings(
            int.TryParse(MinutesBox.Text.Trim(), out var saved) && saved > 0 ? saved : 5,
            ClockBox.Text.Trim(),
            heading,
            finished)
        {
            Place = Place,
            Backdrop = Backdrop,
            BackdropMedia = _backdropMedia,
            StreamBackdrop = StreamBackdropBox.IsChecked == true,
            Style = _style,
            EndAction = EndAction,
            EndMedia = _endMedia,
        };

        DialogResult = true;
    }

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        StopRequested = true;
        DialogResult = true;
    }

    private void Fail(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }

    private static Color ColorOf(string hex)
    {
        try { return (Color)ColorConverter.ConvertFromString(hex); }
        catch (FormatException) { return Colors.White; }
    }

    private static SolidColorBrush Brush(string hex) => new(ColorOf(hex));
}
