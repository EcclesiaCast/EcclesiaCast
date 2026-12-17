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
        ShowGeneral();

        // 1.6.1: the first time after the update, what changed here.
        Loaded += (_, _) =>
        {
            if (_viewModel.TakeGeneralNotice() is { } notice)
                Notice.Show(notice.Text, notice.Title);
        };
    }

    /// <summary>Ticks the boxes of what goes out at the general address.</summary>
    private void ShowGeneral()
    {
        foreach (var box in GeneralPanel.Children.OfType<System.Windows.Controls.CheckBox>())
        {
            if (box.Tag is string name)
                box.IsChecked = _viewModel.IsInGeneral(name);
        }
    }

    /// <summary>A box of «Qué sale en esta dirección»: saved at once, OBS shows it on its next poll.</summary>
    private void General_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.CheckBox { Tag: string name } box)
            _viewModel.SetInGeneral(name, box.IsChecked == true);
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
