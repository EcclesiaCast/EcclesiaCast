using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Services;

/// <summary>How a row or a column of the main window is sized: as its content, a fixed size or what is left.</summary>
public enum LengthKind
{
    Auto,
    Pixels,
    Fill,
}

/// <summary>The size of one row or column of the main window (the GridLength of each interface).</summary>
public readonly record struct LayoutLength(double Value, LengthKind Kind)
{
    public static LayoutLength Auto => new(0, LengthKind.Auto);

    public static LayoutLength Fill => new(1, LengthKind.Fill);

    public static LayoutLength Pixels(double value) => new(value, LengthKind.Pixels);
}

/// <summary>Which icon of the rail was pressed: the rail goes and that part opens.</summary>
public enum RailTarget
{
    Library,
    Playlist,
}

/// <summary>
/// Where each block of the operator window sits, and how big it is, as
/// <see cref="MainLayout.Plan"/> says. The window has five columns (left
/// block, splitter, slides, splitter, right block) and three rows (slides,
/// splitter, media bar); the left block stacks the library and the playlist
/// in its rows 0 and 2, and the right block has LIVE and PREVIEW in its rows 0
/// and 2 with the gap between them in row 3 and the text tools in row 4.
/// </summary>
public sealed record MainLayoutPlan(
    int LeftColumn,
    int RightColumn,
    double LeftWidth,
    double LeftMinWidth,
    double RightWidth,
    double RightMinWidth,
    int ContentRow,
    int MediaRow,
    LayoutLength MediaHeight,
    double MediaMinHeight,
    bool MediaOpen,
    string MediaTitle,
    int MediaColumn,
    LayoutLength ToolsHeight,
    double ToolsMinHeight,
    bool ToolsOpen,
    string ToolsFoldSign,
    bool AudioListOpen,
    string AudioTitle,
    bool LeftSplitterFull,
    bool LeftSplitterEnabled,
    bool RightSplitterEnabled,
    bool LeftPanelVisible,
    bool RailVisible,
    int LibraryRow,
    int PlaylistRow,
    LayoutLength LibraryHeight,
    LayoutLength PlaylistHeight,
    double PlaylistMinHeight,
    bool LibraryOpen,
    string LibraryFoldSign,
    bool PlaylistOpen,
    string PlaylistTitle,
    bool PlaylistSplitterVisible,
    bool OutputMerged,
    bool TopBarCompact = false);

/// <summary>
/// Where each part of the operator window sits, and which parts are folded
/// away. Every church sets up its desk differently, so the big blocks can
/// trade places (Ver menu) and the library and the playlist fold down to
/// their title (the media bar and the text tools too, and the library and the
/// playlist can shrink together to a rail of icons); all of it is remembered
/// for the next service. The blocks move between fixed slots instead of
/// floating free: floating windows get lost behind the projector mid-service,
/// and the usual docking library (MS-PL) can't be combined with the GPL.
/// Both windows (WPF and Avalonia) keep one of these and only apply its
/// <see cref="Plan"/> to their grids.
/// </summary>
public sealed class MainLayout
{
    public const double LibraryMinWidth = 200;
    public const double RightMinWidth = 260;
    public const double PlaylistMinHeight = 120;
    public const double MediaMinHeight = 86;
    public const double ToolsMinHeight = 130;

    /// <summary>Wide enough for the 36 px buttons of the rail plus its border.</summary>
    public const double RailWidth = 44;

    public const double DefaultLibraryWidth = 270;

    /// <summary>
    /// From this width of the songs' header on, «➕ Agregar» keeps its word;
    /// narrower, it is just ➕, so the buttons leave room for the title.
    /// </summary>
    public const double SongsAddWordWidth = 260;

    /// <summary>
    /// From this width of the row of the Bible's box on, «🕘 Historial» keeps its
    /// word; narrower, it is «🕘 Hist.», so the box for the reference keeps
    /// about 150 px, enough for «1 co 13 4-7».
    /// </summary>
    public const double BibleHistoryWordWidth = 360;

    /// <summary>The words of the history button for a row of the Bible's box that wide.</summary>
    public static string BibleHistoryLabel(double rowWidth) =>
        rowWidth >= BibleHistoryWordWidth ? Textos.Biblia_Historial_Largo : Textos.Biblia_Historial_Corto;

