using Avalonia.Controls;
using Avalonia.Interactivity;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// «Transmisión → Salida para OBS o vMix…», as <c>BroadcastWindow</c> of WPF:
/// the addresses of the stream's layers, to paste into OBS or vMix. What it
/// says and does is in <see cref="BroadcastPagesViewModel"/>; «Editar los
/// estilos…» opens the styles over this window (whoever opened it says how).
/// </summary>
public sealed partial class BroadcastWindow : Window
{
    private readonly BroadcastPagesViewModel _viewModel;
    private readonly Action _editStyles;

    public BroadcastWindow(BroadcastPagesViewModel viewModel, Action editStyles)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _editStyles = editStyles;
        DataContext = viewModel;
    }

    private void CopyBroadcast_Click(object? sender, RoutedEventArgs e) => _viewModel.CopyBroadcast();

    /// <summary>Copies the address of the page of one channel of the stream (the button names it).</summary>
    private void CopyChannel_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: string name })
            _viewModel.CopyChannel(name);
    }

    private void ChangeObsPin_Click(object? sender, RoutedEventArgs e) => _viewModel.ChangeObsPin();

    private void EditStyles_Click(object? sender, RoutedEventArgs e) => _editStyles();

    private void Done_Click(object? sender, RoutedEventArgs e) => Close();
}
