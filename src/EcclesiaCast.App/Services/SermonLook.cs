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
}