    /// <summary>Room the title and the «EN VIVO» badge keep beside the Bible's tools over the slides.</summary>
    public const double GridTitleRoom = 340;

    /// <summary>
    /// The Bible's tools («Dividir» and «🖼 Biblia: …») sit at the right of the
    /// bar over the slides; when they would crowd the title out, they take a
    /// row of their own under it. <paramref name="wanted"/> is what they take
    /// in one line.
    /// </summary>
    public static bool BibleToolsGoBelowTitle(double headerWidth, double wanted) =>
        headerWidth < wanted + GridTitleRoom;

    /// <summary>Six book tiles a row, with the scroll bar.</summary>
    public const double DefaultBibleGridWidth = 420;

    /// <summary>
    /// The seven tabs of the text tools, in order: the name each window gives
    /// it (the tutorials point at it by that name) and the icon it shrinks to
    /// when the tools are folded to a strip.
    /// </summary>
    public static readonly IReadOnlyList<(string Name, string Icon)> ToolTabs =
    [
        ("TabQuick", "✍"),
        ("TabOverlay", "📢"),
        ("TabPlates", "👤"),
        ("TabHighlight", "🖍"),
        ("TabNotes", "📝"),
        ("TabMusic", "🎵"),
        ("TabTimes", "⏱"),
    ];

    /// <summary>The size of the icon each tab of the text tools shrinks to.</summary>
    public const double ToolTabIconSize = 15;

    public const double DefaultRightWidth = 320;
    public const double DefaultPlaylistHeight = 240;
    public const double DefaultMediaHeight = 170;

    /// <summary>The choices of the Ver menu that move blocks, as the settings name them.</summary>
    public static readonly IReadOnlyList<string> ChoiceKeys =
    [
        MainWindowSettings.MirroredKey,
        MainWindowSettings.PlaylistTopKey,
        MainWindowSettings.MediaTopKey,
        MainWindowSettings.LiveBottomKey,
        MainWindowSettings.OutputSplitKey,
    ];

    /// <summary>
    /// The sections that fold away. Restoring, saving, ticking the menu and
    /// resetting all walk this list, so a new foldable section is one line
    /// here, one in <see cref="FlagOf"/> and its look in <see cref="Plan"/>.
    /// </summary>
    public static readonly IReadOnlyList<string> FoldKeys =
    [
        MainWindowSettings.LibraryCollapsedKey,
        MainWindowSettings.PlaylistCollapsedKey,
        MainWindowSettings.MediaCollapsedKey,
        MainWindowSettings.ToolsCollapsedKey,
        MainWindowSettings.LeftRailKey,
        MainWindowSettings.AudioListCollapsedKey,
        MainWindowSettings.TopBarCompactKey,
    ];

    /// <summary>Library and playlist on the right, live and preview on the left.</summary>
    public bool Mirrored { get; set; }

    /// <summary>Playlist above the song and Bible library instead of below it.</summary>
    public bool PlaylistOnTop { get; set; }

    /// <summary>Media bar above the slide grid instead of below it.</summary>
    public bool MediaOnTop { get; set; }

    /// <summary>Preview above Live instead of below it.</summary>
    public bool LiveAtBottom { get; set; }

    /// <summary>
    /// LIVE and PREVIEW as two boxes. Off (the default) they, and the stage
    /// view, are the tabs of a single box: the right column is narrow, and one
    /// box leaves the rest of it to the text panels under it.
    /// </summary>
    public bool OutputSplit { get; set; }

    public bool LibraryCollapsed { get; set; }

    public bool PlaylistCollapsed { get; set; }

    /// <summary>Only the header (title and buttons) of the media bar is left.</summary>
    public bool MediaCollapsed { get; set; }

    /// <summary>The text tools (quick text, footer notice...) as a strip of icons.</summary>
    public bool ToolsCollapsed { get; set; }

    /// <summary>Library and playlist shrunk to a narrow column of icons.</summary>
    public bool LeftRail { get; set; }

    /// <summary>The Music tab without its list of audios: only the players are left.</summary>
    public bool AudioListCollapsed { get; set; }

    /// <summary>The top bar as a thin strip: the same buttons, smaller.</summary>
    public bool TopBarCompact { get; set; }

