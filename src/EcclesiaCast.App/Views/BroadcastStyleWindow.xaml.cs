using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EcclesiaCast.App.Remote;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Remote;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Serilog;

namespace EcclesiaCast.App.Views;

/// <summary>
/// «Transmisión → Estilos de la transmisión…»: the design of each of the three
/// layers of the stream, with a preview that is the very page OBS loads, drawn
/// over a made-up camera. Nothing is saved until «Guardar».
/// </summary>
public partial class BroadcastStyleWindow : Window
{
    private const string FileHost = "fondo.ecclesiacast.local";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>A stage-like backdrop (violet and dark blue with lights) so the plates can be judged against something.</summary>
    private const string FakeCamera =
        "document.documentElement.style.background = "
        + "'radial-gradient(40% 50% at 18% 30%, rgba(255,190,90,.55), transparent 70%),"
        + "radial-gradient(35% 45% at 82% 22%, rgba(120,170,255,.5), transparent 70%),"
        + "radial-gradient(60% 40% at 50% 105%, rgba(255,255,255,.14), transparent 70%),"
        + "linear-gradient(135deg, #3a1c6b 0%, #1a1747 45%, #0c1230 100%)';";

    private readonly ISettingsStore _settings;
    /// <summary>What was saved when the window opened. The stream shows the draft while editing, and goes back to this on Cancelar.</summary>
    private readonly BroadcastStyles _saved = BroadcastStyleSettings.Current;
    private BroadcastStyles _draft = BroadcastStyleSettings.Current;
    private readonly BroadcastTransitions _savedTransitions = BroadcastTransitionSettings.Current;
    private BroadcastTransitions _transitions = BroadcastTransitionSettings.Current;
    private OutputChannel _channel = OutputChannel.Bible;

    /// <summary>The movements the lists offer, in their order.</summary>
    private static readonly (BroadcastTextEffect Effect, string Name)[] Effects =
    [
        (BroadcastTextEffect.Fade, "Fundido"),
        (BroadcastTextEffect.Rise, "Subir"),
        (BroadcastTextEffect.Slide, "Deslizar"),
        (BroadcastTextEffect.Zoom, "Acercar"),
        (BroadcastTextEffect.Cut, "Corte (sin movimiento)"),
    ];

    /// <summary>Counts the runs of «Ver cómo queda», so a new one stops the one before.</summary>
    private int _demo;

    /// <summary>True while the controls are being filled from a style, so filling does not count as editing.</summary>
    private bool _loading = true;
    private bool _ready;

    private WebView2? _web;
    private bool _pageLoaded;
    private string? _mappedFolder;

    public BroadcastStyleWindow(ISettingsStore settings)
    {
        InitializeComponent();
        _settings = settings;

        FontCombo.ItemsSource = System.Windows.Media.Fonts.SystemFontFamilies
            .Select(f => f.Source)
            .OrderBy(name => name)
            .ToList();

        foreach (var preset in BroadcastPresets.All)
        {
            var button = new RadioButton
            {
                Content = preset.Name,
                ToolTip = preset.Description,
                Tag = preset,
                GroupName = "Preset",
                Style = (Style)FindResource("Choice"),
            };
            // Click, not Checked: clicking the look already chosen puts it back after a touch-up.
            button.Click += Preset_Click;
            PresetPanel.Children.Add(button);
        }

        foreach (var list in new[] { EnterEffect, ChangeEffect, ExitEffect })
        {
            foreach (var (effect, name) in Effects)
                list.Items.Add(new ComboBoxItem { Content = name, Tag = effect });
        }

        foreach (var preset in BroadcastTransitionPresets.All)
        {
            var button = new RadioButton
            {
                Content = preset.Name,
                ToolTip = preset.Description,
                Tag = preset,
                GroupName = "TransitionPreset",
                Style = (Style)FindResource("Choice"),
            };
            button.Click += TransitionPreset_Click;
            TransitionPresetPanel.Children.Add(button);
        }

        Loaded += async (_, _) => await StartPreviewAsync();
        Closed += (_, _) =>
        {
            _demo++;
            _web?.Dispose();
            // Closed without saving: the stream goes back to what was saved.
            if (DialogResult != true)
                BroadcastStyleSettings.Preview(_saved);
        };

        Fill();
        FillTransitions();
        _ready = true;
    }

