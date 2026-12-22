using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.ScreenSamples;

/// <summary>
/// One slide of each sermon format (tanda 28n), drawn by both benches in the
/// slide view of each program at a fifth of the screen, in the order of
/// «➕ Nueva diapositiva» and in the design of the sample sermon
/// (<see cref="DesignerSamples.SermonTheme"/>). The two screen benches compile
/// this same file.
/// </summary>
internal static class SermonSamples
{
    /// <summary>The columns of the sample.</summary>
    public const int Columns = 3;

    /// <summary>The size of each screen (as <see cref="PlateSamples"/>).</summary>
    public const double CellWidth = 400;

    public const double CellHeight = 225;

    /// <summary>The words the slide «En blanco» is given, so it shows something.</summary>
    public const string BlankWords = "Una diapositiva en blanco, escrita a mano";

    /// <summary>Each format of <see cref="SermonSlides.Formats"/>, as it is made in the sample sermon.</summary>
    public static IReadOnlyList<(string Name, SlideContent Slide)> Formats()
    {
        var theme = DesignerSamples.SermonTheme();
        var design = SermonDesign.Of(theme);
        return SermonSlides.Formats
            .Select(f =>
            {
                var section = SermonSlides.Create(f.Format, theme.TextColor, "La gracia que alcanza", design);
                var words = f.Format == SermonFormat.Blank ? BlankWords : section.Text;
                return (f.Name, new SlideContent(words, Theme: theme, Override: section.GetOverride()));
            })
            .ToList();
    }
}
