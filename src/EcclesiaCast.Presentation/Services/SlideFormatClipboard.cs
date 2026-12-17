using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The format copied with «Copiar formato», in the slide grid or in the
/// sermon editor: one place, so it can be copied in one and pasted in the other.
/// </summary>
public static class SlideFormatClipboard
{
    /// <summary>The label of the slide it was copied from (it says the kind) and its design.</summary>
    public static (string Label, SlideOverride? Format)? Current { get; private set; }

    public static void Copy(string label, SlideOverride? format) => Current = (label, format);

    /// <summary>The copied format goes on a slide with this label: the same kind of slide.</summary>
    public static bool FitsOn(string? label) => Current is { } c && SlideFormats.SameKind(c.Label, label);

    /// <summary>What the menus call the kind copied: «Título», «Versículo»…</summary>
    public static string? KindName => Current?.Label.Trim();
}
