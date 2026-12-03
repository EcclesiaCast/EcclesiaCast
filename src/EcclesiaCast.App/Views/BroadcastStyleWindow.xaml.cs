using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.ViewModels;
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

    /// <summary>A stage-like backdrop (violet and dark blue with lights) so the plates can be judged against something.</summary>
    private const string FakeCamera =
        "document.documentElement.style.background = "
        + "'radial-gradient(40% 50% at 18% 30%, rgba(255,190,90,.55), transparent 70%),"
        + "radial-gradient(35% 45% at 82% 22%, rgba(120,170,255,.5), transparent 70%),"
        + "radial-gradient(60% 40% at 50% 105%, rgba(255,255,255,.14), transparent 70%),"
        + "linear-gradient(135deg, #3a1c6b 0%, #1a1747 45%, #0c1230 100%)';";

    private readonly BroadcastStyleViewModel _vm;

    /// <summary>True while the controls are being filled from a style, so filling does not count as editing.</summary>
    private bool _loading = true;
    private bool _ready;

    private WebView2? _web;
    private bool _pageLoaded;
    private string? _mappedFolder;

    public BroadcastStyleWindow(BroadcastStyleViewModel viewModel)
    {
        InitializeComponent();
        _vm = viewModel;

        FontCombo.ItemsSource = _vm.Fonts;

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

        Loaded += async (_, _) => await StartPreviewAsync();
        Closed += (_, _) =>
        {
            _web?.Dispose();
            // Closed without saving: the stream goes back to what was saved.
            _vm.Closed();
        };

        Fill();
        _ready = true;
    }

    private BroadcastStyle Current => _vm.Current;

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

        _vm.ListCurrentFont();
        FontCombo.Items.Refresh();
        FontCombo.SelectedItem = s.FontFamily;

        SizeSlider.Value = s.FontSize;
        BoldCheck.IsChecked = s.Bold;
        UpperCheck.IsChecked = s.Uppercase;
        OpacitySlider.Value = s.PlateOpacity;
        WidthSlider.Value = s.WidthPercent;
        MarginSlider.Value = s.MarginPercent;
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
        if (_vm.OpensBoxPanel)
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
        BoxToggle.Text = BroadcastStyleViewModel.BoxToggleText(open);
    }

    private void Control_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading)
            return;

        // Choosing «Imagen o video…» with no file yet asks for one right away;
        // if none is picked the background goes back to transparent.
        if (_vm.Edit(Read(), fileChosen: ReferenceEquals(sender, BgFile)))
        {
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

        _vm.Channel = channel;
        Fill();
    }

    /// <summary>Updates what depends on the style (readouts, which rows show) and redraws the preview.</summary>
    private void Refresh()
    {
        var s = Current;
        var shown = _vm.Readout();
        SizeText.Text = shown.Size;
        OpacityText.Text = shown.Opacity;
        EdgeGradientText.Text = shown.EdgeGradient;
        EdgeGradientSlider.IsEnabled = shown.EdgeGradientEnabled;
        WidthText.Text = shown.Width;
        MarginText.Text = shown.Margin;
        LabelSizeText.Text = shown.LabelSize;
        BoxAngleText.Text = shown.BoxAngle;
        BoxBorderText.Text = shown.BoxBorder;
        BoxRadiusText.Text = shown.BoxRadius;
        BoxPaddingText.Text = shown.BoxPadding;
        BoxBlurText.Text = shown.BoxBlur;
        BoxOptions.Visibility = Seen(shown.ShowsBoxOptions);
        BoxAngleRow.Visibility = Seen(shown.ShowsBoxAngle);
        BoxBorderColorRow.Visibility = Seen(shown.ShowsBoxBorderColor);
        SetSwatch(BoxBorderColorButton, s.BoxBorderColor);

        Controls.IsEnabled = shown.ControlsEnabled;
        Controls.Opacity = shown.ControlsEnabled ? 1 : 0.4;
        BgColorRow.Visibility = Seen(shown.ShowsBackgroundColor);
        BgFileRow.Visibility = Seen(shown.ShowsBackgroundFile);
        BgFileName.Text = shown.BackgroundFileName;

        SetSwatch(TextColorButton, s.TextColor);
        SetSwatch(AccentButton, s.AccentColor);
        SetSwatch(PlateButton, s.PlateColor);
        SetSwatch(BgColorButton, s.BackgroundColor);

        // The look the layer wears is marked; none is once it has been touched up.
        foreach (var button in PresetPanel.Children.OfType<RadioButton>())
            button.IsChecked = button.Tag is BroadcastPreset preset && _vm.Wears(preset);

        // Only the preview of this window changes: the stream keeps the saved
        // design until Guardar (15/11: editing during a service changed it live).
        PushPreview();
    }

    private static Visibility Seen(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;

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

        if (_vm.PickColor(which))
            Refresh();
    }

    private void PickFile_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.AskForBackground())
            Refresh();
    }

    private void Preset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: BroadcastPreset preset })
            return;

        _vm.ApplyPreset(preset);
        Fill();
    }

    private void Defaults_Click(object sender, RoutedEventArgs e)
    {
        _vm.ResetToDefaults();
        Fill();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        _vm.Save();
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

    /// <summary>Draws the open style on the preview with the sample text of its layer.</summary>
    private void PushPreview()
    {
        if (_web?.CoreWebView2 is not { } core || !_pageLoaded)
            return;

        try
        {
            _ = core.ExecuteScriptAsync(_vm.PreviewScript(style => PreviewFileUrl(core, style)));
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
