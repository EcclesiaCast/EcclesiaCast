using System.Windows;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Views;

/// <summary>
/// «Transmisión → Salida para OBS o vMix…»: the addresses of the stream's
/// layers, to paste into OBS or vMix. What it says and does is in
/// <see cref="BroadcastPagesViewModel"/>.
/// </summary>
public partial class BroadcastWindow : Window
{
    private readonly BroadcastPagesViewModel _viewModel;
    private readonly Action<Window> _editStyles;

    public BroadcastWindow(BroadcastPagesViewModel viewModel, Action<Window> editStyles)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _editStyles = editStyles;
        ShowState();
    }

    private void ShowState()
    {
        BroadcastBox.Text = _viewModel.BroadcastAddress;
        StableNote.Text = _viewModel.StableNote;
        ChannelCopied.Text = _viewModel.CopiedMessage;
    }

    /// <summary>Copies the address of the page of one channel of the stream (the button names it).</summary>
    private void CopyChannel_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string name })
            _viewModel.CopyChannel(name);
        ShowState();
    }

    private void CopyBroadcast_Click(object sender, RoutedEventArgs e) => _viewModel.CopyBroadcast();

    private void ChangeObsPin_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.ChangeObsPin())
            ShowState();
    }

    private void EditStyles_Click(object sender, RoutedEventArgs e) => _editStyles(this);

    private void Done_Click(object sender, RoutedEventArgs e) => Close();
}
