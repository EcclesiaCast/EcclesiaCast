using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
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

    public static string WindowsNetworkNote =>
        Textos.Remoto_Ventana_PermisoWindows;

    public static string MacNetworkNote =>
        Textos.Remoto_Ventana_PermisoMac;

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
        string.Format(KeyNames.Text(_system, Textos.Remoto_Ventana_NotaNombre), _access.NameAddress);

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
            Textos.Remoto_Ventana_PinNuevo,
            yes: Textos.Remoto_Ventana_CambiarPin,
            title: Textos.Remoto_Ventana_CambiarPinCelular);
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
