using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// «Transmisión → Estilos de la transmisión…», as <c>BroadcastStyleWindow</c>
/// of WPF: the design of each of the four layers of the stream and its
/// transitions. What it
/// decides is in <see cref="BroadcastStyleViewModel"/>; this window only fills
/// its controls and reads them back. The preview is in
/// BroadcastStyleWindow.Preview.cs; without a browser (a Mac) the window says
/// how to see the layer in the computer's one.
/// Nothing is saved until «Guardar».
/// </summary>
public sealed partial class BroadcastStyleWindow : Window
{
    private readonly BroadcastStyleViewModel _vm;

    /// <summary>True while the controls are being filled from a style, so filling does not count as editing.</summary>
    private bool _loading = true;
    private bool _ready;

    public BroadcastStyleWindow(BroadcastStyleViewModel viewModel, IWebBrowserFactory? web = null)
    {
        InitializeComponent();
        _vm = viewModel;

        foreach (var preset in BroadcastPresets.All)
        {
            var button = new RadioButton
            {
                Content = FactoryNames.Name(FactoryKind.Broadcast, preset.Name),
                Tag = preset,
                Theme = (ControlTheme)this.FindResource("Choice")!,
            };
            ToolTip.SetTip(button, FactoryNames.Description(FactoryKind.Broadcast, preset.Description));
            // Click, not a change of IsChecked: clicking the look already chosen puts it back after a touch-up.
            button.Click += Preset_Click;
            PresetPanel.Children.Add(button);
        }

        foreach (var list in new[] { EnterEffect, ChangeEffect, ExitEffect })
        {
            foreach (var (effect, name) in BroadcastStyleViewModel.Effects)
                list.Items.Add(new ComboBoxItem { Content = name, Tag = effect });
        }

        foreach (var preset in BroadcastTransitionPresets.All)
        {
            var button = new RadioButton
            {
                Content = FactoryNames.Name(FactoryKind.Transition, preset.Name),
                Tag = preset,
                Theme = (ControlTheme)this.FindResource("Choice")!,
            };
            ToolTip.SetTip(button, FactoryNames.Description(FactoryKind.Transition, preset.Description));
            button.Click += TransitionPreset_Click;
            TransitionPresetPanel.Children.Add(button);
        }

        PreviewNote.Text = _vm.PreviewNote;
        BrowserButton.IsVisible = _vm.CanOpenInBrowser;

        // Closed without saving: the stream goes back to what was saved.
        Closed += (_, _) => _vm.Closed();

        // From a box, an option or a closed list Enter saves, as in WPF.
        WpfEnter.ReachesTheDefaultButton(this, Save);

        Fill();
        FillTransitions();
        _ready = true;
        if (web is not null)
            StartPreview(web);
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

        // The list is the view model's; it is set again when a font was added to it.
        if (_vm.ListCurrentFont() || FontCombo.ItemsSource is null)
        {
            FontCombo.ItemsSource = null;
            FontCombo.ItemsSource = _vm.Fonts;
        }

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
            button.IsChecked = (string)button.Tag! == tag;
    }

    private static T Chosen<T>(T fallback, params RadioButton[] group) where T : struct, Enum
    {
        var button = group.FirstOrDefault(b => b.IsChecked == true);
        return button is not null && Enum.TryParse<T>((string)button.Tag!, out var value) ? value : fallback;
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

    private void BoxToggle_PointerReleased(object? sender, PointerReleasedEventArgs e) =>
        SetBoxPanel(!BoxPanel.IsVisible);

    private void SetBoxPanel(bool open)
    {
        BoxPanel.IsVisible = open;
        BoxToggle.Text = BroadcastStyleViewModel.BoxToggleText(open);
    }

    private void Changed(object? sender)
    {
        if (_loading)
            return;

        // Choosing «Imagen o video…» with no file yet asks for one right away;
        // if none is picked the background goes back to transparent.
        if (_vm.Edit(Read(), fileChosen: ReferenceEquals(sender, BgFile)))
        {
            // Avalonia ends checking «Imagen o video…» after this handler (it
            // would uncheck «Transparente» again), so it is marked right after.
            Dispatcher.UIThread.Post(() =>
            {
                _loading = true;
                Pick("None", BgNone, BgColor, BgFile);
                _loading = false;
            });
        }

        Refresh();
    }

    /// <summary>An option was chosen (the one that is left also says so: only the chosen one counts, as WPF's Checked).</summary>
    private void Choice_Changed(object? sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { IsChecked: true })
            Changed(sender);
    }

    private void Check_Changed(object? sender, RoutedEventArgs e) => Changed(sender);

    private void Font_Changed(object? sender, SelectionChangedEventArgs e) => Changed(sender);

    private void Slider_Changed(object? sender, RangeBaseValueChangedEventArgs e) => Changed(sender);

    private void Layer_Checked(object? sender, RoutedEventArgs e)
    {
        // The first tab is checked while the window is still being built.
        if (!_ready || sender is not RadioButton { IsChecked: true, Tag: string name }
            || !Enum.TryParse<OutputChannel>(name, out var channel))
            return;

        _vm.Channel = channel;
        Fill();
        FillTransitions();
    }

    /// <summary>«Formato» or «Transiciones», under the layers.</summary>
    private void Part_Checked(object? sender, RoutedEventArgs e)
    {
        // The first part is checked while the window is still being built.
        if (FormatPart is null || TransitionsPart is null)
            return;

        var transitions = PartTransitions.IsChecked == true;
        FormatPart.IsVisible = !transitions;
        TransitionsPart.IsVisible = transitions;
    }

