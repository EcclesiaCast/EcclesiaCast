using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Views;

/// <summary>
/// Shows how to reach the phone remote: a QR to scan, the address to type by
/// hand, and the PIN. Nothing here is secret beyond the PIN — the server only
/// listens on the local network. What it says and does is in
/// <see cref="RemoteControlViewModel"/>.
/// </summary>
public partial class RemoteControlWindow : Window
{
    private readonly RemoteControlViewModel _viewModel;

    public RemoteControlWindow(RemoteControlViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;

        AddressBox.Text = viewModel.Address;
        PinText.Text = viewModel.Pin;
        NameNote.Text = viewModel.NameNote;
        FirewallNote.Text = viewModel.NetworkNote;
        ShowQr(viewModel.QrPng);
    }

    /// <summary>True when the operator asked to switch the remote off.</summary>
    public bool StopRequested { get; private set; }

    private void ShowQr(byte[]? png)
    {
        // Without the code the address is still typeable, so this is not fatal.
        if (png is null)
        {
            QrImage.Visibility = Visibility.Collapsed;
            return;
        }

        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.StreamSource = new MemoryStream(png);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();
        bitmap.Freeze();
        QrImage.Source = bitmap;
    }

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        StopRequested = true;
        Close();
    }

    private void ChangePin_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.ChangePin())
            PinText.Text = _viewModel.Pin;
    }

    private void Done_Click(object sender, RoutedEventArgs e) => Close();
}
