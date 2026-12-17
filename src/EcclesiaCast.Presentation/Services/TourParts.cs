using EcclesiaCast.Core.Ui;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The parts of the operator's window the welcome tour and the tutorials talk
/// about, by the name both windows give them: which element each step lights,
/// which tab of the library it needs and which steps there are on this system.
/// </summary>
public static class TourParts
{
    public const string LibraryPanel = "LibraryPanel";
    public const string LibraryBody = "LibraryBody";
    public const string PlaylistPanel = "PlaylistPanel";
    public const string SlidesPanel = "SlidesPanel";
    public const string MediaPanel = "MediaPanel";
    public const string ToolsPanel = "ToolsPanel";
    public const string RightPanel = "RightPanel";
    public const string LivePanel = "LivePanel";
    public const string ScreenButtons = "ScreenButtons";
    public const string OutputControls = "OutputControls";
    public const string SongsAddButton = "SongsAddButton";
    public const string BibleHistoryButton = "BibleHistoryButton";
    public const string BibleQueryRow = "BibleQueryRow";

    private static readonly HashSet<string> SongsTabParts =
        [SongsAddButton, "SongsList", "LyricsSearchBox"];

    private static readonly HashSet<string> BibleTabParts =
        ["AddPassageButton", "BibleDownloadButton", "BibleQueryBox", "VersionsRow", "BibleViewToggleButton",
         BibleHistoryButton, BibleQueryRow, "BibleResultsList"];

    /// <summary>The parts that are only there where a function exists.</summary>
    private static readonly Dictionary<string, Feature> NeededFeatures = new()
    {
        ["MediaYouTubeButton"] = Feature.YouTubeBrowser,
        ["MediaLinkButton"] = Feature.YouTubeTools,
        ["YouTubeMusicSearch"] = Feature.YouTubeTools,
        ["MediaWebButton"] = Feature.WebPanel,
        ["MediaImagesButton"] = Feature.WebPanel,
        ["MediaWindowButton"] = Feature.WindowCapture,
        // The PowerPoint choice of «Importar canciones» is not in the Mac's window yet.
        ["PowerPointFiles"] = Feature.PowerPoint,
        ["PreviewFirstCheck"] = Feature.PreviewBeforeProject,
        ["MediaStreamCheck"] = Feature.StreamBoxes,
        ["OverlayStreamBox"] = Feature.StreamBoxes,
    };

    /// <summary>
    /// The element a step lights: the welcome tour names parts of the window
    /// (<see cref="WelcomeTour"/>), a tutorial names the element itself.
    /// </summary>
    public static string ElementOf(string part) => part switch
    {
        WelcomeTour.Songs or WelcomeTour.Bible => LibraryPanel,
        WelcomeTour.Playlist => PlaylistPanel,
        WelcomeTour.Slides => SlidesPanel,
        WelcomeTour.Media => MediaPanel,
        WelcomeTour.Tools => ToolsPanel,
        WelcomeTour.Output => RightPanel,
        WelcomeTour.ScreenButtons => ScreenButtons,
        WelcomeTour.GoLive => OutputControls,
        _ => part,
    };

    /// <summary>The tab a step needs: Biblia (true), Canciones (false), or null for "whichever is open".</summary>
    public static bool? WantsBibleTab(TourStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        if (step.Open is TourActions.BibleHistory or TourActions.BibleGrid or TourActions.BibleList or TourActions.BibleTab)
            return true;
        if (step.Open is TourActions.SongsTab)
            return false;

        var opensSongWindow = step.Open is { } open && TourActions.TryGetWindow(open, out var window)
            && window is TourActions.SongEditor or TourActions.SongSearch or TourActions.SongImport or TourActions.SongImportHolyrics
                or TourActions.SongImportPowerPoint;
        if (step.Open is TourActions.AddMenu || opensSongWindow)
            return false;

        return step.Target switch
        {
            WelcomeTour.Songs => false,
            WelcomeTour.Bible => true,
            { } t when SongsTabParts.Contains(t) => false,
            { } t when BibleTabParts.Contains(t) => true,
            _ => null,
        };
    }

