using Avalonia.Controls;
using Avalonia.Interactivity;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The rule of one media tab. Which choices go together and the rule they make
/// are in <see cref="MediaTabRuleForm"/>.
/// </summary>
public sealed partial class MediaTabRuleWindow : Window
{
    public MediaTabRuleWindow(string tab, MediaTabRule current, bool presentation = false, bool stream = false)
    {
        InitializeComponent();
        Title = MediaTabRuleForm.Title(tab);
        Heading.Text = MediaTabRuleForm.Heading(tab);
        _opened = MediaTabRuleForm.Of(current, presentation, stream);
        Fill(_opened);

        foreach (var option in new[]
                 {
                     PerItemRadio, BackgroundRadio, ForegroundRadio, ShowOffRadio, ShowSequentialRadio, ShowRandomRadio,
                 })
            option.IsCheckedChanged += (_, _) => Settle();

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
        (form.Mode switch
        {
            MediaTabMode.Background => BackgroundRadio,
            MediaTabMode.Foreground => ForegroundRadio,
            _ => PerItemRadio,
        }).IsChecked = true;
        LogoCheck.IsChecked = form.LogoAtEnd;
        MuteCheck.IsChecked = form.Muted;
        SecondsBox.Text = form.SecondsText;
        (form.Slideshow switch
        {
            MediaSlideshow.Sequential => ShowSequentialRadio,
            MediaSlideshow.Random => ShowRandomRadio,
            _ => ShowOffRadio,
        }).IsChecked = true;
    }

    /// <summary>
    /// What the fields say right now. What this window does not show yet (the
    /// animation, the brightness) stays as the tab had it.
    /// </summary>
    private MediaTabRuleForm ReadForm() => _opened with
    {
        Mode = ForegroundRadio.IsChecked == true ? MediaTabMode.Foreground
            : BackgroundRadio.IsChecked == true ? MediaTabMode.Background
            : MediaTabMode.PerItem,
        LogoAtEnd = LogoCheck.IsChecked == true,
        Muted = MuteCheck.IsChecked == true,
        Slideshow = ShowRandomRadio.IsChecked == true ? MediaSlideshow.Random
            : ShowSequentialRadio.IsChecked == true ? MediaSlideshow.Sequential
            : MediaSlideshow.Off,
        SecondsText = SecondsBox.Text ?? string.Empty,
        Presentation = PresentationCheck.IsChecked == true,
        Stream = StreamCheck.IsChecked == true,
    };

    private readonly MediaTabRuleForm _opened;

    /// <summary>Turns off what cannot be chosen with the rest.</summary>
    private void Settle()
    {
        var form = ReadForm().Settled();
        LogoCheck.IsEnabled = form.CanEndOnLogo;
        LogoCheck.IsChecked = form.LogoAtEnd;
        SecondsPanel.IsEnabled = form.HasSeconds;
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
