using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Presentation.Services;

/// <summary>What the editor opens first, besides the slides.</summary>
public enum SermonLookStart
{
    None,
    Theme,
}

/// <summary>
/// The look of a song or a sermon from inside its editor: the gallery of looks
/// («🎨 Diseño…» in a sermon, «🎨 Tema…» in a song) and the theme editor. The
/// editor asks through these and draws its slides with the answer. For a
/// sermon it also carries what the verses of the Bible need.
/// </summary>
public sealed class SermonLook
{
    /// <summary>The cards of the gallery, with the one waiting for «Guardar» (if any) marked as on.</summary>
    public required Func<LookChoice?, IReadOnlyList<LookChoice>> Choices { get; init; }

    /// <summary>Shows the gallery of looks; null when it is closed without choosing.</summary>
    public required Func<LookGalleryRequest, LookGalleryAnswer?> ChooseLook { get; init; }

    /// <summary>
    /// Opens the theme editor on the theme of the song or the sermon (saving
    /// first the look passed, if one is still waiting) and gives back the
    /// theme it has afterwards.
    /// </summary>
    public required Func<LookChoice?, SlideTheme> EditTheme { get; init; }

    /// <summary>
    /// A sermon's design editor (tanda I), over the slides given (a title,
    /// points and a verse as they are in the editor), saving first the look
    /// passed, if one is still waiting. The sermon's theme afterwards, or null
    /// when it was cancelled. Null for a song.
    /// </summary>
    public Func<LookChoice?, IReadOnlyList<GallerySlide>, SlideTheme?>? EditDesign { get; init; }

    /// <summary>
    /// The song's own background as a picture, for the gallery (null: none);
    /// the picture the screen knows how to draw (see <see cref="IImageFactory"/>).
    /// </summary>
    public object? Backdrop { get; init; }

    /// <summary>What the editor opens as soon as it is on screen (the right click on the list asks for this).</summary>
    public SermonLookStart StartWith { get; init; }

    /// <summary>Set by the editor: its slides, saved or not, have an announcement with a QR code.</summary>
    public Func<bool>? HasQrSlide { get; set; }

    /// <summary>The look chosen in the editor, still to be saved on «Guardar».</summary>
    public LookChoice? PendingChoice { get; set; }

    /// <summary>The theme editor was opened: the theme may have changed even if the editor is cancelled.</summary>
    public bool ThemeChanged { get; set; }

    // ── Versículos de la Biblia ──────────────────────────────────

    /// <summary>The Bible's theme, for the verses in the Bible's look. Null when there is no Bible.</summary>
    public SlideTheme? BibleTheme { get; init; }

    /// <summary>The abbreviation of the Bible in use («RVR»), for the caption of the verses in the Bible's look.</summary>
    public string? Version { get; init; }

    /// <summary>
    /// Asks for a passage (title, message, what the window starts with, and
    /// whether it also asks the verses per slide and the look). It does not
    /// close on a passage that is not there: it says why. Null if cancelled.
    /// </summary>
    public Func<string, string, VersesRequest, bool, VersesRequest?>? AskVerses { get; init; }

    /// <summary>A passage as typed, read with the names of the Bible in use; null if it is not one.</summary>
    public Func<string, BibleReference?>? ReadPassage { get; init; }

    /// <summary>The verses of a passage in the Bible in use, as they are shown (empty when there are none).</summary>
    public Func<BibleReference, IReadOnlyList<BibleVerseResult>>? GetVerses { get; init; }

    /// <summary>
    /// The verses of a passage in another Bible, by its abbreviation («NTV»),
    /// for the second version of a passage. Empty when that Bible is not there.
    /// </summary>
    public Func<BibleReference, string, IReadOnlyList<BibleVerseResult>>? GetVersesIn { get; init; }

    /// <summary>Verses can be added from the editor: there is a Bible to take them from.</summary>
    public bool HasBible => AskVerses is not null && ReadPassage is not null && GetVerses is not null;
}