    /// <summary>
    /// The elements of the window a step talks about: the one it lights and
    /// the one it opens (a menu, a tab of the tools, the button its menu or
    /// list hangs from). What is folded around any of them has to open.
    /// </summary>
    public static IReadOnlyList<string> ElementsOf(TourStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        var names = new List<string>();
        if (step.Target is { } target)
            names.Add(target);
        if (step.Open is { } open && TourActions.TryGetElementName(open, out var name))
            names.Add(name);
        if (step.Open is TourActions.AddMenu)
            names.Add(SongsAddButton);
        if (step.Open is TourActions.BibleHistory)
            names.Add(BibleHistoryButton);
        return names;
    }

    /// <summary>The function a part needs to be there, or null when it is everywhere.</summary>
    public static Feature? NeededFeature(string element) =>
        NeededFeatures.TryGetValue(element, out var feature) ? feature : null;

    /// <summary>
    /// The steps there are on this system: one about a button that does not
    /// exist here is skipped, so «3 de 9» counts only what can be shown.
    /// </summary>
    public static IReadOnlyList<TourStep> StepsHere(IReadOnlyList<TourStep> steps, IPlatformInfo platform)
    {
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(platform);
        // What a step lights inside the window it opens counts too (PowerPointFiles).
        return ForSystem([.. steps.Where(step => ElementsOf(step).Append(step.Highlight).OfType<string>()
            .All(element => NeededFeature(element) is not { } feature || platform.IsAvailable(feature)))], platform.System);
    }

    /// <summary>The menus of the bar at the top, by their name in both windows.</summary>
    public static IReadOnlySet<string> MenuBarParts { get; } = new HashSet<string>(StringComparer.Ordinal)
        { "MenuSongs", "MenuBibles", "MenuBackgrounds", "MenuBroadcast", "ViewMenu", "HelpMenu" };

    /// <summary>
    /// The steps as this system reads them: on the Mac a step that has its own
    /// title or text (a key or a program the Mac does not have) says that
    /// instead; on Windows the steps come back exactly as they are.
    /// </summary>
    /// <remarks>
    /// On a Mac the menu is up in the system's bar: the program can neither
    /// open it nor light it. A step about one of its menus shows its card
    /// alone, as the greeting does, and its text («En el menú Biblias…»)
    /// still holds.
    /// </remarks>
    public static IReadOnlyList<TourStep> ForSystem(IReadOnlyList<TourStep> steps, PlatformSystem system)
    {
        ArgumentNullException.ThrowIfNull(steps);
        if (system != PlatformSystem.Mac)
            return steps;

        return [.. steps.Select(step => WithoutMenuBar(step.MacTitle is null && step.MacText is null
            ? step
            : step with { Title = step.MacTitle ?? step.Title, Text = step.MacText ?? step.Text }))];
    }

    private static TourStep WithoutMenuBar(TourStep step)
    {
        static bool IsMenuBar(string? part) => part is not null && MenuBarParts.Contains(part);
        var opensMenu = step.Open?.StartsWith(TourActions.MenuPrefix, StringComparison.Ordinal) == true;
        if (!opensMenu && !IsMenuBar(step.Target) && !IsMenuBar(step.Highlight))
            return step;

        return step with
        {
            Target = IsMenuBar(step.Target) ? null : step.Target,
            Highlight = IsMenuBar(step.Highlight) ? null : step.Highlight,
            Open = opensMenu ? null : step.Open,
        };
    }

    /// <summary>What the card of a tutorial says in the menu: its Mac title and summary on the Mac.</summary>
    public static (string Title, string Summary) CardOf(Tutorial tutorial, PlatformSystem system)
    {
        ArgumentNullException.ThrowIfNull(tutorial);
        return system == PlatformSystem.Mac
            ? (tutorial.MacTitle ?? tutorial.Title, tutorial.MacSummary ?? tutorial.Summary)
            : (tutorial.Title, tutorial.Summary);
    }
}
