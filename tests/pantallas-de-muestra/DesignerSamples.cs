using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Stage;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.ScreenSamples;

/// <summary>
/// The sample data of the designers (batch 17b): a song with its slides, the
/// stage arrangements and a name plate. The two screen benches compile this
/// same file. Nothing here touches a library: everything lives in memory.
/// </summary>
internal static class DesignerSamples
{
    /// <summary>The theme the song follows.</summary>
    public static SlideTheme SongTheme() => new()
    {
        Name = "Azul de domingo",
        Kind = ThemeKind.Song,
        BackgroundColor = "#13294B",
        TextColor = "#F8E7B0",
        FontFamily = "Segoe UI",
    };

    /// <summary>
    /// A song of three slides: the first follows the theme, the second has its
    /// own design and a box with the name of the series, the third is plain.
    /// </summary>
    public static Song Song()
    {
        var verse = new SongSection
        {
            Label = "Verso 1",
            Order = 0,
            Text = "Señor, mi Dios, al contemplar los cielos\nel firmamento y las estrellas mil",
        };
        var chorus = new SongSection
        {
            Label = "Coro",
            Order = 1,
            Text = "Mi corazón entona la canción\n¡Cuán grande es Él! ¡Cuán grande es Él!",
        };
        chorus.SetOverride(new SlideOverride
        {
            BoxX = 160,
            BoxY = 200,
            BoxWidth = 1600,
            BoxHeight = 560,
            FontSize = 84,
            Bold = true,
            TextColor = "#FFFFFF",
            Boxes = [new SlideTextBox("Serie: Grandeza", 60, 60, 600, 120, FontSize: 40, Color: "#F4B942")],
        });
        var bridge = new SongSection
        {
            Label = "Verso 2",
            Order = 2,
            Text = "Al recorrer los montes y los valles\ny ver las bellas flores al pasar",
        };

        return new Song { Title = "Cuán grande es Él", Sections = [verse, chorus, bridge] };
    }

    /// <summary>The arrangements of the stage of a first start: «Cantantes» in use.</summary>
    public static IReadOnlyList<StageLayout> StageLayouts() => StageLayoutStore.Defaults();

    /// <summary>The plate written in the «Placas» tab, to see each style with it.</summary>
    public static NamePlate Plate() => new("Juan Pérez", "Pastor", StyleName: "Moderna");

    /// <summary>
    /// The name plate designer over <see cref="Plate"/> and the ready styles. Its clock
    /// and its «after drawing» never run: the bench does not press «Ver cómo entra».
    /// </summary>
    public static NamePlateDesignerViewModel PlateDesigner(IFontCatalog fonts, IColorPicker? colorPicker = null) =>
        new(Plate(), NamePlateStyle.Presets, colorPicker ?? LibrarySamples.Sample.Of<IColorPicker>(), fonts,
            LibrarySamples.Sample.Of<IUiTimerFactory>(), LibrarySamples.Sample.Of<IUiDispatcher>());
}
