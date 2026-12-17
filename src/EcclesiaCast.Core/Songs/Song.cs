namespace EcclesiaCast.Core.Songs;

public sealed class Song
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Artist { get; set; } = string.Empty;
    public string? Copyright { get; set; }

    /// <summary>
    /// A sermon or talk made in the design editor, not a song: it is stored the
    /// same way (slides, theme, background, playlist, trash, copies) but listed
    /// in its own tab, and its slides are never cut by lines.
    /// </summary>
    public bool IsSermon { get; set; }

    /// <summary>
    /// The theme this song uses: null follows the main song theme; otherwise a
    /// shared theme chosen for it, or the song's own theme (one whose
    /// <see cref="Themes.SlideTheme.OwnerSongId"/> is this song).
    /// </summary>
    public int? ThemeId { get; set; }

    /// <summary>
    /// A background of its own (an image or a video of the media bar): it goes
    /// on the screen by itself when the song does, instead of the one that was
    /// there or one drawn at random. Null: no background of its own.
    /// </summary>
    public int? BackgroundMediaId { get; set; }

    /// <summary>
    /// A background of its own of colour or gradient (tanda R), written as
    /// <see cref="Themes.BackgroundFill"/> keeps it; null: none. A song has
    /// one background of its own or the other: choosing this one takes
    /// <see cref="BackgroundMediaId"/> away, and the other way round.
    /// </summary>
    public string? BackgroundFill { get; set; }

    /// <summary>
    /// The shape its design editors draw it in when the screen is not 16:9
    /// (tanda U): true the screen's, false 16:9. Null: not asked yet. It only
    /// changes what the editors show; the boxes are always kept over 1920×1080.
    /// </summary>
    public bool? DesignOnScreenShape { get; set; }

    /// <summary>When the song joined the library, for the "recently added" list.</summary>
    public DateTime AddedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// Last time this song went on the projector, or null if it never has.
    /// It is what lets the church find the songs it has stopped singing.
    /// </summary>
    public DateTime? LastProjectedAt { get; set; }

    /// <summary>When the song went to the trash (UTC); null while it is in the library.</summary>
    public DateTime? DeletedAt { get; set; }

    public List<SongSection> Sections { get; set; } = [];
}
