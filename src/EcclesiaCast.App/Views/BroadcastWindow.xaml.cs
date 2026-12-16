using System.Windows;
using EcclesiaCast.App.Remote;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Remote;
using Serilog;

namespace EcclesiaCast.App.Views;

/// <summary>
/// «Transmisión → Salida para OBS o vMix…»: the addresses of the stream's
/// layers, to paste into OBS or vMix.
/// </summary>
public partial class BroadcastWindow : Window
{
    private readonly RemoteControlServer _server;
    private readonly ISettingsStore _settings;

    private readonly Action<string> _obsPinChanged;

    public BroadcastWindow(RemoteControlServer server, ISettingsStore settings, Action<string> obsPinChanged)
    {
        InitializeComponent();
        _server = server;
        _settings = settings;
        _obsPinChanged = obsPinChanged;
        ShowAddresses();
        ShowGeneral();
        ShowShape();

        // 1.6.1: the first time after the update, what changed here.
        Loaded += (_, _) =>
        {
            if (OneTimeNotice.ShouldShow(_settings, GeneralOutput.NoticeSeenKey))
            {
                Notice.Show(
                    "Ahora podés elegir qué sale en la dirección general (/salida): la Biblia, las canciones, " +
                    "los sermones, los anuncios y las placas. Se marca acá mismo, en «Qué sale en esta dirección», " +
                    "y no hace falta pegar una dirección para cada cosa. Por defecto sale todo, como antes.\n\n" +
                    "Las direcciones separadas siguen funcionando igual. Los sermones tienen la suya " +
                    "(/salida/sermones) y su propio estilo en «Editar los estilos…».",
                    "Novedades de la salida para OBS o vMix");
            }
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
        BroadcastShapeSettings.Set(VerticalShape.IsChecked == true, _settings);
        ShowShape();
    }

    /// <summary>Ticks the boxes of what goes out at the general address.</summary>
    private void ShowGeneral()
    {
        var general = GeneralOutputSettings.Current;
        foreach (var box in GeneralPanel.Children.OfType<System.Windows.Controls.CheckBox>())
        {
            if (box.Tag is string name && Enum.TryParse<OutputChannel>(name, out var kind))
                box.IsChecked = general.Includes(kind);
        }
    }

    /// <summary>A box of «Qué sale en esta dirección»: saved at once, OBS shows it on its next poll.</summary>
    private void General_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.CheckBox { Tag: string name } box
            || !Enum.TryParse<OutputChannel>(name, out var kind))
            return;

        GeneralOutputSettings.Set(GeneralOutputSettings.Current.With(kind, box.IsChecked == true), _settings);
    }

    private void ShowAddresses()
    {
        var server = _server;
        BroadcastBox.Text = server.BroadcastAddress;
        StableNote.Text =
            "Esta dirección no cambia al reiniciar la PC: se pega una sola vez en OBS o vMix. " +
            $"Si OBS está en otra PC de la red, usá esta: {server.NetworkBroadcastAddress}";
    }

    /// <summary>Copies the address of the page of one channel of the stream (the button names it).</summary>
    private void CopyChannel_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string name }
            || !Enum.TryParse<OutputChannel>(name, out var channel))
            return;

        try
        {
            Clipboard.SetText(_server.BroadcastAddressFor(channel));
            ChannelCopied.Text = "✓ Copiada. Pegala en un «Browser Source» nuevo de OBS.";
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo copiar la dirección del canal {Channel}", name);
            ChannelCopied.Text = "No se pudo copiar ahora: probá de nuevo.";
        }
    }

    private void CopyBroadcast_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(BroadcastBox.Text);
        }
        catch (Exception ex)
        {
            // El portapapeles lo puede tener tomado otro programa.
            Log.Debug(ex, "No se pudo copiar la dirección de transmisión");
        }
    }

    private void ChangeObsPin_Click(object sender, RoutedEventArgs e)
    {
        var confirmed = Notice.Confirm(
            "Se genera un PIN nuevo para OBS y vMix. Las direcciones que ya pegaste dejan de funcionar " +
            "hasta que copies las nuevas.\n\nEl PIN del celular no cambia.",
            yes: "Cambiar el PIN de OBS",
            title: "Cambiar el PIN de OBS");
        if (!confirmed)
            return;

        _obsPinChanged(_server.ChangeObsPin());
        ShowAddresses();
        ChannelCopied.Text = "✓ PIN de OBS cambiado. Copiá las direcciones nuevas.";
    }

    private void EditStyles_Click(object sender, RoutedEventArgs e) =>
        new BroadcastStyleWindow(_settings) { Owner = this }.ShowDialog();

    private void Done_Click(object sender, RoutedEventArgs e) => Close();
}
