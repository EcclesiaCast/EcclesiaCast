using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Remote;

/// <summary>
/// What the operator lets out on the stream as an announcement. Everything
/// starts off: the quick text, the «aviso al pie», the countdown and each
/// folder of media have their own box. What is off goes neither to the page of
/// the announcements nor to the one with everything. Verses, songs and name
/// plates are not announcements and always go.
/// </summary>
public sealed record BroadcastContent(bool QuickText = false, bool Overlay = false, bool Countdown = false)
{
    public const string QuickTextKey = "broadcast.include.quicktext";
    public const string OverlayKey = "broadcast.include.overlay";
    public const string CountdownKey = "broadcast.include.countdown";

    /// <summary>Setting of the box of a folder of media («1» when it goes out).</summary>
    public static string MediaTabKey(string tab) => $"media.tab.{tab.ToLowerInvariant()}.stream";

    /// <summary>True when what is on air may go out on the stream.</summary>
    /// <param name="mediaTabIncluded">The folder of the media on screen has its box ticked.</param>
    public bool Lets(OnAirSource source, bool mediaTabIncluded) => source switch
    {
        OnAirSource.QuickText => QuickText,
        OnAirSource.Media or OnAirSource.Presentation => mediaTabIncluded,
        _ => true,
    };
}
