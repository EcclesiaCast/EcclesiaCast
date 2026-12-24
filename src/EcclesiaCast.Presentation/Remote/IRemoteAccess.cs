using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.Presentation.Remote;

/// <summary>
/// What the phone and stream windows read from the local server: its
/// addresses and PINs, and changing a PIN. <see cref="RemoteControlServer"/>
/// is the real one; the screens benches and the tests give one written by
/// hand, so no port is opened to draw or test a window.
/// </summary>
public interface IRemoteAccess
{
    /// <summary>The phone's address on the local network.</summary>
    string Address { get; }

    /// <summary>The phone's PIN.</summary>
    string Pin { get; }

    /// <summary>The phone's address by the computer's name (http://PC.local:port).</summary>
    string NameAddress { get; }

    /// <summary>The page for OBS or vMix on this computer.</summary>
    string BroadcastAddress { get; }

    /// <summary>The page for OBS or vMix from another computer of the network (by name: it does not change).</summary>
    string NetworkBroadcastAddress => StreamAddressFor(OutputChannels.Path(OutputChannel.All), StreamHost.ByName);

    /// <summary>A streaming address (a path of the stream pages) for OBS or vMix wherever it runs.</summary>
    string StreamAddressFor(string path, StreamHost where);

    /// <summary>This computer has a number on a network to hand out.</summary>
    bool HasNetwork => true;

    /// <summary>The page of one layer of the stream.</summary>
    string BroadcastAddressFor(OutputChannel channel);

    /// <summary>A new PIN for the phone; returns it.</summary>
    string ChangePin();

    /// <summary>A new PIN for the OBS pages; returns it.</summary>
    string ChangeObsPin();
}