    /// <summary>The operator opened the playlist again with the grid up: it is never folded by itself after that.</summary>
    public bool PlaylistKeepOpen { get; set; }

    /// <summary>
    /// The heights the operator gave LIVE, PREVIEW and the single box (when
    /// merged) with the dividers; null while they follow their picture. Each
    /// block keeps its own, in whichever slot it sits.
    /// </summary>
    public double? LiveBoxHeight { get; set; }

    public double? PreviewBoxHeight { get; set; }

    public double? MergedBoxHeight { get; set; }

    /// <summary>The smallest LIVE or PREVIEW the dividers leave once a height was chosen.</summary>
    public const double OutputBoxMinHeight = 90;

    /// <summary>
    /// The chosen heights of the two boxes (or of the single one, as
    /// <paramref name="first"/>) as they fit in <paramref name="room"/>: the
    /// same ones while there is room, and otherwise each gives up its share
    /// of what is over <see cref="OutputBoxMinHeight"/>, never going under
    /// it. A library sized on a taller screen keeps the tabs under the boxes
    /// in sight this way. A box nobody sized (null) is left alone.
    /// </summary>
    public static (double? First, double? Second) FitOutputBoxes(double? first, double? second, double room)
    {
        var over = (first ?? 0) + (second ?? 0) - room;
        var slack = Slack(first) + Slack(second);
        if (over <= 0 || slack <= 0)
            return (first, second);

        var share = Math.Min(1, over / slack);
        return (Fitted(first), Fitted(second));

        static double Slack(double? height) => Math.Max(0, (height ?? 0) - OutputBoxMinHeight);
        // Whole pixels, downwards (so the two never add up to more than the
        // room); the rounding first keeps 299.9999… from turning into 299.
        double? Fitted(double? height) => height is double h ? Math.Floor(Math.Round(h - Slack(h) * share, 3)) : null;
    }

    /// <summary>
    /// True while the playlist is folded only because the Bible grid needed
    /// its height: leaving the grid opens it again. The operator folding or
    /// opening it by hand in the meantime takes that over.
    /// </summary>
    public bool PlaylistFoldedByGrid { get; set; }

    /// <summary>Which of the two widths the library column holds right now: the Bible grid's or the lists'.</summary>
    public bool LibraryShowsGrid { get; private set; }

    // Sizes of the blocks themselves, whichever slot they sit in.
    public double LibraryListWidth { get; set; } = DefaultLibraryWidth;

    /// <summary>
    /// The library's width while the Bible shows its grid: the coloured tiles
    /// want more room than the lists, and widening the column for them must
    /// not leave the songs (or the Bible as a list) that wide too.
    /// </summary>
    public double BibleGridWidth { get; set; } = DefaultBibleGridWidth;

    public double RightWidth { get; set; } = DefaultRightWidth;

    public double PlaylistHeight { get; set; } = DefaultPlaylistHeight;

    public double MediaHeight { get; set; } = DefaultMediaHeight;

    /// <summary>The width the library has for what it shows: the list or the Bible grid.</summary>
    public double LibraryWidth
    {
        get => LibraryShowsGrid ? BibleGridWidth : LibraryListWidth;
        set
        {
            if (LibraryShowsGrid)
                BibleGridWidth = value;
            else
                LibraryListWidth = value;
        }
    }

    /// <summary>The playlist as the operator left it, without the fold the grid put on it.</summary>
    public bool PlaylistCollapsedByOperator => PlaylistCollapsed && !PlaylistFoldedByGrid;

    /// <summary>Whether a choice of <see cref="ChoiceKeys"/> or a fold of <see cref="FoldKeys"/> is on.</summary>
    public bool IsOn(string key) => FlagOf(key).Get();

    public void Set(string key, bool value) => FlagOf(key).Set(value);

    /// <summary>
    /// The Ver menu's «LIVE abajo» only means something with two boxes: with
    /// one, its row is there but switched off.
    /// </summary>
    public bool IsEnabled(string key) => key != MainWindowSettings.LiveBottomKey || OutputSplit;

    /// <summary>A choice or a fold the other way round.</summary>
    public void Toggle(string key)
    {
        Set(key, !IsOn(key));
        // Folded or opened by hand: from now on it stays as the operator left it.
        if (key == MainWindowSettings.PlaylistCollapsedKey)
            PlaylistChosenByHand();
    }

