using System.Collections.ObjectModel;
using System.ComponentModel;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Services;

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

        public string StreamAddressFor(string path, StreamHost where) =>
            StreamAddress.Build(where, "IGLESIA-PC", "192.168.0.25", 8090, path, ObsPin);

        public string BroadcastAddressFor(OutputChannel channel) =>
            BroadcastSamples.BroadcastAddressFor(channel).Replace(BroadcastSamples.ObsPin, ObsPin);

        public string ChangePin() => Pin = "5930";

        public string ChangeObsPin() => ObsPin = "2648";

        /// <summary>False is a computer with no network: there is no number to hand out.</summary>
        public bool HasNetwork { get; set; } = true;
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

    /// <summary>
    /// The media library as the Pixabay window reads it, written by hand: every
    /// search answers <see cref="Hits"/> (or what the test says) and nothing
    /// reaches the internet. It writes down what was searched and downloaded.
    /// </summary>
    public sealed class Library : IPixabayLibrary
    {
        private string _selectedMediaTab = "Fondos";

        public event PropertyChangedEventHandler? PropertyChanged;

        public ObservableCollection<string> MediaTabs { get; } = new(BroadcastSamples.MediaTabs());

        public string SelectedMediaTab
        {
            get => _selectedMediaTab;
            set
            {
                _selectedMediaTab = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedMediaTab)));
            }
        }

        /// <summary>What a search answers; by default, <see cref="Hits"/> with more pages to ask for.</summary>
        public Func<string, bool, int, Task<PixabayPage>> Answer { get; set; } =
            (_, _, _) => Task.FromResult(new PixabayPage(Hits(), HasMore: true));

        public List<(string Query, bool Photos, int Page)> Searched { get; } = [];

        public List<(IReadOnlyList<PixabayHit> Hits, string Query, string Tab)> Added { get; } = [];

        public Task<PixabayPage> SearchPixabayAsync(string query, bool photos, int page, CancellationToken cancel)
        {
            Searched.Add((query, photos, page));
            return Answer(query, photos, page);
        }

        public bool HasMediaFile(string path) => path == AlreadyHaveId.ToString();

        public string PixabayFilePath(PixabayHit hit, string query) => hit.Id.ToString();

        public Task<(int Added, int Failed)> AddPixabayAsync(
            IReadOnlyList<PixabayHit> hits, string query, IProgress<string> progress, CancellationToken cancel)
        {
            Added.Add((hits, query, SelectedMediaTab));
            return Task.FromResult((hits.Count, 0));
        }
    }
}
