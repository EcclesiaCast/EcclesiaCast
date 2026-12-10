using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.App.Services;

/// <summary>What the sermon editor opens first, besides the slides.</summary>
public enum SermonLookStart
{
    None,
    Design,
    Theme,
}

/// <summary>
/// «Diseño del sermón…» and «Tema del sermón…» from inside the sermon editor.
/// The editor asks through these and draws its slides with the answer.
/// </summary>
public sealed class SermonLook
{
    /// <summary>Offers the ready-made designs: the index in <see cref="SermonDesigns.All"/>, or -1.</summary>
    public required Func<int> ChooseDesign { get; init; }

    /// <summary>
    /// Opens the theme editor on the sermon's theme (saving first the design
    /// passed, if one is still waiting) and gives back the theme the sermon
    /// has afterwards.
    /// </summary>
    public required Func<SermonDesign?, SlideTheme> EditTheme { get; init; }

    /// <summary>What the editor opens as soon as it is on screen (the right click on the list asks for this).</summary>
    public SermonLookStart StartWith { get; init; }

    /// <summary>The design chosen in the editor, still to become the sermon's theme when it is saved.</summary>
    public SermonDesign? PendingDesign { get; set; }

    /// <summary>The theme editor was opened: the sermon's theme may have changed even if the editor is cancelled.</summary>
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

    /// <summary>Verses can be added from the editor: there is a Bible to take them from.</summary>
    public bool HasBible => AskVerses is not null && ReadPassage is not null && GetVerses is not null;
}
