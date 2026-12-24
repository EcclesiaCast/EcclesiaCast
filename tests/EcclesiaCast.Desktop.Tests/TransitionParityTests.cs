using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Rendering;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Review of 28j: the movements of the Mac read their numbers from
/// <see cref="TextTransitionSteps"/> and <see cref="CarouselSteps"/>, and WPF
/// keeps its own in its animations (rule 11: WPF is not touched). What WPF
/// does is read from its source here, as in <see cref="MultiviewParityTests"/>,
/// so a change on one side only fails: how far the words travel, the sizes of
/// the zoom, the curves, the frames of a carrusel, and where the veil of
/// «Brillo» goes among the layers.
/// </summary>
public sealed class TransitionParityTests
{
    [Fact]
    public void The_words_come_in_as_in_wpf()
    {
        var wpf = Method(Wpf("Controls", "SlideView.xaml.cs"), "private void TransitionIn(");

        Assert.Contains("new QuadraticEase { EasingMode = EasingMode.EaseOut }", wpf, StringComparison.Ordinal);
        Assert.Contains($"new DoubleAnimation(CanvasWidth * {N(TextTransitionSteps.Travel)}, 0, duration)", wpf, StringComparison.Ordinal);
        Assert.Contains($"new DoubleAnimation(CanvasHeight * {N(TextTransitionSteps.Travel)}, 0, duration)", wpf, StringComparison.Ordinal);
        Assert.Contains($"new ScaleTransform({N(TextTransitionSteps.ZoomFrom)}, {N(TextTransitionSteps.ZoomFrom)})", wpf, StringComparison.Ordinal);
        Assert.Contains($"new DoubleAnimation({N(TextTransitionSteps.ZoomFrom)}, 1, duration)", wpf, StringComparison.Ordinal);
        // The opacity rises from 0 to 1 with the same curve.
        Assert.Contains("new DoubleAnimation(0, 1, duration) { EasingFunction = ease }", wpf, StringComparison.Ordinal);
    }

    [Fact]
    public void The_words_go_out_as_in_wpf()
    {
        var wpf = Method(Wpf("Controls", "SlideView.xaml.cs"), "private void TransitionOut(");

        Assert.Contains("new QuadraticEase { EasingMode = EasingMode.EaseIn }", wpf, StringComparison.Ordinal);
        Assert.Contains($"new DoubleAnimation(0, -CanvasWidth * {N(TextTransitionSteps.Travel)}, duration)", wpf, StringComparison.Ordinal);
        Assert.Contains($"new DoubleAnimation(0, -CanvasHeight * {N(TextTransitionSteps.Travel)}, duration)", wpf, StringComparison.Ordinal);
        Assert.Contains($"new DoubleAnimation(1, {N(TextTransitionSteps.ZoomTo)}, duration)", wpf, StringComparison.Ordinal);
        // From wherever its own entrance had got to, down to nothing.
        Assert.Contains("new DoubleAnimation(copy.Opacity, 0, duration)", wpf, StringComparison.Ordinal);
    }

