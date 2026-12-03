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
