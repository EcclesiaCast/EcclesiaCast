using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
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

    /// <summary>The sample song with a frame, a circle and a line on its chorus, and a card in its box (batch 28ab).</summary>
    public static Song SongWithElements()
    {
        var song = Song();
        var chorus = song.Sections[1];
        var over = chorus.GetOverride()!;
        chorus.SetOverride(over with
        {
            Boxes = [over.TextBoxes[0] with { Fill = "#B31D4ED8", Shadow = new ElementShadow(), Border = new ElementBorder() }],
            Elements =
            [
                new SlideElement(ElementKind.Rounded, 240, 260, 1440, 440, Color: "#7C3AED", Opacity: 0.6, Behind: true,
                    Shadow: new ElementShadow(0.8, 20, 30), Border: new ElementBorder(6, "#F4B942")),
                new SlideElement(ElementKind.Circle, 1480, 60, 240, 240, Color: "#10B981"),
                new SlideElement(ElementKind.Line, 560, 780, 800, 40, Color: "#FFFFFF", Thickness: 10),
            ],
        });
        return song;
    }

    /// <summary>The theme of the sample sermon: the song's, wearing the first ready design (tanda 28n).</summary>
    public static SlideTheme SermonTheme() => SermonDesigns.All[0].ApplyTo(SongTheme());

    /// <summary>
    /// A sermon of four slides made with the formats (tanda 28n): its title,
    /// a slide of points, one of title and text, and a verse written by hand,
    /// all in <see cref="SermonTheme"/>'s design.
    /// </summary>
    public static Song Sermon()
    {
        var theme = SermonTheme();
        var design = SermonDesign.Of(theme);
        var title = SermonSlides.Create(SermonFormat.Title, theme.TextColor, "La gracia que alcanza", design);
        var points = SermonSlides.Create(SermonFormat.TitleAndPoints, theme.TextColor, "Tres verdades", design);
        points.Text = "• Somos amados\n• Somos perdonados\n• Somos enviados";
        var text = SermonSlides.Create(SermonFormat.TitleAndText, theme.TextColor, "Para pensar", design);
        text.Text = "La gracia no es un premio: es un regalo que cambia la vida.";
        var verse = SermonSlides.Create(SermonFormat.Verse, theme.TextColor, design: design);
        verse.Text = "Porque por gracia sois salvos por medio de la fe";
        verse.SetOverride(verse.GetOverride()! with
        {
            Boxes = [verse.GetOverride()!.TextBoxes[0] with { Text = "Efesios 2:8" }],
        });

        Song sermon = new() { Title = "La gracia que alcanza", IsSermon = true, Sections = [title, points, text, verse] };
        for (var i = 0; i < sermon.Sections.Count; i++)
            sermon.Sections[i].Order = i;
        return sermon;
    }

    /// <summary>The Bible the sample sermon's editor brings its verses from: «RVR», one chapter of John.</summary>
    private static IReadOnlyList<BibleVerseResult> JohnThree(BibleReference reference)
    {
        string[] words =
        [
            "Porque de tal manera amó Dios al mundo, que ha dado á su Hijo unigénito, para que todo aquel que en él cree, no se pierda, mas tenga vida eterna.",
            "Porque no envió Dios á su Hijo al mundo para que condene al mundo, mas para que el mundo sea salvo por él.",
            "El que en él cree, no es condenado; mas el que no cree, ya es condenado, porque no creyó en el nombre del unigénito Hijo de Dios.",
        ];
        var first = reference.VerseStart ?? 16;
        var last = Math.Min(18, reference.VerseEnd ?? first);
        return [.. Enumerable.Range(first, Math.Max(0, last - first + 1)).Where(v => v >= 16)
            .Select(v => new BibleVerseResult(43, "Juan", 3, v, words[v - 16]))];
    }

    /// <summary>
    /// What the main window gives the sermon editor to bring Bible verses from
    /// (tanda 28n-bis): a Bible called «RVR» with John 3:16-18, in the sermon's
    /// own look or the Bible's.
    /// </summary>
    public static SermonLook BibleLook() => new()
    {
        Choices = _ => [],
        ChooseLook = _ => null,
        EditTheme = _ => SermonTheme(),
        BibleTheme = new SlideTheme
        {
            Name = "Biblia", Kind = ThemeKind.Bible, BackgroundColor = "#101820", TextColor = "#F2EBDD", FontFamily = "Georgia",
        },
        Version = "RVR",
        AskVerses = (_, _, start, _) => start,
        ReadPassage = text => text.Contains("Juan 3", StringComparison.Ordinal) ? new BibleReference(43, 3, 16, 18) : null,
        GetVerses = JohnThree,
        GetVersesIn = (_, _) => [],
    };

    /// <summary>
    /// <see cref="Sermon"/> with John 3:16-18 brought in from the Bible after
    /// its points, one verse to a slide in the sermon's design (tanda 28n-bis).
    /// </summary>
    public static Song SermonWithVerses()
    {
        var sermon = Sermon();
        var theme = SermonTheme();
        var verses = SermonSlides.FromVerses(
            JohnThree(new BibleReference(43, 3, 16, 18)), 1, theme.TextColor, SermonDesign.Of(theme), VerseLook.Sermon, "RVR",
            passage: "juan3");
        sermon.Sections.InsertRange(2, verses);
        for (var i = 0; i < sermon.Sections.Count; i++)
            sermon.Sections[i].Order = i;
        return sermon;
    }

    /// <summary>
    /// What the sermon design editor opens with over <see cref="Sermon"/>, as
    /// the main window asks for it: the design it wears, its title, points and
    /// verse, and two designs of the church's own.
    /// </summary>
    public static SermonDesignRequest DesignRequest()
    {
        var sermon = Sermon();
        var theme = SermonTheme();
        var labels = sermon.Sections.Select(s => (string?)s.Label).ToList();
        return new SermonDesignRequest
        {
            Title = $"Diseño del sermón «{sermon.Title}»",
            Song = sermon,
            Design = SermonDesign.Of(theme)!,
            Theme = theme,
            Slides = GallerySlidesForDesign.Pick(labels,
                i => new SlideContent(sermon.Sections[i].Text, Theme: theme, Override: sermon.Sections[i].GetOverride()),
                theme, sermon.Title),
            OwnNames = ["Jóvenes", "Navidad"],
        };
    }

    /// <summary>
    /// The gallery of designs over <see cref="Sermon"/>, as the main window
    /// asks for it: the ready designs and one of the church's own, the one
    /// it wears marked, and its slides of each kind (tanda 28n).
    /// </summary>
    public static LookGalleryRequest GalleryRequest(SlideCanvas? canvas = null)
    {
        var sermon = Sermon();
        var theme = SermonTheme();
        var labels = sermon.Sections.Select(s => (string?)s.Label).ToList();
        var picked = LookSamples.Pick(labels, 0, sermon: true);
        var slides = picked
            .Select(i => new GallerySlide(sermon.Sections[i].Label,
                new SlideContent(sermon.Sections[i].Text, Theme: theme, Override: sermon.Sections[i].GetOverride()),
                sermon.Sections[i].GetOverride()))
            .ToList();
        GallerySlides.AddSermonExamples(slides, labels, theme, sermon.Title);
        var own = SermonDesigns.All[4] with { Name = "Jóvenes", Description = "El de los sábados" };
        return new LookGalleryRequest
        {
            Title = $"Diseño del sermón «{sermon.Title}»",
            IsSermon = true,
            Choices = LookChoices.ForSermon(theme, false, null, [own]),
            Slides = slides,
            Canvas = canvas ?? SlideCanvas.Design,
        };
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
