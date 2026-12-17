using System.Windows;
using System.Windows.Controls;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Views;

/// <summary>
/// The rule of one media tab: where everything in it goes (behind the text, on
/// the whole screen, or as each media says), whether a foreground tab ends on
/// the logo, whether it passes its media by itself and how, and whether it goes
/// out on the stream. What can be chosen with what is in <see cref="MediaTabRuleForm"/>.
/// </summary>
public partial class MediaTabRuleWindow : Window
{
    public MediaTabRuleWindow(string tab, MediaTabRule current, bool presentation = false, bool stream = false)
    {
        InitializeComponent();
        // On the small screen of a notebook it scrolls instead of going off the bottom.
        MaxHeight = SystemParameters.WorkArea.Height - 20;
        Title = MediaTabRuleForm.Title(tab);
        Heading.Text = MediaTabRuleForm.Heading(tab);

        var form = MediaTabRuleForm.Of(current, presentation, stream);
        PresentationCheck.IsChecked = form.Presentation;
        StreamCheck.IsChecked = form.Stream;
        TransitionCombo.SelectedIndex = (int)form.Transition;
        FillTransitionLengths(form.TransitionMs);
        switch (form.Mode)
        {
            case MediaTabMode.Background: BackgroundRadio.IsChecked = true; break;
            case MediaTabMode.Foreground: ForegroundRadio.IsChecked = true; break;
            default: PerItemRadio.IsChecked = true; break;
        }

        LogoCheck.IsChecked = form.LogoAtEnd;
        MuteCheck.IsChecked = form.Muted;
        BrightnessField.SetSilently(form.Brightness);
        SecondsBox.Text = form.SecondsText;
        switch (form.Slideshow)
        {
            case MediaSlideshow.Sequential: ShowSequentialRadio.IsChecked = true; break;
            case MediaSlideshow.Random: ShowRandomRadio.IsChecked = true; break;
            default: ShowOffRadio.IsChecked = true; break;
        }

        Choice_Changed(this, new RoutedEventArgs());
    }

    /// <summary>Fills the list of lengths, with <paramref name="current"/> among them even if it is not a usual one.</summary>
    private void FillTransitionLengths(int current)
    {
        var lengths = MediaTabRuleForm.TransitionLengthsWith(current);
        foreach (var ms in lengths)
            TransitionLengthCombo.Items.Add(new ComboBoxItem { Content = MediaTabRuleForm.TransitionLengthText(ms), Tag = ms });

        TransitionLengthCombo.SelectedIndex = lengths.ToList().IndexOf(current);
    }

    /// <summary>What the fields say right now.</summary>
    private MediaTabRuleForm ReadForm() => new MediaTabRuleForm(
        ForegroundRadio.IsChecked == true ? MediaTabMode.Foreground
            : BackgroundRadio.IsChecked == true ? MediaTabMode.Background
            : MediaTabMode.PerItem,
        LogoCheck.IsChecked == true,
        MuteCheck.IsChecked == true,
        ShowRandomRadio.IsChecked == true ? MediaSlideshow.Random
            : ShowSequentialRadio.IsChecked == true ? MediaSlideshow.Sequential
            : MediaSlideshow.Off,
        SecondsBox.Text,
        PresentationCheck.IsChecked == true)
    {
        Stream = StreamCheck.IsChecked == true,
        Transition = TransitionCombo.SelectedIndex >= 0 ? (MediaTransition)TransitionCombo.SelectedIndex : MediaTransition.Fade,
        TransitionMs = (TransitionLengthCombo.SelectedItem as ComboBoxItem)?.Tag is int ms ? ms : MediaTabRule.DefaultTransitionMs,
        Brightness = (int)Math.Round(BrightnessField.Value),
    };

    /// <summary>A cut has no length.</summary>
    private void Transition_Changed(object sender, SelectionChangedEventArgs e) => Choice_Changed(sender, e);

    /// <summary>Turns off what cannot be chosen with the rest.</summary>
    private void Choice_Changed(object sender, RoutedEventArgs e)
    {
        // The options raise this while the XAML is still being read.
        if (LogoCheck is null || SlideshowOptions is null || PresentationCheck is null || SecondsBox is null
            || TransitionLengthPanel is null || StreamCheck is null || BrightnessField is null)
            return;

        var form = ReadForm().Settled();
        LogoCheck.IsEnabled = form.CanEndOnLogo;
        LogoCheck.IsChecked = form.LogoAtEnd;
        SlideshowOptions.IsEnabled = form.HasSeconds;
        TransitionLengthPanel.IsEnabled = form.HasTransitionLength;
        PresentationCheck.IsEnabled = form.CanBePresentation;
        PresentationCheck.IsChecked = form.Presentation;
    }

    /// <summary>The rule the operator chose; valid once the window closed with Guardar.</summary>
    public MediaTabRule Rule { get; private set; } = MediaTabRule.Default;

    /// <summary>Whether the tab opens as a presentation in the central grid.</summary>
    public bool Presentation { get; private set; }

    /// <summary>Whether its media go out on OBS / vMix (the 📡 of the tab).</summary>
    public bool Stream { get; private set; }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var form = ReadForm().Settled();
        Rule = form.ToRule();
        Presentation = form.Presentation;
        Stream = form.Stream;
        DialogResult = true;
    }
}
