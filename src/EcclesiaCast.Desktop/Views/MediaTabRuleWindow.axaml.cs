using Avalonia.Controls;
using Avalonia.Interactivity;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The rule of one media tab: where everything in it goes, whether a
/// foreground tab ends on the logo, its sound, the stream, the brightness of
/// its media, whether it passes them by itself and how (seconds, animation
/// and its length), or whether it is a presentation. Which choices go
/// together and the rule they make are in <see cref="MediaTabRuleForm"/>, as
/// in WPF.
/// </summary>
public sealed partial class MediaTabRuleWindow : Window
{
    public MediaTabRuleWindow(string tab, MediaTabRule current, bool presentation = false, bool stream = false)
    {
        InitializeComponent();
        Title = MediaTabRuleForm.Title(tab);
        Heading.Text = MediaTabRuleForm.Heading(tab);
        Fill(MediaTabRuleForm.Of(current, presentation, stream));

        foreach (var option in new[]
                 {
                     PerItemRadio, BackgroundRadio, ForegroundRadio, ShowOffRadio, ShowSequentialRadio, ShowRandomRadio,
                 })
            option.IsCheckedChanged += (_, _) => Settle();
        TransitionCombo.SelectionChanged += (_, _) => Settle();

        // On the small screen of a notebook it scrolls instead of going off the bottom.
        if ((Screens.ScreenFromWindow(this) ?? Screens.Primary) is { } screen)
            MaxHeight = BibleFormatHelpWindow.HeightLimit(double.PositiveInfinity, screen.WorkingArea.Height, screen.Scaling);

        Settle();
        WpfEnter.ReachesTheDefaultButton(this, Save);
    }

    /// <summary>The rule the operator chose; valid once the window closed with Guardar.</summary>
    public MediaTabRule Rule { get; private set; } = MediaTabRule.Default;

    /// <summary>Whether the tab opens as a presentation in the central grid.</summary>
    public bool Presentation { get; private set; }

    /// <summary>Whether its media go out on OBS / vMix.</summary>
    public bool Stream { get; private set; }

    /// <summary>True when the window closed with «Guardar».</summary>
    public bool Accepted { get; private set; }

    private void Fill(MediaTabRuleForm form)
    {
        PresentationCheck.IsChecked = form.Presentation;
        StreamCheck.IsChecked = form.Stream;
        TransitionCombo.SelectedIndex = (int)form.Transition;
        FillTransitionLengths(form.TransitionMs);
        (form.Mode switch
        {
            MediaTabMode.Background => BackgroundRadio,
            MediaTabMode.Foreground => ForegroundRadio,
            _ => PerItemRadio,
        }).IsChecked = true;
        LogoCheck.IsChecked = form.LogoAtEnd;
        MuteCheck.IsChecked = form.Muted;
        BrightnessField.SetSilently(form.Brightness);
        SecondsBox.Text = form.SecondsText;
        (form.Slideshow switch
        {
            MediaSlideshow.Sequential => ShowSequentialRadio,
            MediaSlideshow.Random => ShowRandomRadio,
            _ => ShowOffRadio,
        }).IsChecked = true;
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
        SecondsBox.Text ?? string.Empty,
        PresentationCheck.IsChecked == true)
    {
        Stream = StreamCheck.IsChecked == true,
        Transition = TransitionCombo.SelectedIndex >= 0 ? (MediaTransition)TransitionCombo.SelectedIndex : MediaTransition.Fade,
        TransitionMs = (TransitionLengthCombo.SelectedItem as ComboBoxItem)?.Tag is int ms ? ms : MediaTabRule.DefaultTransitionMs,
        Brightness = (int)Math.Round(BrightnessField.Value),
    };

    /// <summary>Turns off what cannot be chosen with the rest (a cut has no length).</summary>
    private void Settle()
    {
        var form = ReadForm().Settled();
        LogoCheck.IsEnabled = form.CanEndOnLogo;
        LogoCheck.IsChecked = form.LogoAtEnd;
        SlideshowOptions.IsEnabled = form.HasSeconds;
        TransitionLengthPanel.IsEnabled = form.HasTransitionLength;
        PresentationCheck.IsEnabled = form.CanBePresentation;
        PresentationCheck.IsChecked = form.Presentation;
    }

    private void Save()
    {
        var form = ReadForm().Settled();
        Rule = form.ToRule();
        Presentation = form.Presentation;
        Stream = form.Stream;
        Accepted = true;
        Close();
    }

    private void Save_Click(object? sender, RoutedEventArgs e) => Save();

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();
}
