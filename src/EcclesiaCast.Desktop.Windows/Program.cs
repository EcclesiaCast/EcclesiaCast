using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Windows.Web;
using EcclesiaCast.Platform.Windows;
using EcclesiaCast.Platform.Windows.Listening;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Windows;

/// <summary>The Avalonia program on Windows: Desktop's, with the parts only Windows has.</summary>
internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Before anything asks for a folder: a test edition that cannot use its
        // own only says so (no part below may look at the real one).
        TestEdition.Start();
        return EcclesiaCast.Desktop.Program.Run(args,
            TestEdition.Refusal is null ? Parts() : SystemParts.None);
    }

    private static SystemParts Parts() =>
        new()
        {
            ScreenName = WindowsScreenNames.At,
            NoticeSound = kind => WindowsSounds.Notice(kind == NoticeKind.Error, kind == NoticeKind.Warning),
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
            // A test edition never looks for updates: it would install the church's program.
            Installer = TestEdition.IsTest ? null : new ProcessInstallerLauncher(),
            InstallerChoices = new WindowsInstallerSettings(),
            BringOtherCopy = first => BringToFront(first, TestEdition.IsTest),
        };

    /// <summary>
    /// The copy that has this library: ours by the number it wrote, or else the
    /// WPF program, which writes none (only when there is just one, so another
    /// library's window is not brought up). A test edition never looks for it.
    /// </summary>
    private static bool BringToFront(int? first, bool testEdition)
    {
        using var me = System.Diagnostics.Process.GetCurrentProcess();
        return (first is { } id && OtherCopy.BringToFront(id, me.ProcessName))
            || (!testEdition && OtherCopy.BringToFront(OtherCopy.WpfProcessName, onlyIfAlone: true));
    }
}
