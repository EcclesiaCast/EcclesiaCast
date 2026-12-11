using System.Windows;
using EcclesiaCast.Core.Media;

namespace EcclesiaCast.App.Views;

/// <summary>
/// The rule of one media tab: where everything in it goes (behind the text, on
/// the whole screen, or as each media says) and whether a foreground tab ends
/// on the logo.
/// </summary>
public partial class MediaTabRuleWindow : Window
{
    public MediaTabRuleWindow(string tab, MediaTabRule current, bool presentation = false, bool stream = false)
    {
        InitializeComponent();
        // On the small screen of a notebook it scrolls instead of going off the bottom.
        MaxHeight = SystemParameters.WorkArea.Height - 20;
        PresentationCheck.IsChecked = presentation;
        StreamCheck.IsChecked = stream;
        TransitionCombo.SelectedIndex = (int)current.Transition;
        FillTransitionLengths(current.TransitionMs);
        Title = $"Configurar «{tab}»";
        Heading.Text = $"¿Cómo se usan los medios de la pestaña «{tab}»?";

        switch (current.Mode)
        {
            case MediaTabMode.Background: BackgroundRadio.IsChecked = true; break;
            case MediaTabMode.Foreground: ForegroundRadio.IsChecked = true; break;
            default: PerItemRadio.IsChecked = true; break;
        }

        LogoCheck.IsChecked = current.LogoAtEnd;
        MuteCheck.IsChecked = current.Muted;
        BrightnessField.SetSilently(current.Brightness);
        SecondsBox.Text = current.SlideSeconds.ToString();
        switch (current.Slideshow)
        {
            case MediaSlideshow.Sequential: ShowSequentialRadio.IsChecked = true; break;
            case MediaSlideshow.Random: ShowRandomRadio.IsChecked = true; break;
            default: ShowOffRadio.IsChecked = true; break;
        }

        Mode_Changed(this, new RoutedEventArgs());
        Show_Changed(this, new RoutedEventArgs());
    }

    /// <summary>The lengths offered for the animation, in milliseconds.</summary>
    private static readonly int[] TransitionLengths = [300, 500, 800, 1000, 1500, 2000, 3000];

    /// <summary>Fills the list of lengths, with <paramref name="current"/> among them even if it is not a usual one.</summary>
    private void FillTransitionLengths(int current)
    {
        var lengths = TransitionLengths.Contains(current)
            ? TransitionLengths
            : TransitionLengths.Append(current).Order().ToArray();
        foreach (var ms in lengths)
        {
            TransitionLengthCombo.Items.Add(new System.Windows.Controls.ComboBoxItem
            {
                Content = (ms / 1000.0).ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("es-AR")),
                Tag = ms,
            });
        }

        TransitionLengthCombo.SelectedIndex = Array.IndexOf(lengths, current);
    }

    /// <summary>A cut has no length.</summary>
    private void Transition_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (TransitionLengthPanel is not null)
            TransitionLengthPanel.IsEnabled = TransitionCombo.SelectedIndex != (int)MediaTransition.None;
    }

    /// <summary>The seconds and the animation only matter while the tab passes its media by itself.</summary>
    private void Show_Changed(object sender, RoutedEventArgs e)
    {
        if (SlideshowOptions is null)
            return;

        SlideshowOptions.IsEnabled = ShowOffRadio.IsChecked != true;
        PresentationCheck.IsEnabled = ShowOffRadio.IsChecked == true;
        if (!PresentationCheck.IsEnabled)
            PresentationCheck.IsChecked = false;
    }

    /// <summary>The rule the operator chose; valid once the window closed with Guardar.</summary>
    public MediaTabRule Rule { get; private set; } = MediaTabRule.Default;

    /// <summary>Whether the tab opens as a presentation in the central grid.</summary>
    public bool Presentation { get; private set; }

    /// <summary>Whether its media go out on OBS / vMix (the 📡 of the tab).</summary>
    public bool Stream { get; private set; }

    /// <summary>The logo at the end only makes sense for a foreground.</summary>
    private void Mode_Changed(object sender, RoutedEventArgs e)
    {
        if (LogoCheck is null)
            return;

        LogoCheck.IsEnabled = ForegroundRadio.IsChecked == true;
        if (!LogoCheck.IsEnabled)
            LogoCheck.IsChecked = false;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var mode = ForegroundRadio.IsChecked == true ? MediaTabMode.Foreground
            : BackgroundRadio.IsChecked == true ? MediaTabMode.Background
            : MediaTabMode.PerItem;

        var slideshow = ShowRandomRadio.IsChecked == true ? MediaSlideshow.Random
            : ShowSequentialRadio.IsChecked == true ? MediaSlideshow.Sequential
            : MediaSlideshow.Off;
        var seconds = int.TryParse(SecondsBox.Text.Trim(), out var typed)
            ? MediaTabRule.ClampSeconds(typed)
            : MediaTabRule.DefaultSlideSeconds;

        Rule = new MediaTabRule(
            mode,
            mode == MediaTabMode.Foreground && LogoCheck.IsChecked == true,
            MuteCheck.IsChecked == true,
            slideshow,
            seconds,
            TransitionCombo.SelectedIndex >= 0 ? (MediaTransition)TransitionCombo.SelectedIndex : MediaTransition.Fade,
            (TransitionLengthCombo.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Tag is int ms
                ? MediaTabRule.ClampTransitionMs(ms)
                : MediaTabRule.DefaultTransitionMs,
            MediaTabRule.ClampBrightness((int)Math.Round(BrightnessField.Value)));
        Presentation = PresentationCheck.IsChecked == true;
        Stream = StreamCheck.IsChecked == true;
        DialogResult = true;
    }
}
