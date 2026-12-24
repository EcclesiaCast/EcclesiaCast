using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// Backs «Transmisión → Salida para OBS o vMix…»: the address of the page for
/// OBS, the note that it does not change, copying it and the address of each
/// layer, and changing the PIN of OBS. The window only shows what is here.
/// </summary>
public sealed partial class BroadcastPagesViewModel : ObservableObject
{
    private readonly IRemoteAccess _access;
    private readonly Action<string> _obsPinChanged;
    private readonly IClipboardText _clipboard;

    /// <param name="system">Whose words the notes use («la PC» or «la Mac»); Windows when not said.</param>
    public BroadcastPagesViewModel(
        IRemoteAccess access, Action<string> obsPinChanged, IClipboardText clipboard,
        PlatformSystem system = PlatformSystem.Windows)
    {
        _access = access;
        _obsPinChanged = obsPinChanged;
        _clipboard = clipboard;
        _system = system;
        _broadcastAddress = access.BroadcastAddress;
        _stableNote = StableNoteFor(access, system);
    }

    private readonly PlatformSystem _system;

    /// <summary>The page with every layer, to paste in OBS or vMix.</summary>
    [ObservableProperty]
    private string _broadcastAddress;

    /// <summary>That the address does not change, and the one to use from another computer.</summary>
    [ObservableProperty]
    private string _stableNote;

    /// <summary>The line under the layer buttons: what was copied, or that it could not be.</summary>
    [ObservableProperty]
    private string _copiedMessage = string.Empty;

    /// <summary>The note, with the system's words; the address (with the computer's name) as it is.</summary>
    private static string StableNoteFor(IRemoteAccess access, PlatformSystem system) =>
        KeyNames.Text(system,
            "Esta dirección no cambia al reiniciar la PC: se pega una sola vez en OBS o vMix. " +
            "Si OBS está en otra PC de la red, usá esta: ") + access.NetworkBroadcastAddress;

    /// <summary>«Copiar la dirección». If the clipboard is taken nothing is said, as before.</summary>
    public void CopyBroadcast()
    {
        try
        {
            _clipboard.SetText(BroadcastAddress);
        }
        catch (Exception ex)
        {
            // The clipboard may be held by another program.
            Log.Debug(ex, "No se pudo copiar la dirección de transmisión");
        }
    }

    /// <summary>«Copiar: Biblia», «Canciones» or «Anuncios»: the page of that layer (the button gives its name).</summary>
    /// <param name="where">Where OBS runs: it decides the host of the address.</param>
    public void CopyChannel(string channelName, StreamHost where = StreamHost.ThisPc)
    {
        if (!Enum.TryParse<OutputChannel>(channelName, out var channel))
            return;

        try
        {
            _clipboard.SetText(where == StreamHost.ThisPc
                ? _access.BroadcastAddressFor(channel)
                : _access.StreamAddressFor(OutputChannels.Path(channel), where));
            CopiedMessage = "✓ Copiada. Pegala en un «Browser Source» nuevo de OBS.";
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo copiar la dirección del canal {Channel}", channelName);
            CopiedMessage = NotCopied;
        }
    }

    private const string NotCopied = "No se pudo copiar ahora: probá de nuevo.";

    /// <summary>The address of a page of the stream for OBS wherever it runs.</summary>
    public string AddressFor(string path, StreamHost where) => _access.StreamAddressFor(path, where);

    /// <summary>There is an IP number to hand out.</summary>
    public bool HasNetwork => _access.HasNetwork;

    /// <summary>Copies an address as it is; returns what to say beside its button.</summary>
    public string CopyAddress(string address)
    {
        try
        {
            _clipboard.SetText(address);
            return "✓ Copiada.";
        }
        catch (Exception ex)
        {
            // The clipboard may be held by another program.
            Log.Debug(ex, "No se pudo copiar la dirección de transmisión");
            return NotCopied;
        }
    }

    /// <summary>Forgets what was said about the layers, when another address is copied or another place chosen.</summary>
    public void ClearCopied() => CopiedMessage = string.Empty;

    /// <summary>Horizontal or vertical: saved at once; OBS takes it on its next poll.</summary>
    public void SetVertical(bool vertical)
    {
        if (Settings is not null)
            BroadcastShapeSettings.Set(vertical, Settings);
    }

    /// <summary>
    /// «Cambiar el PIN de OBS»: asks first; a new PIN is made and kept
    /// (obsPinChanged), and the addresses are shown again. False when the
    /// operator said no.
    /// </summary>
    public bool ChangeObsPin()
    {
        var confirmed = Notice.Confirm(
            "Se genera un PIN nuevo para OBS y vMix. Las direcciones que ya pegaste dejan de funcionar " +
            "hasta que copies las nuevas.\n\nEl PIN del celular no cambia.",
            yes: "Cambiar el PIN de OBS",
            title: "Cambiar el PIN de OBS");
        if (!confirmed)
            return false;

        _obsPinChanged(_access.ChangeObsPin());
        BroadcastAddress = _access.BroadcastAddress;
        StableNote = StableNoteFor(_access, _system);
        CopiedMessage = "✓ PIN de OBS cambiado. Copiá las direcciones nuevas.";
        return true;
    }

    /// <summary>
    /// Whether the layer named <paramref name="channelName"/> goes out at the
    /// general address (a box of «Qué sale en esta dirección»).
    /// </summary>
    public bool IsInGeneral(string channelName) =>
        Enum.TryParse<OutputChannel>(channelName, out var kind) && GeneralOutputSettings.Current.Includes(kind);

    /// <summary>
    /// A box of «Qué sale en esta dirección»: saved at once, OBS shows it on
    /// its next poll. Without settings (the screen samples) nothing changes.
    /// </summary>
    public void SetInGeneral(string channelName, bool included)
    {
        if (Settings is not null && Enum.TryParse<OutputChannel>(channelName, out var kind))
            GeneralOutputSettings.Set(GeneralOutputSettings.Current.With(kind, included), Settings);
    }

    /// <summary>
    /// 1.6.1: the first time the window opens after the update, what changed
    /// here (null every other time). Taking it marks it as seen.
    /// </summary>
    public (string Text, string Title)? TakeGeneralNotice() =>
        Settings is not null && OneTimeNotice.ShouldShow(Settings, GeneralOutput.NoticeSeenKey)
            ? (Textos.Transmision_Salida_NovedadGeneral, Textos.Transmision_Salida_NovedadGeneralTitulo)
            : null;

    /// <summary>Where «Qué sale en esta dirección» is kept; the program always sets it.</summary>
    public ISettingsStore? Settings { get; init; }
}
