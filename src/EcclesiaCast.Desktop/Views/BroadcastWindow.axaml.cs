using Avalonia.Controls;
using Avalonia.Interactivity;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// «Transmisión → Salida para OBS o vMix…», as <c>BroadcastWindow</c> of WPF:
/// the addresses of the stream's pages, to paste into OBS or vMix, and the
/// shape of the stream. What it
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
        ShowAddresses();
        ShowShape();

        // «Qué sale en esta dirección»: what was chosen before.
        foreach (var box in GeneralPanel.Children.OfType<CheckBox>())
        {
            if (box.Tag is string name)
                box.IsChecked = viewModel.IsInGeneral(name);
        }

        // Never taller than the screen: what does not fit scrolls.
        Opened += (_, _) =>
        {
            if (Screens.ScreenFromWindow(this) is { } screen)
            {
                MaxHeight = BibleFormatHelpWindow.HeightLimit(
                    double.PositiveInfinity, screen.WorkingArea.Height, screen.Scaling);
            }
        };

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

    /// <summary>Marks the shape of the stream and says what size OBS has to give the page.</summary>
    private void ShowShape()
    {
        var vertical = BroadcastShapeSettings.IsVertical;
        HorizontalShape.IsChecked = !vertical;
        VerticalShape.IsChecked = vertical;
        ObsSizeText.Text = CommandKey.Text(vertical
            ? Textos.Transmision_Salida_ObsVertical
            : Textos.Transmision_Salida_ObsHorizontal);
    }

    /// <summary>Horizontal or vertical: saved at once; OBS and the TRANSMISIÓN view take it on their next poll.</summary>
    private void Shape_Click(object? sender, RoutedEventArgs e)
    {
        _viewModel.SetVertical(VerticalShape.IsChecked == true);
        ShowShape();
    }

    private void ShowAddresses()
    {
        var path = OutputChannels.Path(OutputChannel.All);
        BroadcastBox.Text = _viewModel.AddressFor(path, StreamHost.ThisPc);
        NameBox.Text = _viewModel.AddressFor(path, StreamHost.ByName);
        IpBox.Text = _viewModel.AddressFor(path, StreamHost.ByIp);

        // With no network there is no number to hand out, nor to choose.
        IpPanel.IsVisible = IpTarget.IsVisible = _viewModel.HasNetwork;
        if (!IpTarget.IsVisible && IpTarget.IsChecked == true)
            ThisPcTarget.IsChecked = true;

        ScreenBox.Text = _viewModel.AddressFor(StreamAddress.ScreenPath, Target);
        ClearReports();
    }

    private void ClearReports()
    {
        _viewModel.ClearCopied();
        AddressCopied.Text = ScreenCopied.Text = string.Empty;
    }

    /// <summary>Where OBS is, for the full screen and the layer buttons.</summary>
    private StreamHost Target =>
        NameTarget.IsChecked == true ? StreamHost.ByName
        : IpTarget.IsChecked == true ? StreamHost.ByIp
        : StreamHost.ThisPc;

    private void Target_Click(object? sender, RoutedEventArgs e) => ShowAddresses();

    /// <summary>Copies the address of the page of one channel of the stream (the button names it).</summary>
    private void CopyChannel_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: string name })
            _viewModel.CopyChannel(name, Target);
    }

    /// <summary>The «Copiar» next to an address: the button names the box.</summary>
    private void CopyAddress_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { Tag: string name } || this.FindControl<TextBox>(name) is not { } box)
            return;

        ClearReports();
        (box == ScreenBox ? ScreenCopied : AddressCopied).Text = _viewModel.CopyAddress(box.Text ?? string.Empty);
    }

    private void ChangeObsPin_Click(object? sender, RoutedEventArgs e)
    {
        if (!_viewModel.ChangeObsPin())
            return;

        // Showing the addresses again forgets what was said: say it after.
        var done = _viewModel.CopiedMessage;
        ShowAddresses();
        _viewModel.CopiedMessage = done;
    }

    private void EditStyles_Click(object? sender, RoutedEventArgs e) => _editStyles();

    private void Done_Click(object? sender, RoutedEventArgs e) => Close();
}