    private BroadcastStyle Current => _draft.For(_channel);

    // ── Controls ↔ style ─────────────────────────────────────────

    /// <summary>Shows the style of the open layer in the controls.</summary>
    private void Fill()
    {
        var s = Current;
        _loading = true;

        FollowCheck.IsChecked = s.FollowProjector;
        Pick(s.Position.ToString(), PosTop, PosCenter, PosBottom);
        Pick(s.Plate.ToString(), PlNone, PlTab, PlGlass, PlSolid, PlGradient, PlHalo, PlFillet, PlLine);
        EdgeGradientCheck.IsChecked = s.EdgeGradient;
        EdgeGradientSlider.Value = s.EdgeGradientIntensity;
        Pick(s.Background.ToString(), BgNone, BgColor, BgFile);

        if (!FontCombo.Items.Contains(s.FontFamily))
            ((List<string>)FontCombo.ItemsSource).Insert(0, s.FontFamily);
        FontCombo.Items.Refresh();
        FontCombo.SelectedItem = s.FontFamily;

        SizeSlider.Value = s.FontSize;
        BoldCheck.IsChecked = s.Bold;
        UpperCheck.IsChecked = s.Uppercase;
        OpacitySlider.Value = s.PlateOpacity;
        WidthSlider.Value = s.WidthPercent;
        MarginSlider.Value = s.MarginPercent;
        Pick(s.BoxHorizontalAlign.ToString(), BoxLeft, BoxCenter, BoxRight);
        Pick(s.TextAlign.ToString(), TextLeft, TextCenter, TextRight, TextJustify);
        LabelCheck.IsChecked = s.ShowLabel;
        LabelSizeSlider.Value = s.LabelSize;
        Pick(s.LabelAlign.ToString(), LabLeft, LabCenter, LabRight);
        Pick(s.LabelBelow ? "Below" : "Above", LabAbove, LabBelow);

        Pick(s.Box.ToString(), BoxAuto, BoxNone, BoxColor, BoxGradient);
        BoxAngleSlider.Value = s.BoxAngle;
        BoxBorderSlider.Value = s.BoxBorderWidth;
        BoxRadiusSlider.Value = s.BoxRadius;
        BoxPaddingSlider.Value = s.BoxPadding;
        BoxBlurSlider.Value = s.BoxBlur;

        // A layer that already has its own box opens the extra settings.
        if (s.Box != BroadcastBox.Auto)
            SetBoxPanel(true);

        _loading = false;
        Refresh();
    }

    private static void Pick(string tag, params RadioButton[] group)
    {
        foreach (var button in group)
            button.IsChecked = (string)button.Tag == tag;
    }

    private static T Chosen<T>(T fallback, params RadioButton[] group) where T : struct, Enum
    {
        var button = group.FirstOrDefault(b => b.IsChecked == true);
        return button is not null && Enum.TryParse<T>((string)button.Tag, out var value) ? value : fallback;
    }