    // ── Transiciones ─────────────────────────────────────────────

    /// <summary>Shows the transitions of the open layer in the controls.</summary>
    private void FillTransitions()
    {
        var shown = _vm.TransitionsReadout();
        _loading = true;
        PickEffect(EnterEffect, shown.Enter.Effect);
        PickEffect(ChangeEffect, shown.Change.Effect);
        PickEffect(ExitEffect, shown.Exit.Effect);
        EnterSeconds.SetSilently(shown.Enter.Seconds);
        ChangeSeconds.SetSilently(shown.Change.Seconds);
        ExitSeconds.SetSilently(shown.Exit.Seconds);
        MediaSeconds.SetSilently(shown.MediaSeconds);
        OverlaySeconds.SetSilently(shown.OverlaySeconds);
        _loading = false;

        AnnouncementsTimes.IsVisible = shown.ShowsAnnouncementsTimes;
        TransitionsHint.Text = shown.Hint;
        RefreshTransitions(shown);
    }

    private static void PickEffect(ComboBox list, BroadcastTextEffect effect) =>
        list.SelectedItem = list.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (BroadcastTextEffect)i.Tag! == effect)
                            ?? list.Items[0];

    private static BroadcastTextEffect EffectOf(ComboBox list) =>
        list.SelectedItem is ComboBoxItem { Tag: BroadcastTextEffect effect } ? effect : BroadcastTextEffect.Fade;

    private void Effect_Changed(object? sender, SelectionChangedEventArgs e) => TransitionChanged();

    private void Seconds_Changed(object? sender, EventArgs e) => TransitionChanged();

    private void TransitionChanged()
    {
        if (_loading || !_ready)
            return;

        _vm.EditTransitions(
            new(EffectOf(EnterEffect), EnterSeconds.Value),
            new(EffectOf(ChangeEffect), ChangeSeconds.Value),
            new(EffectOf(ExitEffect), ExitSeconds.Value),
            MediaSeconds.Value, OverlaySeconds.Value);
        RefreshTransitions(_vm.TransitionsReadout());
    }

    /// <summary>Marks the ready-made set the layer wears, and leaves the times of a cut out of the way.</summary>
    private void RefreshTransitions(BroadcastTransitionsReadout shown)
    {
        foreach (var button in TransitionPresetPanel.Children.OfType<RadioButton>())
            button.IsChecked = button.Tag is BroadcastTransitionPreset preset && _vm.WearsTransitions(preset);

        EnterSeconds.IsEnabled = shown.EnterSecondsEnabled;
        ChangeSeconds.IsEnabled = shown.ChangeSecondsEnabled;
        ExitSeconds.IsEnabled = shown.ExitSecondsEnabled;
    }

    private void TransitionPreset_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { Tag: BroadcastTransitionPreset preset })
            return;

        _vm.ApplyTransitionPreset(preset);
        FillTransitions();
        _ = PlayTransitionsAsync();
    }

    /// <summary>Updates what depends on the style: readouts and which rows show.</summary>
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
        BoxOptions.IsVisible = shown.ShowsBoxOptions;
        BoxAngleRow.IsVisible = shown.ShowsBoxAngle;
        BoxBorderColorRow.IsVisible = shown.ShowsBoxBorderColor;
        SetSwatch(BoxBorderColorButton, s.BoxBorderColor);

        Controls.IsEnabled = shown.ControlsEnabled;
        Controls.Opacity = shown.ControlsEnabled ? 1 : 0.4;
        BgColorRow.IsVisible = shown.ShowsBackgroundColor;
        BgFileRow.IsVisible = shown.ShowsBackgroundFile;
        BgFileName.Text = shown.BackgroundFileName;

        SetSwatch(TextColorButton, s.TextColor);
        SetSwatch(AccentButton, s.AccentColor);
        SetSwatch(PlateButton, s.PlateColor);
        SetSwatch(BgColorButton, s.BackgroundColor);

        // The look the layer wears is marked; none is once it has been touched up.
        foreach (var button in PresetPanel.Children.OfType<RadioButton>())
            button.IsChecked = button.Tag is BroadcastPreset preset && _vm.Wears(preset);

        PushPreview();
    }

    private static void SetSwatch(Button button, string hex)
    {
        IBrush brush = Color.TryParse(hex, out var color) ? new SolidColorBrush(color) : Brushes.Transparent;

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(new Border
        {
            Width = 18, Height = 18, CornerRadius = new CornerRadius(3), Background = brush,
            BorderBrush = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)), BorderThickness = new Thickness(1),
        });
        row.Children.Add(new TextBlock
        {
            Text = hex, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
        });
        button.Content = row;
    }

    private void PickColor_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: string which } && _vm.PickColor(which))
            Refresh();
    }

    private void PickFile_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm.AskForBackground())
            Refresh();
    }

    private void Preset_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { Tag: BroadcastPreset preset })
            return;

        _vm.ApplyPreset(preset);
        Fill();
    }

    private void Defaults_Click(object? sender, RoutedEventArgs e)
    {
        // As in WPF: only what is open, the transitions or the format of this layer.
        if (PartTransitions.IsChecked == true)
        {
            _vm.ResetTransitions();
            FillTransitions();
            return;
        }

        _vm.ResetToDefaults();
        Fill();
    }

    private void Browser_Click(object? sender, RoutedEventArgs e) => _vm.OpenInBrowser();

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();

    private void Save_Click(object? sender, RoutedEventArgs e) => Save();

    private void Save()
    {
        _vm.Save();
        Close();
    }
}
