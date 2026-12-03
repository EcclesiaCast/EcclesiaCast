using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Presentation.Remote;

namespace EcclesiaCast.ScreenSamples;

/// <summary>
/// The sample data of the phone and stream windows (batch 18): addresses and
/// PINs written by hand, so no server is started (no port is opened) and the
/// pictures are the same on every computer; and Pixabay results whose small
/// pictures are a file of the disk, never an address of internet. The two
/// screen benches compile this same file.
/// </summary>
internal static class BroadcastSamples
{
    public const string Address = "http://192.168.0.25:8090";
    public const string Pin = "4821";
    public const string NameAddress = "http://IGLESIA-PC.local:8090";
    public const string ObsPin = "7315";
    public const string BroadcastAddress = "http://localhost:8090/salida?pin=" + ObsPin;
    public const string NetworkBroadcastAddress = "http://IGLESIA-PC:8090/salida?pin=" + ObsPin;

    public static string BroadcastAddressFor(OutputChannel channel) =>
        $"http://localhost:8090{OutputChannels.Path(channel)}?pin={ObsPin}";

    /// <summary>The server as the windows read it, written by hand: nothing listens.</summary>
    public sealed class Access : IRemoteAccess
    {
        public string Address => BroadcastSamples.Address;

        public string Pin { get; private set; } = BroadcastSamples.Pin;

        public string NameAddress => BroadcastSamples.NameAddress;

        public string ObsPin { get; private set; } = BroadcastSamples.ObsPin;

        public string BroadcastAddress => BroadcastSamples.BroadcastAddress.Replace(BroadcastSamples.ObsPin, ObsPin);

        public string NetworkBroadcastAddress =>
            BroadcastSamples.NetworkBroadcastAddress.Replace(BroadcastSamples.ObsPin, ObsPin);

        public string BroadcastAddressFor(OutputChannel channel) =>
            BroadcastSamples.BroadcastAddressFor(channel).Replace(BroadcastSamples.ObsPin, ObsPin);

        public string ChangePin() => Pin = "5930";

        public string ChangeObsPin() => ObsPin = "2648";
    }

    /// <summary>What was typed in the search box of the Pixabay window.</summary>
    public const string Query = "cruz";

    /// <summary>The media tabs of the sample library.</summary>
    public static IReadOnlyList<string> MediaTabs() => ["Fondos", "Anuncios", "Videos de alabanza"];

    /// <summary>
    /// Four results: a video, a longer one already in the library, a photo and
    /// a video without author. Their small picture is <see cref="DesignSamples.Picture"/>.
    /// </summary>
    public static IReadOnlyList<PixabayHit> Hits()
    {
        var picture = DesignSamples.Picture();
        return
        [
            new PixabayHit(1, "video", 1920, 1080, 12, picture, "Mabel Amber", null, null, null),
            new PixabayHit(2, "video", 3840, 2160, 75, picture, "Gerd Altmann", null, null, null),
            new PixabayHit(3, "foto", 1920, 1280, 0, picture, "Pexels", null, null, null),
            new PixabayHit(4, "video", 1280, 720, 8, picture, null, null, null, null),
        ];
    }

    /// <summary>Which of <see cref="Hits"/> is already in the library, and which one is chosen.</summary>
    public const long AlreadyHaveId = 2;
    public const long ChosenId = 1;
}
