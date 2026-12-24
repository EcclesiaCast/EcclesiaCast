namespace EcclesiaCast.Presentation.Platform;

/// <summary>
/// The platform services, for the static helpers (<c>Notice</c>, the
/// importers, the sound watcher) that have no constructor to receive them.
/// Each interface fills these in first thing at start-up, before anything
/// else runs; the rest gets the same objects through dependency injection.
/// </summary>
public static class PlatformServices
{
    private static IPlatformPaths? _paths;

    /// <summary>The screen's thread; null when there is no screen (the tests).</summary>
    public static IUiDispatcher? Dispatcher { get; set; }

    /// <summary>Clocks on the screen's thread; null when there is no screen.</summary>
    public static IUiTimerFactory? Timers { get; set; }

    /// <summary>Notices and questions; null when there is no screen.</summary>
    public static INotices? Notices { get; set; }

    /// <summary>The system's volume for the whole program; null where it has none (see <see cref="IProgramVolume"/>).</summary>
    public static IProgramVolume? ProgramVolume { get; set; }

    /// <summary>The shared video engine; null until it was started.</summary>
    public static IVideoEngine? Video { get; set; }

    /// <summary>PDF pages; null where nothing draws them.</summary>
    public static IDocumentRenderer? Documents { get; set; }

    /// <summary>Decks to PDF; null where nothing converts them.</summary>
    public static IDeckConverter? Decks { get; set; }

    /// <summary>The pictures of the own backgrounds; null: only the posters (<see cref="PosterBackdropPictures"/>).</summary>
    public static IBackdropPictures? Backdrops { get; set; }

    /// <summary>
    /// The picture of the EcclesiaCast logo that comes with the program, to add
    /// it to the logos (1.6.1); null where it is not packed yet (the Mac).
    /// </summary>
    public static Func<Stream?>? DefaultLogoPicture { get; set; }

    /// <summary>
    /// Draws a name plate of a ready design (1.6.1) into a PNG at the path given,
    /// for the stream page, which does not draw them. The number is the width of
    /// the stream's canvas. Null where nobody sets it (some tests): the stream
    /// then gets no picture of the plate.
    /// </summary>
    public static Action<Core.Presentation.NamePlate, Core.Presentation.NamePlateStyle, string, double>? PlateArt { get; set; }

    /// <summary>
    /// The pictures and shapes of a slide as a transparent PNG for the stream
    /// page: those behind the words (true) or those in front of them (false).
    /// Null where nobody sets it: the stream then goes without them.
    /// </summary>
    public static Func<IReadOnlyList<Core.Presentation.SlideElement>, bool, Core.Presentation.SlideCanvas, byte[]>? ElementsArt { get; set; }

    /// <summary>The spelling checker of the text boxes; null in WPF, which uses the one of Windows, and in the tests.</summary>
    public static ISpellChecker? Spelling { get; set; }

    /// <summary>
    /// A test edition, which runs next to the program the church uses: the
    /// phone control and the pages for OBS keep to ports of their own, or the
    /// one opened first would take the other's. False in WPF.
    /// </summary>
    public static bool IsTestEdition { get; set; }

    /// <summary>The paths, or null before the program set them (some tests never do).</summary>
    public static IPlatformPaths? PathsIfSet => _paths;

    public static IPlatformPaths Paths
    {
        get => _paths ?? throw new InvalidOperationException(
            "Platform paths are not set: the program sets them first thing at start-up.");
        set => _paths = value;
    }
}
