using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Presentation.Services;

/// <summary>Opens the full-song ProPresenter-style design editor.</summary>
public interface ISongDesigner
{
    /// <summary>
    /// Edits the song's per-slide design in place (mutates each section's
    /// override). Returns true if the operator saved.
    /// </summary>
    /// <param name="look">For a sermon: choosing its design and its theme from the editor.</param>
    bool Edit(Song song, SlideTheme resolvedTheme, int selectIndex, SermonLook? look = null);

    /// <summary>
    /// The gallery of looks (a sermon's designs, a song's themes and ready-made
    /// looks) over whichever window asked. Null when it is closed without choosing.
    /// </summary>
    LookGalleryAnswer? ChooseLook(LookGalleryRequest request);

    /// <summary>
    /// The sermon design editor (tanda I): the title, points and verse slides
    /// retouched one by one. The design as it was left, or null if cancelled.
    /// </summary>
    SermonDesignAnswer? EditSermonDesign(SermonDesignRequest request);
}
