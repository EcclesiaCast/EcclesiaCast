using Avalonia.Controls;
using Avalonia.Interactivity;
using EcclesiaCast.Presentation.Services;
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

        // «Qué sale en esta dirección»: what was chosen before.
        foreach (var box in GeneralPanel.Children.OfType<CheckBox>())
        {
            if (box.Tag is string name)
                box.IsChecked = viewModel.IsInGeneral(name);
        }

        // 1.6.1: the first time after the update, what changed here.
        Opened += (_, _) =>
        {
            if (_viewModel.TakeGeneralNotice() is { } notice)
                Notice.Show(notice.Text, notice.Title);
        };
    }

    /// <summary>A box of «Qué sale en esta dirección»: saved at once, OBS shows it on its next poll.</summary>
    private void General_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { Tag: string name } box)
            _viewModel.SetInGeneral(name, box.IsChecked == true);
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
