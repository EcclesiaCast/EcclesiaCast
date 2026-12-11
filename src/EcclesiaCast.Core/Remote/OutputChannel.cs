using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Remote;

/// <summary>
/// The streaming page can show everything that is on the projector, or only
/// one kind of thing, so the church can put the Bible, the songs and the
/// announcements on three separate layers of its stream (and cut each in or
/// out on its own).
/// </summary>
public enum OutputChannel
{
    /// <summary>Everything, as on the projector (or what is ticked in <see cref="GeneralOutput"/>).</summary>
    All,

    /// <summary>Only verses.</summary>
    Bible,

    /// <summary>Only the words of songs.</summary>
    Songs,

    /// <summary>Quick text, pictures and videos, pages of a presentation, the lower third and the countdown.</summary>
    Announcements,

    /// <summary>Only the name plates.</summary>
    Plates,

    /// <summary>Only the slides of a sermon (1.6.1).</summary>
    Sermons,
}

public static class OutputChannels
{
    /// <summary>The address of the page of each channel, after the PIN-less part: «/salida», «/salida/biblia»…</summary>
    public static string Path(OutputChannel channel) => channel switch
    {
        OutputChannel.Bible => "/salida/biblia",
        OutputChannel.Songs => "/salida/canciones",
        OutputChannel.Announcements => "/salida/anuncios",
        OutputChannel.Plates => "/salida/placas",
        OutputChannel.Sermons => "/salida/sermones",
        _ => "/salida",
    };

    /// <summary>The channel of an address of the streaming page, or null when it is not one.</summary>
    public static OutputChannel? FromPath(string? path)
    {
        var clean = (path ?? string.Empty).Split('?')[0].TrimEnd('/').ToLowerInvariant();
        return clean switch
        {
            "/salida" or "/output" => OutputChannel.All,
            "/salida/biblia" => OutputChannel.Bible,
            "/salida/canciones" => OutputChannel.Songs,
            "/salida/anuncios" => OutputChannel.Announcements,
            "/salida/placas" => OutputChannel.Plates,
            "/salida/sermones" => OutputChannel.Sermons,
            _ => null,
        };
    }

    /// <summary>The channel named in a query («canal=biblia»); everything when it is missing or unknown.</summary>
    public static OutputChannel FromName(string? name) => (name ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "biblia" => OutputChannel.Bible,
        "canciones" => OutputChannel.Songs,
        "anuncios" => OutputChannel.Announcements,
        "placas" => OutputChannel.Plates,
        "sermones" => OutputChannel.Sermons,
        _ => OutputChannel.All,
    };

    /// <summary>The name used in the query, the opposite of <see cref="FromName"/>.</summary>
    public static string Name(OutputChannel channel) => channel switch
    {
        OutputChannel.Bible => "biblia",
        OutputChannel.Songs => "canciones",
        OutputChannel.Announcements => "anuncios",
        OutputChannel.Plates => "placas",
        OutputChannel.Sermons => "sermones",
        _ => "todo",
    };

    /// <summary>
    /// True when the words or the picture that are on air belong on this
    /// channel's page. A sermon is on air as a song: <paramref name="sermon"/>
    /// tells them apart, and a sermon goes to its own page, not to the songs'.
    /// </summary>
    public static bool Shows(OutputChannel channel, OnAirSource source, bool sermon = false) => channel switch
    {
        OutputChannel.All => source != OnAirSource.None,
        OutputChannel.Bible => source == OnAirSource.Bible,
        OutputChannel.Songs => source == OnAirSource.Song && !sermon,
        OutputChannel.Sermons => source == OnAirSource.Song && sermon,
        OutputChannel.Announcements => source is OnAirSource.QuickText or OnAirSource.Media
            or OnAirSource.Presentation or OnAirSource.Web,
        _ => false,
    };

    /// <summary>The layer of what is on air: the Bible, the songs, the sermons or (anything else) the announcements.</summary>
    public static OutputChannel LayerOf(OnAirSource source, bool sermon) => source switch
    {
        OnAirSource.Bible => OutputChannel.Bible,
        OnAirSource.Song => sermon ? OutputChannel.Sermons : OutputChannel.Songs,
        _ => OutputChannel.Announcements,
    };