    /// <summary>
    /// The playlist folded or opened by hand: the grid's fold is forgotten,
    /// and opening it with the grid up keeps it open from then on.
    /// </summary>
    private void PlaylistChosenByHand()
    {
        PlaylistFoldedByGrid = false;
        if (LibraryShowsGrid && !PlaylistCollapsed)
            PlaylistKeepOpen = true;
    }

    private (Func<bool> Get, Action<bool> Set) FlagOf(string key) => key switch
    {
        MainWindowSettings.MirroredKey => (() => Mirrored, v => Mirrored = v),
        MainWindowSettings.PlaylistTopKey => (() => PlaylistOnTop, v => PlaylistOnTop = v),
        MainWindowSettings.MediaTopKey => (() => MediaOnTop, v => MediaOnTop = v),
        MainWindowSettings.LiveBottomKey => (() => LiveAtBottom, v => LiveAtBottom = v),
        MainWindowSettings.OutputSplitKey => (() => OutputSplit, v => OutputSplit = v),
        MainWindowSettings.LibraryCollapsedKey => (() => LibraryCollapsed, v => LibraryCollapsed = v),
        MainWindowSettings.PlaylistCollapsedKey => (() => PlaylistCollapsed, v => PlaylistCollapsed = v),
        MainWindowSettings.MediaCollapsedKey => (() => MediaCollapsed, v => MediaCollapsed = v),
        MainWindowSettings.ToolsCollapsedKey => (() => ToolsCollapsed, v => ToolsCollapsed = v),
        MainWindowSettings.LeftRailKey => (() => LeftRail, v => LeftRail = v),
        MainWindowSettings.AudioListCollapsedKey => (() => AudioListCollapsed, v => AudioListCollapsed = v),
        MainWindowSettings.TopBarCompactKey => (() => TopBarCompact, v => TopBarCompact = v),
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Not a choice of the layout."),
    };

    /// <summary>
    /// The library switches to the width of what it shows now (the Bible grid
    /// or the lists). False when it already had it: nothing to do. The window
    /// captures the sizes before calling it, so the width dragged so far is
    /// kept for the view being left.
    /// </summary>
    public bool ShowGrid(bool grid)
    {
        if (grid == LibraryShowsGrid)
            return false;

        LibraryShowsGrid = grid;
        FoldPlaylistForGrid();
        return true;
    }

    /// <summary>
    /// The grid wants all the height it can get: entering it folds an open
    /// playlist, and leaving it opens the playlist the grid had folded.
    /// </summary>
    private void FoldPlaylistForGrid()
    {
        if (LibraryShowsGrid)
        {
            if (!PlaylistCollapsed && !PlaylistKeepOpen)
            {
                PlaylistCollapsed = true;
                PlaylistFoldedByGrid = true;
            }
        }
        else if (PlaylistFoldedByGrid)
        {
            PlaylistCollapsed = false;
            PlaylistFoldedByGrid = false;
        }
    }

    /// <summary>
    /// Takes the panel off the rail and opens just the part whose icon was
    /// pressed; the other part stays as it was before the rail.
    /// </summary>
    public void LeaveRail(RailTarget target)
    {
        LeftRail = false;
        if (target == RailTarget.Library)
        {
            LibraryCollapsed = false;
        }
        else
        {
            PlaylistCollapsed = false;
            PlaylistChosenByHand();
        }
    }

    /// <summary>The sizes saved from the last session: they belong to the blocks, not to the slots.</summary>
    public void RestoreSizes(MainWindowSettings settings)
    {
        if (settings.ReadSize(MainWindowSettings.LibraryWidthKey) is double library)
            LibraryListWidth = library;
        if (settings.ReadSize(MainWindowSettings.BibleGridWidthKey) is double bibleGrid)
            BibleGridWidth = bibleGrid;
        if (settings.ReadSize(MainWindowSettings.PreviewWidthKey) is double preview)
            RightWidth = preview;
        if (settings.ReadSize(MainWindowSettings.PlaylistHeightKey) is double playlist)
            PlaylistHeight = playlist;
        if (settings.ReadSize(MainWindowSettings.MediaHeightKey) is double media)
            MediaHeight = media;
    }

