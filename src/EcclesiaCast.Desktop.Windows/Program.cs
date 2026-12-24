using EcclesiaCast.Desktop.Windows.Web;
using EcclesiaCast.Platform.Windows;
using EcclesiaCast.Platform.Windows.Listening;

namespace EcclesiaCast.Desktop.Windows;

/// <summary>The Avalonia program on Windows: Desktop's, with the parts only Windows has.</summary>
internal static class Program
{
    [STAThread]
    public static int Main(string[] args) =>
        EcclesiaCast.Desktop.Program.Run(args, new SystemParts
        {
            Web = new WebView2Factory(DesktopPlatform.SystemPaths.DataFolder),
            Documents = new WindowsPdfRenderer(),
            Decks = new PowerPointConverter(),
            NowPlaying = new WindowsNowPlaying(),
            WindowCapture = () => new WindowsWindowCapture(),
            Listening = new SongListening(
                new WindowsSoundInput(), new SpeechEarModel(), dispatcher => new SongListener(dispatcher)),
            Thumbnails = paths => new WindowsThumbnailer(paths),
            ProgramVolume = new WindowsProgramVolume(),
            SoundOutputs = new SoundOutputWatch(AudioEndpointWatcher.Start, AudioEndpointWatcher.Stop),
            LibraryLock = LibraryMutex.TryTake,
        });
}
