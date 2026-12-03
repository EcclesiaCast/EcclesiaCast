using Avalonia.Headless.XUnit;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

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
        Assert.Equal(480, DrawWindow(BroadcastSample.Make().Window, "transmision-obs").Width);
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