    public void SaveSizes(MainWindowSettings settings)
    {
        settings.WriteSize(MainWindowSettings.LibraryWidthKey, LibraryListWidth);
        settings.WriteSize(MainWindowSettings.BibleGridWidthKey, BibleGridWidth);
        settings.WriteSize(MainWindowSettings.PreviewWidthKey, RightWidth);
        settings.WriteSize(MainWindowSettings.PlaylistHeightKey, PlaylistHeight);
        settings.WriteSize(MainWindowSettings.MediaHeightKey, MediaHeight);
    }

    /// <summary>
    /// The places and folds saved from the last session (none saved: all
    /// off), with the library showing the Bible grid or not as it does now.
    /// </summary>
    public void RestoreOptions(MainWindowSettings? settings, bool grid)
    {
        foreach (var key in ChoiceKeys.Concat(FoldKeys))
            Set(key, settings?.ReadFlag(key) == true);
        LibraryShowsGrid = grid;
        PlaylistFoldedByGrid = false;
        PlaylistKeepOpen = settings?.ReadFlag(MainWindowSettings.PlaylistKeepOpenKey) == true;
        FoldPlaylistForGrid();
    }

    public void SaveOptions(MainWindowSettings settings)
    {
        settings.WriteFlag(MainWindowSettings.PlaylistKeepOpenKey, PlaylistKeepOpen);
        foreach (var key in ChoiceKeys)
            settings.WriteFlag(key, IsOn(key));
        foreach (var key in FoldKeys)
        {
            // The grid's own fold is not saved: the next session opens the
            // playlist again when it leaves the grid.
            var folded = key == MainWindowSettings.PlaylistCollapsedKey ? PlaylistCollapsedByOperator : IsOn(key);
            settings.WriteFlag(key, folded);
        }
    }

    /// <summary>Everything back where it comes out of the box.</summary>
    public void Reset()
    {
        foreach (var key in ChoiceKeys.Concat(FoldKeys))
            Set(key, false);
        PlaylistFoldedByGrid = false;
        PlaylistKeepOpen = false;
        FoldPlaylistForGrid();
        LibraryListWidth = DefaultLibraryWidth;
        BibleGridWidth = DefaultBibleGridWidth;
        RightWidth = DefaultRightWidth;
        PlaylistHeight = DefaultPlaylistHeight;
        MediaHeight = DefaultMediaHeight;
        LiveBoxHeight = PreviewBoxHeight = MergedBoxHeight = null;
    }

    /// <summary>The heights of LIVE, PREVIEW and the single box, as the last session left them.</summary>
    public void RestoreOutputHeights(MainWindowSettings settings)
    {
        LiveBoxHeight = settings.ReadSize(MainWindowSettings.LiveBoxHeightKey);
        PreviewBoxHeight = settings.ReadSize(MainWindowSettings.PreviewBoxHeightKey);
        MergedBoxHeight = settings.ReadSize(MainWindowSettings.MergedBoxHeightKey);
    }

    public void SaveOutputHeights(MainWindowSettings settings)
    {
        settings.WriteOptionalSize(MainWindowSettings.LiveBoxHeightKey, LiveBoxHeight);
        settings.WriteOptionalSize(MainWindowSettings.PreviewBoxHeightKey, PreviewBoxHeight);
        settings.WriteOptionalSize(MainWindowSettings.MergedBoxHeightKey, MergedBoxHeight);
    }

    /// <summary>
    /// Reads the sizes the operator dragged the splitters to back into the
    /// blocks, before the blocks move to other slots. The window says how
    /// big each column of the main grid, each row of the main grid and each
    /// row of the left block is now (0 when it does not know yet).
    /// </summary>
    public void Capture(Func<int, double> columnWidth, Func<int, double> rowHeight, Func<int, double> leftRowHeight)
    {
        // A folded block is as big as its header (or its rail): that is not
        // the size the operator chose, so it must not overwrite it.
        if (!LeftRail && columnWidth(Mirrored ? 4 : 0) is > 0 and var library)
            LibraryWidth = library;
        if (columnWidth(Mirrored ? 0 : 4) is > 0 and var right)
            RightWidth = right;

        if (!MediaCollapsed && rowHeight(MediaOnTop ? 0 : 2) is > 0 and var media)
            MediaHeight = media;

        // The playlist only has a size of its own while it is open and
        // sharing the column with an open library.
        if (!LeftRail && !PlaylistCollapsed && !LibraryCollapsed
            && leftRowHeight(PlaylistOnTop ? 0 : 2) is > 0 and var playlist)
            PlaylistHeight = playlist;
    }

