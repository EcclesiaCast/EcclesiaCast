using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Services;
using QRCoder;
using Serilog;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// Backs «Controlar desde el celular»: the address and the QR code to reach
/// the phone remote, its PIN, the notes under them and changing the PIN. The
/// window only shows what is here; turning the control off is its answer.
/// </summary>
public sealed partial class RemoteControlViewModel : ObservableObject
{
    private readonly IRemoteAccess _access;
    private readonly Action<string> _pinChanged;

    public RemoteControlViewModel(IRemoteAccess access, Action<string> pinChanged, IPlatformInfo platform)
    {
        _access = access;
        _pinChanged = pinChanged;
        _pin = access.Pin;
        _system = platform.System;
        NetworkNote = platform.System == PlatformSystem.Mac ? MacNetworkNote : WindowsNetworkNote;
        QrPng = QrCode(access.Address);
    }

    public const string WindowsNetworkNote =
        "La primera vez, Windows puede preguntar si permitís que EcclesiaCast use la red: aceptá para redes privadas.";

    public const string MacNetworkNote =
        "La primera vez, la Mac puede preguntar si permitís que EcclesiaCast reciba conexiones: tocá «Permitir».";

    /// <summary>What the phone types in its browser.</summary>
    public string Address => _access.Address;

    /// <summary>The PIN the phone asks for, once per phone.</summary>
    [ObservableProperty]
    private string _pin;

    private readonly PlatformSystem _system;

    /// <summary>
    /// What to do when the phone stops finding the computer. Only the words
    /// go through <see cref="KeyNames"/> («la PC» is «la Mac» there), never
    /// the address, which carries the computer's own name.
    /// </summary>
    public string NameNote =>
        "Si el celular deja de encontrar la computadora (el router le cambió la dirección), volvé a escanear este código. " +
        KeyNames.Text(_system, "También podés probar con el nombre de la PC: ") + _access.NameAddress +
        " (suele funcionar en iPhone y en Android recientes).";

    /// <summary>What the system may ask the first time, said as each system says it.</summary>
    public string NetworkNote { get; }

    /// <summary>The QR code of <see cref="Address"/> as a PNG, or null when it could not be made (the address is still typeable).</summary>
    public byte[]? QrPng { get; }

    /// <summary>
    /// «Cambiar el PIN»: asks first; a new PIN is made, kept (pinChanged)
    /// and shown. False when the operator said no.
    /// </summary>
    public bool ChangePin()
    {
        var confirmed = Notice.Confirm(
            "Se genera un PIN nuevo. Los celulares que ya estaban conectados van a pedir el PIN nuevo.\n\n" +
            "Las direcciones de OBS y vMix no se tocan: tienen su propio PIN.",
            yes: "Cambiar el PIN",
            title: "Cambiar el PIN del celular");
        if (!confirmed)
            return false;

        var pin = _access.ChangePin();
        _pinChanged(pin);
        Pin = pin;
        return true;
    }

    /// <summary>The QR code of <paramref name="text"/> as a PNG (10 pixels a module), or null if it could not be made.</summary>
    public static byte[]? QrCode(string text)
    {
        try
        {
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
            return new PngByteQRCode(data).GetGraphic(10);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo generar el código QR del control remoto");
            return null;
        }
    }
}
