using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using EcclesiaCast.App.Remote;
using EcclesiaCast.App.Services;
using QRCoder;
using Serilog;

namespace EcclesiaCast.App.Views;

/// <summary>
/// Shows how to reach the phone remote: a QR to scan, the address to type by
/// hand, and the PIN. Nothing here is secret beyond the PIN — the server only
/// listens on the local network.
/// </summary>
public partial class RemoteControlWindow : Window
{
    private readonly RemoteControlServer _server;
    private readonly Action<string> _pinChanged;
    private readonly Action<string> _musicianPinChanged;

    public RemoteControlWindow(
        RemoteControlServer server,
        Action<string> pinChanged,
        Action<string> musicianPinChanged)
    {
        InitializeComponent();
        _server = server;
        _pinChanged = pinChanged;
        _musicianPinChanged = musicianPinChanged;

        AddressBox.Text = server.Address;
        PinText.Text = server.Pin;
        MusicianPinText.Text = server.MusicianPin;
        UpdateMusicianAddresses();
        NameNote.Text =
            "Si el celular deja de encontrar la computadora (el router le cambió la dirección), volvé a escanear este código. " +
            $"También podés probar con el nombre de la PC: {server.NameAddress} (suele funcionar en iPhone y en Android recientes).";
        ShowQr(server.Address);
    }

    /// <summary>True when the operator asked to switch the remote off.</summary>
    public bool StopRequested { get; private set; }

    private void ShowQr(string address)
    {
        try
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
            QrImage.Source = bitmap;
        }

        catch (Exception ex)
        {
            // Without the code the address is still typeable, so this is not fatal.
            Log.Warning(ex, "No se pudo generar el código QR del control remoto");
            QrImage.Visibility = Visibility.Collapsed;
        }
    }

    private void UpdateMusicianAddresses()
    {
        var baseAddress = $"{_server.Address}/musicos?pin={_server.MusicianPin}";
        MusicianAddressBox.Text = baseAddress;
        DirectorAddressBox.Text = baseAddress + "&director=1";
    }

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        StopRequested = true;
        Close();
    }

    private void ChangePin_Click(object sender, RoutedEventArgs e)
    {
        var confirmed = Notice.Confirm(
            "Se genera un PIN nuevo. Los celulares que ya estaban conectados van a pedir el PIN nuevo.\n\n" +
            "Las direcciones de OBS y vMix no se tocan: tienen su propio PIN.",
            yes: "Cambiar el PIN",
            title: "Cambiar el PIN del celular");
        if (!confirmed)
            return;

        var pin = _server.ChangePin();
        _pinChanged(pin);
        PinText.Text = pin;
        UpdateMusicianAddresses();
    }

    private void ChangeMusicianPin_Click(object sender, RoutedEventArgs e)
    {
        var confirmed = Notice.Confirm(
            "Se genera un PIN nuevo para la vista privada de músicos. Las direcciones de celulares y OBS no se tocan.",
            yes: "Cambiar el PIN",
            title: "Cambiar el PIN de músicos");
        if (!confirmed)
            return;

        var pin = _server.ChangeMusicianPin();
        _musicianPinChanged(pin);
        MusicianPinText.Text = pin;
        UpdateMusicianAddresses();
    }

    private void Done_Click(object sender, RoutedEventArgs e) => Close();
}