    /// <summary>
    /// What one page of the stream draws right now. The separate pages are as
    /// they always were; the page with everything draws only the kinds of thing
    /// ticked in <paramref name="general"/> (all of them unless the operator
    /// unticked some), and keeps its words back under a plate it does not draw,
    /// as the separate pages do.
    /// </summary>
    public static OutputPageParts Parts(OutputChannel channel, OnAirSource source, bool sermon, GeneralOutput general)
    {
        if (channel != OutputChannel.All)
        {
            return new OutputPageParts(
                Words: Shows(channel, source, sermon),
                Overlays: ShowsOverlays(channel),
                Media: channel == OutputChannel.Announcements,
                DrawsPlate: DrawsPlate(channel),
                CoveredByPlate: CoveredByPlate(channel));
        }

        return new OutputPageParts(
            Words: source != OnAirSource.None && general.Includes(LayerOf(source, sermon)),
            Overlays: general.Announcements,
            Media: general.Announcements,
            DrawsPlate: general.Plates,
            CoveredByPlate: !general.Plates);
    }

    /// <summary>
    /// True when the lower third and the countdown go on this page. They are
    /// announcements, so they ride on that page (and on the one with everything)
    /// and not on the Bible or the songs.
    /// </summary>
    public static bool ShowsOverlays(OutputChannel channel) =>
        channel is OutputChannel.All or OutputChannel.Announcements;

    /// <summary>True when this page draws the name plate: the one with everything and the one of the plates.</summary>
    public static bool DrawsPlate(OutputChannel channel) =>
        channel is OutputChannel.All or OutputChannel.Plates;

    /// <summary>
    /// True when, with a plate on the stream, this page has to keep its words
    /// back: it does not draw the plate, but in OBS the layer of the plates
    /// goes over it, and a plate never lies over the words.
    /// </summary>
    public static bool CoveredByPlate(OutputChannel channel) =>
        channel is OutputChannel.Bible or OutputChannel.Songs or OutputChannel.Sermons or OutputChannel.Announcements;

    /// <summary>True when what is on air is words: a picture, a video or a web page alone on the screen hides them.</summary>
    public static bool HasWords(OnAirSource source) =>
        source is OnAirSource.Song or OnAirSource.Bible or OnAirSource.QuickText;
}

/// <summary>
/// What one page of the stream draws: the words on air, the «aviso al pie» and
/// the countdown, the picture or video alone on the screen, the name plate, or
/// nothing over the words while a plate it does not draw is up.
/// </summary>
public readonly record struct OutputPageParts(bool Words, bool Overlays, bool Media, bool DrawsPlate, bool CoveredByPlate);

/// <summary>
/// What goes out at the general address (/salida), ticked in «Salida para OBS o
/// vMix» (1.6.1). Everything by default, as it always was. The separate
/// addresses do not look at it.
/// </summary>
public sealed record GeneralOutput(
    bool Bible = true, bool Songs = true, bool Sermons = true, bool Announcements = true, bool Plates = true)
{
    public static GeneralOutput Everything { get; } = new();

    /// <summary>Setting of each box: «broadcast.general.biblia», «…canciones»…; «0» when it is unticked.</summary>
    public static string SettingKey(OutputChannel channel) => "broadcast.general." + OutputChannels.Name(channel);

    /// <summary>Remembers that the notice of what changed in «Salida para OBS o vMix» was shown (see <see cref="OneTimeNotice"/>).</summary>
    public const string NoticeSeenKey = "broadcast.general.noticeSeen";

    /// <summary>The kinds of thing that can be ticked, in the order of the window.</summary>
    public static IReadOnlyList<OutputChannel> Kinds { get; } =
        [OutputChannel.Bible, OutputChannel.Songs, OutputChannel.Sermons, OutputChannel.Announcements, OutputChannel.Plates];

    public bool Includes(OutputChannel channel) => channel switch
    {
        OutputChannel.Bible => Bible,
        OutputChannel.Songs => Songs,
        OutputChannel.Sermons => Sermons,
        OutputChannel.Announcements => Announcements,
        OutputChannel.Plates => Plates,
        _ => true,
    };

    public GeneralOutput With(OutputChannel channel, bool on) => channel switch
    {
        OutputChannel.Bible => this with { Bible = on },
        OutputChannel.Songs => this with { Songs = on },
        OutputChannel.Sermons => this with { Sermons = on },
        OutputChannel.Announcements => this with { Announcements = on },
        OutputChannel.Plates => this with { Plates = on },
        _ => this,
    };

    /// <summary>Reads the boxes; one never saved is ticked.</summary>
    public static GeneralOutput Load(ISettingsStore settings)
    {
        var general = Everything;
        foreach (var kind in Kinds)
            general = general.With(kind, settings.Get(SettingKey(kind)) != "0");
        return general;
    }

    /// <summary>Saves every box.</summary>
    public void Save(ISettingsStore settings)
    {
        foreach (var kind in Kinds)
            settings.Set(SettingKey(kind), Includes(kind) ? "1" : "0");
    }
}
