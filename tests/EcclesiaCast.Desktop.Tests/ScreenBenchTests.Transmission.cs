using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;
using Sample = EcclesiaCast.ScreenSamples.LibrarySamples.Sample;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The phone and stream windows (batch 18), with the sample data the two
/// benches share (BroadcastSamples): no server is started. The names are
/// those of TransmissionScreens in the WPF bench.
/// </summary>
public sealed partial class ScreenBenchTests
{
    [AvaloniaFact]
    public void The_phone_control_is_drawn() =>
        Assert.Equal(460, DrawWindow(RemoteSample.Make().Window, "celular").Width);

    [AvaloniaFact]
    public void The_obs_output_is_drawn() =>
        Assert.Equal(940, DrawWindow(BroadcastSample.Make().Window, "transmision-obs").Width);

    /// <summary>With the stream on: where WPF has its preview, the Mac offers the browser.</summary>
    [AvaloniaFact]
    public void The_styles_of_the_stream_are_drawn()
    {
        using var styles = new StylesSample();
        Assert.Equal(1120, DrawWindow(styles.Make().Window, "transmision-estilos", 740 - 39).Width);
    }

    /// <summary>The transitions of the announcements (the layer with the most), with a ready-made set worn.</summary>
    [AvaloniaFact]
    public void The_transitions_of_the_stream_are_drawn()
    {
        using var styles = new StylesSample();
        var (window, _) = styles.Make();
        window.FindControl<RadioButton>("TabAnnouncements")!.IsChecked = true;
        window.FindControl<RadioButton>("PartTransitions")!.IsChecked = true;
        window.FindControl<UniformGrid>("TransitionPresetPanel")!.Children.OfType<RadioButton>()
            .First(b => (string)b.Content! == Presentation.Strings.FactoryNames.Name(Presentation.Strings.FactoryKind.Transition, "Elegante"))
            .RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        window.FindControl<Controls.NumericField>("MediaSeconds")!.Value = 0.8;
        window.FindControl<Controls.NumericField>("OverlaySeconds")!.Value = 0.5;
        Assert.Equal(1120, DrawWindow(window, "transmision-estilos-transiciones", 740 - 39).Width);
    }

    /// <summary>The sermons layer: its own tab, with its own look.</summary>
    [AvaloniaFact]
    public void The_styles_of_the_sermons_are_drawn()
    {
        using var styles = new StylesSample();
        var (window, _) = styles.Make();
        window.FindControl<RadioButton>("TabSermons")!.IsChecked = true;
        Assert.Equal(1120, DrawWindow(window, "transmision-estilos-sermones", 740 - 39).Width);
    }

    [AvaloniaFact]
    public void The_pixabay_search_is_drawn() =>
        Assert.Equal(1040, DrawWindow(PixabaySample.Make().Window, "pixabay", 760 - 39).Width);
}

/// <summary>
/// The Pixabay window over the sample library, with the results the WPF bench
/// shows: their small pictures are read from a file of the disk, never from
/// the internet, and right away (so the picture is ready to be drawn).
/// </summary>
internal static class PixabaySample
{
    public static (PixabayWindow Window, BroadcastSamples.Library Library, RecordingShell Shell) Make(bool withCards = true)
    {
        var library = new BroadcastSamples.Library();
        var shell = new RecordingShell();
        var thumbnails = new PixabayThumbnails(new AvaloniaImageFactory(),
            (path, _) => Task.FromResult(System.IO.File.ReadAllBytes(path)));
        var window = new PixabayWindow(library, shell, thumbnails);
        if (!withCards)
            return (window, library, shell);

        window.FindControl<TextBox>("QueryBox")!.Text = BroadcastSamples.Query;
        foreach (var hit in BroadcastSamples.Hits())
        {
            window.ViewModel.Cards.Add(new PixabayCardViewModel(hit, hit.Id == BroadcastSamples.AlreadyHaveId)
            {
                IsSelected = hit.Id == BroadcastSamples.ChosenId,
            });
        }

        window.ViewModel.HasMore = true;
        return (window, library, shell);
    }
}

/// <summary>
/// The styles of the stream over a sample server (or none: the stream is off).
/// Saving changes the styles every window reads, so they go back to what they
/// were when the sample is disposed.
/// </summary>
internal sealed class StylesSample : IDisposable
{
    private readonly BroadcastStyles _before = BroadcastStyleSettings.Current;
    private readonly BroadcastTransitions _beforeTransitions = BroadcastTransitionSettings.Current;

    public MemorySettings Settings { get; } = new();

    public RecordingShell Shell { get; } = new();

    public FakeColorPicker Colors { get; } = new();

    /// <summary>What the file dialog answers; null is «Cancelar».</summary>
    public string? File { get; set; }

    public (BroadcastStyleWindow Window, BroadcastStyleViewModel ViewModel) Make(bool streamOn = true)
    {
        var dialogs = Sample.Of<IDialogs>(("OpenFile", File));
        var viewModel = new BroadcastStyleViewModel(Settings, Colors, SampleFonts.Two(), dialogs, Shell,
            streamOn ? new BroadcastSamples.Access() : null);
        return (new BroadcastStyleWindow(viewModel), viewModel);
    }

    public void Dispose()
    {
        BroadcastStyleSettings.Preview(_before);
        BroadcastTransitionSettings.Set(_beforeTransitions, Settings);
    }
}

/// <summary>The OBS output over the sample server; it writes down what it copied and when it opened the styles.</summary>
internal static class BroadcastSample
{
    public static (BroadcastWindow Window, BroadcastSamples.Access Access, RecordingClipboard Clipboard,
        List<string> Kept, Func<int> StylesOpened) Make(bool clipboardFails = false)
    {
        var access = new BroadcastSamples.Access();
        var clipboard = new RecordingClipboard(clipboardFails);
        var kept = new List<string>();
        var styles = 0;
        var window = new BroadcastWindow(new BroadcastPagesViewModel(access, kept.Add, clipboard), () => styles++);
        return (window, access, clipboard, kept, () => styles);
    }
}

/// <summary>The phone control over the sample server, as the Mac shows it.</summary>
internal static class RemoteSample
{
    public static (RemoteControlWindow Window, BroadcastSamples.Access Access, List<string> Kept) Make()
    {
        var access = new BroadcastSamples.Access();
        var kept = new List<string>();
        var viewModel = new RemoteControlViewModel(access, kept.Add, new OnSystem(PlatformSystem.Mac));
        return (new RemoteControlWindow(viewModel), access, kept);
    }
}