    /// <summary>Where each block goes and how big it is, for the choices and folds as they are now.</summary>
    public MainLayoutPlan Plan()
    {
        var libraryRow = PlaylistOnTop ? 2 : 0;
        var playlistRow = PlaylistOnTop ? 0 : 2;
        return new MainLayoutPlan(
            // Columns: library block | slides | live block.
            LeftColumn: Mirrored ? 4 : 0,
            RightColumn: Mirrored ? 0 : 4,
            LeftWidth: LeftRail ? RailWidth : LibraryWidth,
            LeftMinWidth: LeftRail ? RailWidth : LibraryMinWidth,
            RightWidth: RightWidth,
            RightMinWidth: RightMinWidth,
            // Rows: slides and media; the live block runs the full height.
            ContentRow: MediaOnTop ? 2 : 0,
            MediaRow: MediaOnTop ? 0 : 2,
            // Folded, the media bar is its header: tabs, cards, the blur bar
            // and the playback checkboxes go; the buttons stay.
            MediaHeight: MediaCollapsed ? LayoutLength.Auto : LayoutLength.Pixels(MediaHeight),
            MediaMinHeight: MediaCollapsed ? 0 : MediaMinHeight,
            MediaOpen: !MediaCollapsed,
            MediaTitle: MediaCollapsed ? Textos.Principal_Medios_Plegado : Textos.Principal_Medios_Abierto,
            // The media bar sits under (or over) the library and the slides.
            MediaColumn: Mirrored ? 2 : 0,
            // The text tools: a strip of icons, or the tabs with their bodies.
            ToolsHeight: ToolsCollapsed ? LayoutLength.Auto : LayoutLength.Fill,
            ToolsMinHeight: ToolsCollapsed ? 0 : ToolsMinHeight,
            ToolsOpen: !ToolsCollapsed,
            ToolsFoldSign: ToolsCollapsed ? "▸" : "▾",
            // Music tab: the list of audios folds to its title.
            AudioListOpen: !AudioListCollapsed,
            AudioTitle: AudioListCollapsed ? Textos.Principal_Audios_Plegado : Textos.Principal_Audios_Abierto,
            // The splitter beside the live block runs its full height; the
            // other one only spans the row the slides are in. The one beside
            // the library has nothing to drag while it is a fixed rail.
            LeftSplitterFull: Mirrored,
            LeftSplitterEnabled: Mirrored || !LeftRail,
            RightSplitterEnabled: !Mirrored || !LeftRail,
            // The rail of icons stands in for the library and the playlist.
            LeftPanelVisible: !LeftRail,
            RailVisible: LeftRail,
            // Library and playlist, stacked.
            LibraryRow: libraryRow,
            PlaylistRow: playlistRow,
            LibraryHeight: LibraryCollapsed ? LayoutLength.Auto : LayoutLength.Fill,
            PlaylistHeight: PlaylistCollapsed
                ? LayoutLength.Auto
                : LibraryCollapsed ? LayoutLength.Fill : LayoutLength.Pixels(PlaylistHeight),
            PlaylistMinHeight: PlaylistCollapsed || LibraryCollapsed ? 0 : PlaylistMinHeight,
            LibraryOpen: !LibraryCollapsed,
            LibraryFoldSign: LibraryCollapsed ? "▸" : "▾",
            PlaylistOpen: !PlaylistCollapsed,
            PlaylistTitle: PlaylistCollapsed ? Textos.Principal_Playlist_Plegado : Textos.Principal_Playlist_Abierto,
            // Nothing to drag between them while either one is folded.
            PlaylistSplitterVisible: !LibraryCollapsed && !PlaylistCollapsed,
            // Live and preview: one box or two. Their rows and heights are the
            // windows' (they depend on the heights the operator dragged).
            OutputMerged: !OutputSplit,
            TopBarCompact: TopBarCompact);
    }
}