    [Fact]
    public void A_step_of_a_carrusel_moves_as_in_wpf()
    {
        var wpf = Wpf("Views", "OutputWindow.Carousel.cs");

        Assert.Contains("new CubicEase { EasingMode = EasingMode.EaseInOut }", wpf, StringComparison.Ordinal);
        Assert.Contains($"Timeline.SetDesiredFrameRate(animation, {CarouselSteps.FramesPerSecond})", wpf, StringComparison.Ordinal);
        Assert.Contains($"Animation(1, {N(CarouselSteps.ZoomTo)})", wpf, StringComparison.Ordinal);
        // «Deslizar»: the copy goes out by a whole screen to the left while the rest comes in from the right.
        Assert.Contains("outgoing.BeginAnimation(TranslateTransform.XProperty, Animation(0, -width))", wpf, StringComparison.Ordinal);
        Assert.Contains("incoming.BeginAnimation(TranslateTransform.XProperty, Animation(width, 0))", wpf, StringComparison.Ordinal);
        // «Fundido» and «Acercar suave» fade the copy; «Deslizar» keeps it whole.
        Assert.Contains("transition == MediaTransition.Slide ? Animation(1, 1) : Animation(1, 0)", wpf, StringComparison.Ordinal);
        // The same steps are drawn, and a video waits for its first picture two seconds at most.
        Assert.Contains("&& !PerformanceMode.IsLow", wpf, StringComparison.Ordinal);
        Assert.Contains("&& e.Next.Type is MediaType.Image or MediaType.Video", wpf, StringComparison.Ordinal);
        Assert.Contains("Interval = TimeSpan.FromSeconds(2)", wpf, StringComparison.Ordinal);
        Assert.Contains("Interval = TimeSpan.FromSeconds(2)", Mac("Views", "OutputWindow.Carousel.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_veil_is_painted_as_in_wpf()
    {
        var wpf = Wpf("Services", "BrightnessVeil.cs");
        var mac = Mac("Services", "BrightnessVeil.cs");
        foreach (var line in new[]
                 {
                     "Show(veil, brightness < 0 ? Brushes.Black : Brushes.White, MediaTabRule.VeilOpacity(brightness), fade);",
                     "Show(layer, brush, brush is null ? 0 : MediaColour.TintOpacity(media), fade);",
                     "var target = opacity <= 0.001 ? 0 : opacity;",
                     "var keepsColour = shown && (sameColour || target == 0);",
                     "var from = keepsColour ? veil.Opacity : 0;",
                     "if (target == 0 && (fade <= TimeSpan.Zero || !shown))",
                     "veil.Fill = brush;",
                 })
        {
            Assert.Contains(line, wpf, StringComparison.Ordinal);
            Assert.Contains(line, mac, StringComparison.Ordinal);
        }
    }

    /// <summary>Over the picture and the copy of the video, under the words: in WPF's XAML and in the Mac's view.</summary>
    [AvaloniaFact]
    public void The_veil_lies_between_the_media_and_the_words_as_in_wpf()
    {
        var xaml = Wpf("Controls", "ProjectedView.xaml");
        var image = xaml.IndexOf("x:Name=\"BackgroundImage\"", StringComparison.Ordinal);
        var video = xaml.IndexOf("x:Name=\"LiveVideo\"", StringComparison.Ordinal);
        var veil = xaml.IndexOf("x:Name=\"MediaVeil\"", StringComparison.Ordinal);
        var words = xaml.IndexOf("x:Name=\"SlideRenderer\"", StringComparison.Ordinal);
        Assert.True(image >= 0 && video > image && veil > video && words > veil,
            "En el ProjectedView de WPF el velo del brillo ya no va entre el medio y la letra.");

        var view = new ProjectedView();
        var layers = ((Panel)view.Content!).Children;
        Assert.True(layers.IndexOf(view.BackgroundImage) >= 0);
        Assert.True(layers.IndexOf(view.LiveVideo) > layers.IndexOf(view.BackgroundImage));
        Assert.True(layers.IndexOf(view.MediaVeil) > layers.IndexOf(view.LiveVideo));
        Assert.True(layers.IndexOf(view.SlideView) > layers.IndexOf(view.MediaVeil));
    }

    // ── Ayudantes ────────────────────────────────────────────────

    private static string N(double value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>The body of one method, so a number of another one cannot pass for it.</summary>
    private static string Method(string code, string signature)
    {
        var start = code.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"WPF ya no tiene «{signature}».");
        var next = code.IndexOf("\n    private ", start + signature.Length, StringComparison.Ordinal);
        return next < 0 ? code[start..] : code[start..next];
    }

    private static string Wpf(params string[] path) =>
        File.ReadAllText(Path.Combine([Root, "src", "EcclesiaCast.App", .. path]));

    private static string Mac(params string[] path) =>
        File.ReadAllText(Path.Combine([Root, "src", "EcclesiaCast.Desktop", .. path]));

    private static string Root
    {
        get
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "EcclesiaCast.slnx")))
                folder = folder.Parent;
            return folder!.FullName;
        }
    }
}
