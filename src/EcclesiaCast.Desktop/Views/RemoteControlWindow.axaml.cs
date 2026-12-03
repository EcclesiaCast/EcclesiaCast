using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// «Controlar desde el celular», as <c>RemoteControlWindow</c> of WPF: a QR
/// to scan, the address to type by hand and the PIN, which can be changed.
/// What it says and does is in <see cref="RemoteControlViewModel"/>. Esc does
/// nothing, as in WPF (it has no cancel button).
/// </summary>
public sealed partial class RemoteControlWindow : Window
{
    private readonly RemoteControlViewModel _viewModel;

    public RemoteControlWindow(RemoteControlViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        // Without the code the address is still typeable.
        if (viewModel.QrPng is { } png)
        {
            using var stream = new MemoryStream(png);
            QrImage.Source = new Bitmap(stream);
        }
        else
        {
            QrImage.IsVisible = false;
        }
    }

    /// <summary>True when the operator asked to switch the remote off.</summary>
    public bool StopRequested { get; private set; }

    private void Stop_Click(object? sender, RoutedEventArgs e)
    {
        StopRequested = true;
        Close();
    }

    private void ChangePin_Click(object? sender, RoutedEventArgs e) => _viewModel.ChangePin();

    private void Done_Click(object? sender, RoutedEventArgs e) => Close();
}
