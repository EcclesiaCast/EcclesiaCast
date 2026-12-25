using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using EcclesiaCast.App.Platform;
using EcclesiaCast.App.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;
using Sample = EcclesiaCast.ScreenSamples.LibrarySamples.Sample;

namespace EcclesiaCast.ScreenBench.Wpf;

/// <summary>
/// The phone and stream windows (batch 18). They read what the sample data
/// writes by hand (BroadcastSamples): the phone and OBS windows an
/// IRemoteAccess (no server is started, no port is opened), Pixabay an
/// IPixabayLibrary that never reaches the internet. Nothing here runs the
/// dispatcher (see Program.Main): the styles window builds its WebView2 on
/// Loaded, and Pixabay searches only when asked, and neither happens here.
/// </summary>
internal static class TransmissionScreens
{
    /// <summary>What the system's title bar takes from a window of fixed height.</summary>
    private const double TitleBar = 39;

    public static IEnumerable<(string Name, Func<FrameworkElement> Make, double Width)> All()
    {
        yield return ("celular", Remote, 460);
        yield return ("transmision-obs", Broadcast, 940);
        yield return ("transmision-estilos", Styles, 1120);
        yield return ("transmision-estilos-transiciones", StylesTransitions, 1120);
        yield return ("transmision-estilos-sermones", StylesSermons, 1120);
        yield return ("pixabay", Pixabay, 1040);
    }

    private static T Named<T>(Window window, string name) => (T)window.FindName(name);

    private static FrameworkElement Remote()
    {
        var viewModel = new RemoteControlViewModel(new BroadcastSamples.Access(), _ => { }, Sample.Of<IPlatformInfo>());
        return DialogScreens.Take(new RemoteControlWindow(viewModel));
    }

    private static FrameworkElement Broadcast()
    {
        var viewModel = new BroadcastPagesViewModel(new BroadcastSamples.Access(), _ => { }, Sample.Of<IClipboardText>());
        return DialogScreens.Take(new BroadcastWindow(viewModel, _ => { }));
    }

    private static FrameworkElement Styles()
    {
        // Since 1.6.1 the WPF styles window keeps its own logic (transitions), as in main.
        var window = new BroadcastStyleWindow(new DesignSamples.Settings());
        return LibraryScreens.Take(window, 740 - TitleBar);
    }

    /// <summary>The announcements' transitions with «Elegante» worn and the two fades set (the same as the Mac's bench).</summary>
    private static FrameworkElement StylesTransitions()
    {
        var window = new BroadcastStyleWindow(new DesignSamples.Settings());
        Named<RadioButton>(window, "TabAnnouncements").IsChecked = true;
        Named<RadioButton>(window, "PartTransitions").IsChecked = true;
        Named<Panel>(window, "TransitionPresetPanel").Children.OfType<RadioButton>()
            .First(b => (string)b.Content == "Elegante")
            .RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Named<EcclesiaCast.App.Controls.NumericField>(window, "MediaSeconds").Value = 0.8;
        Named<EcclesiaCast.App.Controls.NumericField>(window, "OverlaySeconds").Value = 0.5;
        return LibraryScreens.Take(window, 740 - TitleBar);
    }

    private static FrameworkElement StylesSermons()
    {
        var window = new BroadcastStyleWindow(new DesignSamples.Settings());
        Named<RadioButton>(window, "TabSermons").IsChecked = true;
        return LibraryScreens.Take(window, 740 - TitleBar);
    }

    private static FrameworkElement Pixabay()
    {
        // The sample library never searches: the cards are added by hand.
        // «Agregar a» is bound to the sample library and shows «Fondos»;
        // before batch 18 the window read an empty program and the box was
        // drawn empty (the only change of this picture).
        var window = new PixabayWindow(new BroadcastSamples.Library(), Sample.Of<IShell>());
        Named<TextBox>(window, "QueryBox").Text = BroadcastSamples.Query;

        var viewModel = (PixabayViewModel)typeof(PixabayWindow)
            .GetField("_viewModel", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window)!;
        foreach (var hit in BroadcastSamples.Hits())
        {
            viewModel.Cards.Add(new PixabayCardViewModel(hit, hit.Id == BroadcastSamples.AlreadyHaveId)
            {
                IsSelected = hit.Id == BroadcastSamples.ChosenId,
            });
        }

        viewModel.HasMore = true;
        return LibraryScreens.Take(window, 760 - TitleBar);
    }
}
