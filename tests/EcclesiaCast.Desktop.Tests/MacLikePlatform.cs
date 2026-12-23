using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The Mac as the program has it today (no web panel, no window capture, no
/// PowerPoint…, but with yt-dlp since batch 24b and its own updates since
/// batch 25), to try on any computer.
/// Together with ⌘ as the command key
/// (<c>MainWindowTests.OpenWindow(mac: true)</c>) the window behaves and
/// speaks as it does on a Mac.
/// </summary>
internal sealed class MacLikePlatform : IPlatformInfo
{
    public PlatformSystem System => PlatformSystem.Mac;

    public bool IsAvailable(Feature feature) => feature is Feature.YouTubeTools or Feature.Updates
        or Feature.PreviewBeforeProject or Feature.StreamBoxes or Feature.FloatingOutput
        or Feature.SpellCheck;
}
