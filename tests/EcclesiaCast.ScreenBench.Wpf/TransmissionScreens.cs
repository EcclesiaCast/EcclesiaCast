using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using EcclesiaCast.App.Views;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;
using QRCoder;
using Sample = EcclesiaCast.ScreenSamples.LibrarySamples.Sample;

namespace EcclesiaCast.ScreenBench.Wpf;

/// <summary>
/// The phone and stream windows (batch 18), as they are before batch 18
/// touches them: the windows still read a server, so they get one that is
/// never started (no port is opened) and the bench writes the sample
/// addresses and PIN into them by hand. Nothing here runs the dispatcher
/// (see Program.Main): the styles window builds its WebView2 on Loaded, and
/// Pixabay searches only when asked, and neither happens here.
/// </summary>
internal static class TransmissionScreens
{
    /// <summary>What the system's title bar takes from a window of fixed height.</summary>
    private const double TitleBar = 39;

    public static IEnumerable<(string Name, Func<FrameworkElement> Make, double Width)> All()
    {
        yield return ("celular", Remote, 460);
        yield return ("transmision-obs", Broadcast, 480);
        yield return ("transmision-estilos", Styles, 1120);
        yield return ("pixabay", Pixabay, 1040);
    }

    private static RemoteControlServer StoppedServer() => new(Sample.Of<IRemoteHost>());

    private static T Named<T>(Window window, string name) => (T)window.FindName(name);

    private static FrameworkElement Remote()
    {
        var window = new RemoteControlWindow(StoppedServer(), _ => { });
        Named<TextBox>(window, "AddressBox").Text = BroadcastSamples.Address;
        Named<TextBlock>(window, "PinText").Text = BroadcastSamples.Pin;
        Named<TextBlock>(window, "NameNote").Text =
            "Si el celular deja de encontrar la computadora (el router le cambió la dirección), volvé a escanear este código. " +
            $"También podés probar con el nombre de la PC: {BroadcastSamples.NameAddress} (suele funcionar en iPhone y en Android recientes).";
        Named<System.Windows.Controls.Image>(window, "QrImage").Source = Qr(BroadcastSamples.Address);
        return DialogScreens.Take(window);
    }

    /// <summary>The code of the sample address, made as the window makes it.</summary>
    private static BitmapImage Qr(string address)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(address, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(data).GetGraphic(10);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.StreamSource = new MemoryStream(png);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private static FrameworkElement Broadcast()
    {
        var window = new BroadcastWindow(StoppedServer(), _ => { }, _ => { });
        Named<TextBox>(window, "BroadcastBox").Text = BroadcastSamples.BroadcastAddress;
        Named<TextBlock>(window, "StableNote").Text =
            "Esta dirección no cambia al reiniciar la PC: se pega una sola vez en OBS o vMix. " +
            $"Si OBS está en otra PC de la red, usá esta: {BroadcastSamples.NetworkBroadcastAddress}";
        return DialogScreens.Take(window);
    }

    private static FrameworkElement Styles()
    {
        var window = new BroadcastStyleWindow(new BroadcastStyleViewModel(new DesignSamples.Settings(),Sample.Of<IColorPicker>()));
        return LibraryScreens.Take(window, 740 - TitleBar);
    }

    private static FrameworkElement Pixabay()
    {
        // The window still asks for the whole program; the parts it reads
        // here are set by hand, so an empty one (not even built) is enough.
        var main = (MainViewModel)RuntimeHelpers.GetUninitializedObject(typeof(MainViewModel));
        var window = new PixabayWindow(main);
        Named<TextBox>(window, "QueryBox").Text = BroadcastSamples.Query;
        var tabs = Named<ComboBox>(window, "TabCombo");
        tabs.ItemsSource = BroadcastSamples.MediaTabs();
        // WPF makes the rows of the list later, on the dispatcher, which never
        // runs here: the closed box is drawn empty.
        tabs.SelectedIndex = 0;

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
