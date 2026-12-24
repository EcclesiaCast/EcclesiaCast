using System.Windows;
using System.Windows.Controls;
using EcclesiaCast.Core.Remote;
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
        MaxHeight = SystemParameters.WorkArea.Height;
        _viewModel = viewModel;
        _editStyles = editStyles;
        ShowAddresses();
        ShowGeneral();
        ShowShape();

        // 1.6.1: the first time after the update, what changed here.
        Loaded += (_, _) =>
        {
            if (_viewModel.TakeGeneralNotice() is { } notice)
                Notice.Show(notice.Text, notice.Title);
        };
    }

    /// <summary>Marks the shape of the stream and says what size OBS has to give the page.</summary>
    private void ShowShape()
    {
        var vertical = BroadcastShapeSettings.IsVertical;
        HorizontalShape.IsChecked = !vertical;
        VerticalShape.IsChecked = vertical;
        ObsSizeText.Text = vertical
            ? "En OBS: Fuentes → ➕ → Navegador, pegá la dirección, ancho 1080 y alto 1920, y poné esa fuente arriba de la cámara. "
              + "La escena (Ajustes → Video) también va en 1080×1920. Si la fuente queda en 1920×1080, la letra sale en una franja vertical en el medio."
            : "En OBS: Fuentes → ➕ → Navegador, pegá la dirección, ancho 1920 y alto 1080, y poné esa fuente arriba de la cámara.";
    }

    /// <summary>Horizontal or vertical: saved at once; OBS and the TRANSMISIÓN view take it on their next poll.</summary>
    private void Shape_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.SetVertical(VerticalShape.IsChecked == true);
        ShowShape();
    }

    /// <summary>Ticks the boxes of what goes out at the general address.</summary>
    private void ShowGeneral()
    {
        foreach (var box in GeneralPanel.Children.OfType<CheckBox>())
        {
            if (box.Tag is string name)
                box.IsChecked = _viewModel.IsInGeneral(name);
        }
    }

    /// <summary>A box of «Qué sale en esta dirección»: saved at once, OBS shows it on its next poll.</summary>
    private void General_Click(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { Tag: string name } box)
            _viewModel.SetInGeneral(name, box.IsChecked == true);
    }

    private void ShowAddresses()
    {
        var path = OutputChannels.Path(OutputChannel.All);
        BroadcastBox.Text = _viewModel.AddressFor(path, StreamHost.ThisPc);
        NameBox.Text = _viewModel.AddressFor(path, StreamHost.ByName);
        IpBox.Text = _viewModel.AddressFor(path, StreamHost.ByIp);

        // With no network there is no number to hand out.
        IpPanel.Visibility = IpTarget.Visibility = _viewModel.HasNetwork ? Visibility.Visible : Visibility.Collapsed;

        ScreenBox.Text = _viewModel.AddressFor(StreamAddress.ScreenPath, Target);
        ClearReports();
    }

    private void ClearReports()
    {
        _viewModel.ClearCopied();
        AddressCopied.Text = ScreenCopied.Text = ChannelCopied.Text = string.Empty;
    }

    /// <summary>Where OBS is, for the full screen and the layer buttons.</summary>
    private StreamHost Target =>
        NameTarget.IsChecked == true ? StreamHost.ByName
        : IpTarget.IsChecked == true ? StreamHost.ByIp
        : StreamHost.ThisPc;

    private void Target_Click(object sender, RoutedEventArgs e) => ShowAddresses();

    /// <summary>Copies the address of the page of one channel of the stream (the button names it).</summary>
    private void CopyChannel_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string name })
            return;

        _viewModel.CopyChannel(name, Target);
        ChannelCopied.Text = _viewModel.CopiedMessage;
    }

    /// <summary>The «Copiar» next to an address: the button names the box.</summary>
    private void CopyAddress_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string name } || FindName(name) is not TextBox box)
            return;

        ClearReports();
        (box == ScreenBox ? ScreenCopied : AddressCopied).Text = _viewModel.CopyAddress(box.Text);
    }

    private void ChangeObsPin_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.ChangeObsPin())
            return;

        var done = _viewModel.CopiedMessage;
        ShowAddresses();
        ChannelCopied.Text = done;
    }

    private void EditStyles_Click(object sender, RoutedEventArgs e) => _editStyles(this);

    private void Done_Click(object sender, RoutedEventArgs e) => Close();
}