    /// <summary>The style the controls describe, built over the open one (colours and the file are kept by their own buttons).</summary>
    private BroadcastStyle Read() => Current with
    {
        FollowProjector = FollowCheck.IsChecked == true,
        Position = Chosen(Current.Position, PosTop, PosCenter, PosBottom),
        Plate = Chosen(Current.Plate, PlNone, PlTab, PlGlass, PlSolid, PlGradient, PlHalo, PlFillet, PlLine),
        EdgeGradient = EdgeGradientCheck.IsChecked == true,
        EdgeGradientIntensity = (int)EdgeGradientSlider.Value,
        Background = Chosen(Current.Background, BgNone, BgColor, BgFile),
        FontFamily = FontCombo.SelectedItem as string ?? Current.FontFamily,
        FontSize = SizeSlider.Value,
        Bold = BoldCheck.IsChecked == true,
        Uppercase = UpperCheck.IsChecked == true,
        PlateOpacity = (int)OpacitySlider.Value,
        WidthPercent = (int)WidthSlider.Value,
        MarginPercent = (int)MarginSlider.Value,
        BoxHorizontalAlign = Chosen(Current.BoxHorizontalAlign, BoxLeft, BoxCenter, BoxRight),
        TextAlign = Chosen(Current.TextAlign, TextLeft, TextCenter, TextRight, TextJustify),
        ShowLabel = LabelCheck.IsChecked == true,
        LabelSize = (int)LabelSizeSlider.Value,
        LabelAlign = Chosen(Current.LabelAlign, LabLeft, LabCenter, LabRight),
        LabelBelow = LabBelow.IsChecked == true,
        Box = Chosen(Current.Box, BoxAuto, BoxNone, BoxColor, BoxGradient),
        BoxAngle = (int)BoxAngleSlider.Value,
        BoxBorderWidth = (int)BoxBorderSlider.Value,
        BoxRadius = (int)BoxRadiusSlider.Value,
        BoxPadding = (int)BoxPaddingSlider.Value,
        BoxBlur = (int)BoxBlurSlider.Value,
    };

