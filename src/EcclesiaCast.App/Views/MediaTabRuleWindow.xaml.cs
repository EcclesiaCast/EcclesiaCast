using System.Windows;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Views;

/// <summary>
/// The rule of one media tab: where everything in it goes (behind the text, on
/// the whole screen, or as each media says) and whether a foreground tab ends
/// on the logo.
/// </summary>
public partial class MediaTabRuleWindow : Window
{
    public MediaTabRuleWindow(string tab, MediaTabRule current, bool presentation = false)
    {
        InitializeComponent();
        Title = MediaTabRuleForm.Title(tab);
        Heading.Text = MediaTabRuleForm.Heading(tab);

        var form = MediaTabRuleForm.Of(current, presentation);
        PresentationCheck.IsChecked = form.Presentation;
        switch (form.Mode)
        {
            case MediaTabMode.Background: BackgroundRadio.IsChecked = true; break;
            case MediaTabMode.Foreground: ForegroundRadio.IsChecked = true; break;
            default: PerItemRadio.IsChecked = true; break;
        }

        LogoCheck.IsChecked = form.LogoAtEnd;
        MuteCheck.IsChecked = form.Muted;
        SecondsBox.Text = form.SecondsText;
        switch (form.Slideshow)
        {
            case MediaSlideshow.Sequential: ShowSequentialRadio.IsChecked = true; break;
            case MediaSlideshow.Random: ShowRandomRadio.IsChecked = true; break;
            default: ShowOffRadio.IsChecked = true; break;
        }

        Choice_Changed(this, new RoutedEventArgs());
    }

    /// <summary>What the fields say right now.</summary>
    private MediaTabRuleForm ReadForm() => new(
        ForegroundRadio.IsChecked == true ? MediaTabMode.Foreground
            : BackgroundRadio.IsChecked == true ? MediaTabMode.Background
            : MediaTabMode.PerItem,
        LogoCheck.IsChecked == true,
        MuteCheck.IsChecked == true,
        ShowRandomRadio.IsChecked == true ? MediaSlideshow.Random
            : ShowSequentialRadio.IsChecked == true ? MediaSlideshow.Sequential
            : MediaSlideshow.Off,
        SecondsBox.Text,
        PresentationCheck.IsChecked == true);

    /// <summary>Turns off what cannot be chosen with the rest.</summary>
    private void Choice_Changed(object sender, RoutedEventArgs e)
    {
        // The options raise this while the XAML is still being read.
        if (LogoCheck is null || SecondsPanel is null || PresentationCheck is null || SecondsBox is null)
            return;

        var form = ReadForm().Settled();
        LogoCheck.IsEnabled = form.CanEndOnLogo;
        LogoCheck.IsChecked = form.LogoAtEnd;
        SecondsPanel.IsEnabled = form.HasSeconds;
        PresentationCheck.IsEnabled = form.CanBePresentation;
        PresentationCheck.IsChecked = form.Presentation;
    }

    /// <summary>The rule the operator chose; valid once the window closed with Guardar.</summary>
    public MediaTabRule Rule { get; private set; } = MediaTabRule.Default;

    /// <summary>Whether the tab opens as a presentation in the central grid.</summary>
    public bool Presentation { get; private set; }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var form = ReadForm().Settled();
        Rule = form.ToRule();
        Presentation = form.Presentation;
        DialogResult = true;
    }
}
