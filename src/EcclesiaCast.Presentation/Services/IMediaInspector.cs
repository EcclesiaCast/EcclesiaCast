using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Presentation.Services;

/// <summary>Opens the media properties (Inspector) dialog.</summary>
public interface IMediaInspector
{
    /// <summary>
    /// Edits the item in place; returns true if saved. The library is passed
    /// in so the operator can choose another item to fill the screen behind
    /// this one, and the brightness of a tab, which adds to the media's own.
    /// </summary>
    bool Edit(MediaItem item, IReadOnlyList<string> categories, IReadOnlyList<MediaItem> library,
        Func<string, int> tabBrightness);

    /// <summary>
    /// Asks what the tab decides for all its media (right click on a tab →
    /// Configurar). Null when the operator cancelled. <paramref name="presentation"/>
    /// says whether the tab opens as a presentation in the central grid, and
    /// comes back with the operator's answer; <paramref name="stream"/> the same
    /// for «📡 Sale en la transmisión».
    /// </summary>
    MediaTabRule? EditTabRule(string tab, MediaTabRule current, ref bool presentation, ref bool stream);
}