    private void BoxToggle_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e) =>
        SetBoxPanel(BoxPanel.Visibility != Visibility.Visible);

    private void SetBoxPanel(bool open)
    {
        BoxPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        BoxToggle.Text = (open ? "▾" : "▸") + "  Configuración extra del recuadro";
    }

    private void Control_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading)
            return;

        _draft = _draft.With(_channel, Read().Clamp());

        // Choosing «Imagen o video…» with no file yet asks for one right away;
        // if none is picked the background goes back to transparent.
        if (ReferenceEquals(sender, BgFile) && string.IsNullOrEmpty(Current.BackgroundFile) && !AskForFile())
        {
            _draft = _draft.With(_channel, Current with { Background = BroadcastBackground.None });
            _loading = true;
            Pick("None", BgNone, BgColor, BgFile);
            _loading = false;
        }

        Refresh();
    }

    private void Slider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e) => Control_Changed(sender, e);

    private void Layer_Checked(object sender, RoutedEventArgs e)
    {
        // The first tab is checked while the window is still being built.
        if (!_ready || sender is not RadioButton { Tag: string name } || !Enum.TryParse<OutputChannel>(name, out var channel))
            return;

        _channel = channel;
        Fill();
        FillTransitions();
    }

    /// <summary>«Formato» or «Transiciones», under the three layers.</summary>
    private void Part_Checked(object sender, RoutedEventArgs e)
    {
        if (FormatPart is null || TransitionsPart is null)
            return;

        var transitions = PartTransitions.IsChecked == true;
        FormatPart.Visibility = transitions ? Visibility.Collapsed : Visibility.Visible;
        TransitionsPart.Visibility = transitions ? Visibility.Visible : Visibility.Collapsed;
    }

    // ── Transiciones ─────────────────────────────────────────────

    private BroadcastLayerTransitions CurrentMoves => _transitions.For(_channel);

    /// <summary>Shows the transitions of the open layer in the controls.</summary>
    private void FillTransitions()
    {
        var moves = CurrentMoves;
        _loading = true;
        PickEffect(EnterEffect, moves.Enter.Effect);
        PickEffect(ChangeEffect, moves.Change.Effect);
        PickEffect(ExitEffect, moves.Exit.Effect);
        EnterSeconds.SetSilently(moves.Enter.Seconds);
        ChangeSeconds.SetSilently(moves.Change.Seconds);
        ExitSeconds.SetSilently(moves.Exit.Seconds);
        MediaSeconds.SetSilently(_transitions.MediaSeconds);
        OverlaySeconds.SetSilently(_transitions.OverlaySeconds);
        _loading = false;

        AnnouncementsTimes.Visibility = _channel == OutputChannel.Announcements ? Visibility.Visible : Visibility.Collapsed;
        TransitionsHint.Text = _channel switch
        {
            OutputChannel.Bible => "En la dirección con todo, de una canción a un versículo es la salida de la canción y la entrada de la Biblia.",
            OutputChannel.Songs => "En la dirección con todo, de un versículo a una canción es la salida de la Biblia y la entrada de la canción. Los sermones usan estas mismas transiciones.",
            OutputChannel.Sermons => "Los sermones se mueven igual que las canciones: cambiarlas acá las cambia también allá.",
            _ => "Valen para el texto rápido y para lo que no es Biblia ni canción.",
        };
        RefreshTransitions();
    }

    private static void PickEffect(ComboBox list, BroadcastTextEffect effect) =>
        list.SelectedItem = list.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (BroadcastTextEffect)i.Tag == effect)
                            ?? list.Items[0];

    private static BroadcastTextEffect EffectOf(ComboBox list) =>
        list.SelectedItem is ComboBoxItem { Tag: BroadcastTextEffect effect } ? effect : BroadcastTextEffect.Fade;

    private void Transition_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || !_ready)
            return;

        var moves = new BroadcastLayerTransitions(
            new(EffectOf(EnterEffect), EnterSeconds.Value),
            new(EffectOf(ChangeEffect), ChangeSeconds.Value),
            new(EffectOf(ExitEffect), ExitSeconds.Value));
        _transitions = _transitions.With(_channel, moves) with
        {
            MediaSeconds = MediaSeconds.Value,
            OverlaySeconds = OverlaySeconds.Value,
        };
        _transitions = _transitions.Clamp();
        RefreshTransitions();
    }

    /// <summary>Marks the ready-made set the layer wears, and leaves the times of a cut out of the way.</summary>
    private void RefreshTransitions()
    {
        var moves = CurrentMoves;
        foreach (var button in TransitionPresetPanel.Children.OfType<RadioButton>())
            button.IsChecked = button.Tag is BroadcastTransitionPreset preset && preset.Matches(moves);

        EnterSeconds.IsEnabled = moves.Enter.Effect != BroadcastTextEffect.Cut;
        ChangeSeconds.IsEnabled = moves.Change.Effect != BroadcastTextEffect.Cut;
        ExitSeconds.IsEnabled = moves.Exit.Effect != BroadcastTextEffect.Cut;
    }

    private void TransitionPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: BroadcastTransitionPreset preset })
            return;

        _transitions = _transitions.With(_channel, preset.Moves).Clamp();
        FillTransitions();
        _ = PlayTransitionsAsync();
    }

    private void PlayTransitions_Click(object sender, RoutedEventArgs e) => _ = PlayTransitionsAsync();

    /// <summary>
    /// «Ver cómo queda»: on the preview, the words go, come in, change to the
    /// next text and go again, with the transitions of the open layer; then
    /// the first text comes back and stays.
    /// </summary>
    private async Task PlayTransitionsAsync()
    {
        var run = ++_demo;
        var moves = CurrentMoves;
        int Ms(BroadcastMove move) => move.IsCutMove() ? 0 : (int)(move.Seconds * 1000);

        var (main, label) = Sample();
        var (next, nextLabel) = NextSample();
        var steps = new (string Main, string Label, int Wait)[]
        {
            (string.Empty, string.Empty, Ms(moves.Exit) + 500),
            (main, label, Ms(moves.Enter) + 1300),
            (next, nextLabel, Ms(moves.Change) + 1300),
            (string.Empty, string.Empty, Ms(moves.Exit) + 600),
            (main, label, 0),
        };

        foreach (var (text, tag, wait) in steps)
        {
            if (run != _demo)
                return;

            PushPreview(text, tag);
            if (wait > 0)
                await Task.Delay(wait);
        }
    }

    /// <summary>Updates what depends on the style (readouts, which rows show) and redraws the preview.</summary>
    private void Refresh()
    {
        var s = Current;
        SizeText.Text = ((int)s.FontSize).ToString();
        OpacityText.Text = s.PlateOpacity + " %";
        EdgeGradientText.Text = s.EdgeGradientIntensity + " %";
        EdgeGradientSlider.IsEnabled = s.EdgeGradient;
        WidthText.Text = s.WidthPercent + " %";
        MarginText.Text = s.MarginPercent + " %";
        LabelSizeText.Text = s.LabelSize + " %";
        BoxAngleText.Text = s.BoxAngle + "°";
        BoxBorderText.Text = s.BoxBorderWidth.ToString();
        BoxRadiusText.Text = s.BoxRadius.ToString();
        BoxPaddingText.Text = s.BoxPadding + " %";
        BoxBlurText.Text = s.BoxBlur.ToString();
        BoxOptions.Visibility = s.Box == BroadcastBox.Auto ? Visibility.Collapsed : Visibility.Visible;
        BoxAngleRow.Visibility = s.Box == BroadcastBox.Gradient ? Visibility.Visible : Visibility.Collapsed;
        BoxBorderColorRow.Visibility = s.BoxBorderWidth > 0 ? Visibility.Visible : Visibility.Collapsed;
        SetSwatch(BoxBorderColorButton, s.BoxBorderColor);

        Controls.IsEnabled = !s.FollowProjector;
        Controls.Opacity = s.FollowProjector ? 0.4 : 1;
        BgColorRow.Visibility = s.Background == BroadcastBackground.Color ? Visibility.Visible : Visibility.Collapsed;
        BgFileRow.Visibility = s.Background == BroadcastBackground.File ? Visibility.Visible : Visibility.Collapsed;
        BgFileName.Text = string.IsNullOrEmpty(s.BackgroundFile) ? "Ninguno" : Path.GetFileName(s.BackgroundFile);

        SetSwatch(TextColorButton, s.TextColor);
        SetSwatch(AccentButton, s.AccentColor);
        SetSwatch(PlateButton, s.PlateColor);
        SetSwatch(BgColorButton, s.BackgroundColor);

        // The look the layer wears is marked; none is once it has been touched up.
        foreach (var button in PresetPanel.Children.OfType<RadioButton>())
            button.IsChecked = button.Tag is BroadcastPreset preset && preset.Matches(s);

        // Only the preview of this window changes: the stream keeps the saved
        // design until Guardar (15/11: editing during a service changed it live).
        PushPreview();
    }

    private static void SetSwatch(Button button, string hex)
    {
        Brush brush;
        try
        {
            brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }
        catch (FormatException)
        {
            brush = Brushes.Transparent;
        }

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(new Border
        {
            Width = 18, Height = 18, CornerRadius = new CornerRadius(3), Background = brush,
            BorderBrush = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)), BorderThickness = new Thickness(1),
        });
        row.Children.Add(new TextBlock { Text = hex, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        button.Content = row;
    }

    private void PickColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string which })
            return;

        var s = Current;
        var current = which switch
        {
            "Text" => s.TextColor,
            "Accent" => s.AccentColor,
            "Plate" => s.PlateColor,
            "BoxBorder" => s.BoxBorderColor,
            _ => s.BackgroundColor,
        };

        var picked = ColorPickerHelper.Pick(current);
        if (picked is null)
            return;

        _draft = _draft.With(_channel, (which switch
        {
            "Text" => s with { TextColor = picked },
            "Accent" => s with { AccentColor = picked },
            "Plate" => s with { PlateColor = picked },
            "BoxBorder" => s with { BoxBorderColor = picked },
            _ => s with { BackgroundColor = picked },
        }).Clamp());
        Refresh();
    }

    private void PickFile_Click(object sender, RoutedEventArgs e)
    {
        if (AskForFile())
            Refresh();
    }

    /// <summary>Lets the operator choose the picture or video; true when one was chosen.</summary>
    private bool AskForFile()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Fondo de la transmisión",
            Filter = "Imágenes y videos|*.jpg;*.jpeg;*.png;*.gif;*.webp;*.bmp;*.mp4;*.m4v;*.webm;*.mov",
        };
        if (dialog.ShowDialog(this) != true)
            return false;

        _draft = _draft.With(_channel, Current with { BackgroundFile = dialog.FileName, Background = BroadcastBackground.File });
        return true;
    }

    private void Preset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: BroadcastPreset preset })
            return;

        _draft = _draft.With(_channel, preset.ApplyTo(Current));
        Fill();
    }

    private void Defaults_Click(object sender, RoutedEventArgs e)
    {
        if (PartTransitions.IsChecked == true)
        {
            // The movements of this layer; on Anuncios, also the fades of the rest.
            _transitions = _transitions.With(_channel, BroadcastLayerTransitions.Default);
            if (_channel == OutputChannel.Announcements)
                _transitions = _transitions with { MediaSeconds = 0, OverlaySeconds = 0 };
            FillTransitions();
            return;
        }

        _draft = _draft.With(_channel, BroadcastStyle.Default(_channel));
        Fill();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        foreach (var channel in BroadcastStyles.Layers)
        {
            // The stream already shows the draft, so it is compared with what was saved.
            if (_draft.For(channel) != _saved.For(channel))
                BroadcastStyleSettings.Set(channel, _draft.For(channel), _settings);
        }

        if (_transitions.Clamp() != _savedTransitions.Clamp())
            BroadcastTransitionSettings.Set(_transitions, _settings);

        DialogResult = true;
    }

    // ── Preview ──────────────────────────────────────────────────

    private async Task StartPreviewAsync()
    {
        try
        {
            _web = new WebView2 { DefaultBackgroundColor = System.Drawing.Color.Black };
            PreviewSlot.Content = _web;
            FitPreview();

            await _web.EnsureCoreWebView2Async(await WebViewProfile.GetEnvironmentAsync());
            var core = _web.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.NavigationCompleted += async (_, _) =>
            {
                // The page does not ask any server in here: it is drawn by calling paint().
                await core.ExecuteScriptAsync(FakeCamera);
                _pageLoaded = true;
                PreviewMessage.Visibility = Visibility.Collapsed;
                PushPreview();
            };
            core.NavigateToString(OutputPage.Html);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo mostrar la vista previa de los estilos de la transmisión");
            _web = null;
            PreviewSlot.Content = null;
            PreviewMessage.Text = "No se pudo mostrar la vista previa";
            PreviewMessage.Visibility = Visibility.Visible;
        }
    }

    private void PreviewHost_SizeChanged(object sender, SizeChangedEventArgs e) => FitPreview();

    /// <summary>Keeps the preview 16:9 inside the space it has, like the screen of the stream.</summary>
    private void FitPreview()
    {
        if (_web is null)
            return;

        var width = Math.Max(160, PreviewHost.ActualWidth - 4);
        var height = Math.Max(90, PreviewHost.ActualHeight - 4);
        if (width / height > 16d / 9d)
            width = height * 16d / 9d;
        else
            height = width * 9d / 16d;

        _web.Width = width;
        _web.Height = height;
    }

    private (string Main, string Label) Sample() => _channel switch
    {
        OutputChannel.Songs => ("Santo, santo, santo, Señor omnipotente", "CORO"),
        OutputChannel.Sermons => ("La gracia que nos alcanza\nNo depende de lo que hacemos, sino de lo que Él hizo.", "PUNTO 1"),
        OutputChannel.Announcements => ("Reunión de jóvenes · Sábado 19 h", string.Empty),
        _ => ("Porque de tal manera amó Dios al mundo, que ha dado á su Hijo unigénito, para que todo aquel que en él cree, no se pierda, mas tenga vida eterna.",
            "JUAN 3:16 · RV1909"),
    };

    /// <summary>The text that follows the sample, to show the change.</summary>
    private (string Main, string Label) NextSample() => _channel switch
    {
        OutputChannel.Songs => ("Digno es el Cordero que fue inmolado", "ESTROFA"),
        OutputChannel.Sermons => ("Una fe que se ve\nLa fe sin obras está muerta.", "PUNTO 2"),
        OutputChannel.Announcements => ("Santa Cena · Domingo 10 h", string.Empty),
        _ => ("Porque no envió Dios á su Hijo al mundo, para que condene al mundo, mas para que el mundo sea salvo por él.",
            "JUAN 3:17 · RV1909"),
    };

    /// <summary>
    /// Draws the open style on the preview with the sample text of its layer
    /// (or <paramref name="main"/>; empty takes the words away), and the
    /// transitions being edited, as the server would send them.
    /// </summary>
    private void PushPreview(string? main = null, string? label = null)
    {
        if (_web?.CoreWebView2 is not { } core || !_pageLoaded)
            return;

        try
        {
            var style = Current.Clamp();
            if (main is null)
                (main, label) = Sample();

            var transitions = _transitions.Clamp();
            var output = new JsonObject
            {
                ["transitions"] = transitions == BroadcastTransitions.Default ? null : JsonSerializer.SerializeToNode(transitions, Json),
                ["layer"] = _channel switch
                {
                    OutputChannel.Bible => "bible",
                    OutputChannel.Songs or OutputChannel.Sermons => "songs",
                    _ => "announcements",
                },
                ["showText"] = main.Length > 0,
                ["mainText"] = main,
                ["secondaryText"] = string.Empty,
                ["caption"] = string.Empty,
                ["label"] = label ?? string.Empty,
                ["blank"] = false,
                ["mainMarks"] = new JsonArray(),
                ["secondaryMarks"] = new JsonArray(),
                // What the projector would give when the layer follows it.
                ["fontFamily"] = "Segoe UI",
                ["fontSize"] = 54,
                ["bold"] = true,
                ["italic"] = false,
                ["color"] = "#FFFFFF",
                ["outlineColor"] = "#000000",
                ["outlineWidth"] = 2,
                ["alignH"] = "center",
                ["alignV"] = "bottom",
            };

            if (!style.FollowProjector)
            {
                var node = JsonSerializer.SerializeToNode(style, Json)!.AsObject();
                node["backgroundFile"] = Path.GetFileName(style.BackgroundFile);
                node["backgroundUrl"] = PreviewFileUrl(core, style);
                output["style"] = node;
            }

            _ = core.ExecuteScriptAsync("paint(" + output.ToJsonString(Json) + ");");
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo actualizar la vista previa de los estilos");
        }
    }

    /// <summary>
    /// The preview has no server to fetch the background from, so the folder of
    /// the file is mapped to a made-up address the page can load it from.
    /// </summary>
    private string? PreviewFileUrl(CoreWebView2 core, BroadcastStyle style)
    {
        if (style.Background != BroadcastBackground.File || !File.Exists(style.BackgroundFile))
            return null;

        var folder = Path.GetDirectoryName(style.BackgroundFile)!;
        if (!string.Equals(folder, _mappedFolder, StringComparison.OrdinalIgnoreCase))
        {
            core.SetVirtualHostNameToFolderMapping(FileHost, folder, CoreWebView2HostResourceAccessKind.Allow);
            _mappedFolder = folder;
        }

        return $"https://{FileHost}/{Uri.EscapeDataString(Path.GetFileName(style.BackgroundFile))}";
    }
}
