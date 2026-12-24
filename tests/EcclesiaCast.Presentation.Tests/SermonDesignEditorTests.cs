using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>The sermon design editor of the Mac (tanda 28n): WPF's SermonDesignWindow logic, shared.</summary>
public sealed class SermonDesignEditorTests
{
    private static readonly SlideTheme Theme = new() { TextColor = "#FFFFFF", FontFamily = "Segoe UI" };

    /// <summary>Only «#RRGGBB» and «#AARRGGBB», which is enough here.</summary>
    private static (byte R, byte G, byte B)? ColorOf(string? text)
    {
        var hex = text?.Trim().TrimStart('#') ?? string.Empty;
        if (hex.Length is not (6 or 8) || !uint.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out var v))
            return null;
        return ((byte)(v >> 16), (byte)(v >> 8), (byte)v);
    }

    private static SermonDesignEditor New(SermonDesign? design = null, IReadOnlyList<string>? own = null, bool isOwn = false)
    {
        var start = design ?? SermonDesigns.All[0];
        var theme = start.ApplyTo(Theme);
        var labels = new List<string?> { "Título", "Puntos", "Versículo" };
        var sections = new[]
        {
            SermonSlides.Create(SermonFormat.Title, theme.TextColor, "Uno", start),
            SermonSlides.Create(SermonFormat.TitleAndPoints, theme.TextColor, "Dos", start),
            SermonSlides.Create(SermonFormat.Verse, theme.TextColor, design: start),
        };
        return new SermonDesignEditor(new SermonDesignRequest
        {
            Title = "Diseño del sermón «Uno»",
            Song = new Song(),
            Design = start,
            Theme = theme,
            Slides = GallerySlidesForDesign.Pick(labels,
                i => new SlideContent(sections[i].Text, Theme: theme, Override: sections[i].GetOverride()), theme, "Uno"),
            OwnNames = own ?? [],
            IsOwn = isOwn,
        }, ColorOf);
    }

    [Fact]
    public void It_starts_on_the_title_of_the_design_given_completed()
    {
        var editor = New();

        Assert.Equal(SermonDesigns.All[0].Complete(), editor.Design);
        Assert.Equal(0, editor.Kind);
        Assert.Equal(SermonPartKind.Title, editor.Part);
        Assert.Equal($"↺ Volver a «{SermonDesigns.All[0].Name}»", editor.ResetText);
    }

    [Theory]
    [InlineData(0, 0, SermonPartKind.Title)]
    [InlineData(1, 0, SermonPartKind.Heading)]
    [InlineData(1, 1, SermonPartKind.Body)]
    [InlineData(2, 0, SermonPartKind.Verse)]
    [InlineData(2, 1, SermonPartKind.Reference)]
    [InlineData(0, 1, SermonPartKind.Title)]
    public void Each_tab_retouches_its_blocks(int kind, int part, SermonPartKind expected)
    {
        var editor = New();

        editor.ChooseKind(kind);
        editor.ChoosePart(part);

        Assert.Equal(expected, editor.Part);
        Assert.Equal(SermonDesignEditor.Kinds[kind].Parts.Count, editor.Outlines().Count);
        Assert.Single(editor.Outlines(), o => o.IsRetouched);
    }

    [Fact]
    public void The_kinds_are_named_as_in_WPF()
    {
        Assert.Equal(["Diapositiva de título", "Diapositiva de puntos", "Diapositiva de versículo"],
            SermonDesignEditor.Kinds.Select(k => k.Title));
        Assert.Equal(["El título", "El título", "Los puntos", "El versículo", "La cita"],
            SermonDesignEditor.Kinds.SelectMany(k => k.Parts).Select(p => p.Name));
    }

    [Fact]
    public void The_slides_are_dressed_with_the_design_as_it_is_now()
    {
        var editor = New();

        editor.SetPart(new SermonPartChange("Georgia", 99, true, false, false, "#FF0000", HAlign.Left, false, BarPlace.None));
        var dressed = editor.Dressed(0)!;

        Assert.Equal(editor.Design.ApplyTo(editor.Request.Theme).BackgroundColor, dressed.Theme!.BackgroundColor);
        Assert.Equal(editor.Design.ToJson(), SermonDesign.Of(dressed.Theme)!.ToJson());
        Assert.Equal("#FF0000", dressed.Override!.TextColor);
        Assert.Equal(99, dressed.Override.FontSize);
    }

    [Fact]
    public void The_size_is_kept_between_16_and_260_and_a_colour_that_is_not_one_keeps_the_old()
    {
        var editor = New();
        var before = editor.Design.Part(SermonPartKind.Title);

        editor.SetPart(new SermonPartChange(" ", 900, false, false, true, "rojo", before.Align, false, BarPlace.None));
        var part = editor.Design.Part(SermonPartKind.Title);

        Assert.Equal(260, part.Size);
        Assert.Equal(before.Color, part.Color);
        Assert.Equal(before.Font, part.Font);
        Assert.Equal(TextCase.Upper, part.Case);

        editor.SetPart(new SermonPartChange(null, 1, false, false, false, null, before.Align, false, BarPlace.None));
        Assert.Equal(16, editor.Design.Part(SermonPartKind.Title).Size);
    }

    [Theory]
    [InlineData(HAlign.Left, 1000, 140)]
    [InlineData(HAlign.Right, 1000, 780)]
    [InlineData(HAlign.Center, 1000, 460)]
    [InlineData(HAlign.Left, 1800, 60)]
    [InlineData(HAlign.Left, 50, 140)]
    public void A_block_is_put_against_the_side_of_its_alignment(HAlign align, double width, double x)
    {
        var part = new SermonPart(0, 0, 500, 100, 60, "#FFFFFF", Align: align);

        var placed = SermonDesignEditor.Placed(part, width);

        Assert.Equal(x, placed.X);
        Assert.Equal(Math.Max(200, width), placed.Width);
    }

    [Fact]
    public void Changing_the_side_moves_the_block_to_it()
    {
        var editor = New();
        var before = editor.Design.Part(SermonPartKind.Title);
        var other = before.Align == HAlign.Right ? HAlign.Left : HAlign.Right;

        editor.SetPart(new SermonPartChange(null, before.Size, before.Bold, before.Italic, false, before.Color, other, false,
            BarPlace.None));

        Assert.Equal(SermonDesignEditor.Placed(before with { Align = other }, before.Width).X,
            editor.Design.Part(SermonPartKind.Title).X);
    }

    [Fact]
    public void The_place_keeps_the_block_on_the_screen()
    {
        var editor = New();

        editor.Place(top: 2000, width: 0, height: 5000, widthMoved: false);
        var part = editor.Design.Part(SermonPartKind.Title);

        Assert.Equal(1060, part.Height);
        Assert.Equal(20, part.Y);
        Assert.Equal(1020, editor.LoadPart().TopMaximum);
    }

    [Fact]
    public void The_card_and_the_stroke_take_their_colours()
    {
        var editor = New();
        editor.LoadPart();

        editor.PickedFill("#112233");
        editor.PickedBar("#445566");
        var before = editor.Design.Part(SermonPartKind.Title);
        editor.SetPart(new SermonPartChange(null, before.Size, false, false, false, null, before.Align, true, BarPlace.Under));

        var part = editor.Design.Part(SermonPartKind.Title);
        Assert.Equal("#B3112233", part.Fill);
        Assert.Equal("#445566", part.Bar);
        Assert.Equal(BarPlace.Under, part.BarPlace);

        editor.PickedFill("#80112233");
        Assert.Equal("#80112233", editor.Fill);
    }

    [Fact]
    public void A_card_starts_darker_on_a_dark_background_and_lighter_on_a_light_one()
    {
        var dark = New(SermonDesigns.All.First(d => !SermonDesign.IsLight(d.Background)));
        dark.LoadPart();
        Assert.Equal("#40000000", dark.Fill);

        var light = New(SermonDesigns.All.First(d => SermonDesign.IsLight(d.Background)));
        light.LoadPart();
        Assert.Equal("#26000000", light.Fill);
    }

    [Theory]
    [InlineData(0, GradientWay.Side)]
    [InlineData(45, GradientWay.Diagonal)]
    [InlineData(90, GradientWay.Down)]
    [InlineData(170, GradientWay.Side)]
    [InlineData(135, GradientWay.Diagonal)]
    public void The_way_of_the_gradient_is_read_from_its_angle(double angle, GradientWay way)
    {
        var editor = New(SermonDesigns.All[0] with { Angle = angle, Background2 = "#000000" });

        Assert.Equal(way, editor.Background().Way);
    }

    [Fact]
    public void The_background_is_written_as_WPF_writes_it()
    {
        var editor = New(SermonDesigns.All[0] with { Background = "#808080", Background2 = null });

        Assert.Equal("#464646", editor.Background().Background2);
        Assert.False(editor.Background().Gradient);

        editor.SetBackground(false, " #102030 ", true, "#405060", GradientWay.Diagonal);
        Assert.Equal("#102030", editor.Design.Background);
        Assert.Equal("#405060", editor.Design.Background2);
        Assert.Equal(45, editor.Design.Angle);

        editor.SetBackground(true, "nada", false, "#405060", GradientWay.Side);
        Assert.True(editor.Design.Transparent);
        Assert.Equal("#102030", editor.Design.Background);
        Assert.Null(editor.Design.Background2);
        Assert.Equal(0, editor.Design.Angle);
    }

    [Fact]
    public void Using_it_only_here_untouched_gives_back_the_design_as_it_came()
    {
        var editor = New();

        Assert.Same(editor.Request.Design, editor.OnlyHere().Design);
        Assert.False(editor.OnlyHere().SaveAsNew);
    }

    [Fact]
    public void Using_it_only_here_retouched_names_it_retouched()
    {
        var editor = New();
        editor.Place(300, 0, 300, widthMoved: false);

        var answer = editor.OnlyHere();

        Assert.Equal($"{SermonDesigns.All[0].Name} (retocado)", answer.Design.Name);
        Assert.Equal($"Retocado a partir de «{SermonDesigns.All[0].Name}»", answer.Design.Description);

        editor.Reset();
        Assert.Equal(editor.Start, editor.Design);
    }

    [Fact]
    public void A_new_design_starts_as_a_free_my_design_and_asks_before_replacing()
    {
        var editor = New(own: ["Mi diseño", "Jóvenes"]);
        Assert.Equal("Mi diseño 2", editor.SuggestedName);

        var asked = new List<string>();
        var answer = editor.SaveAsNew(start =>
        {
            asked.Add(start);
            return asked.Count == 1 ? " jóvenes " : "Retiro";
        }, name => name == "jóvenes" ? false : null);

        Assert.Equal(["Mi diseño 2", "jóvenes"], asked);
        Assert.Equal("Retiro", answer!.NewName);
        Assert.Equal("Retiro", answer.Design.Name);
        Assert.False(answer.Replace);
    }

    [Fact]
    public void A_new_design_with_a_taken_name_replaces_it_when_asked_and_stops_on_cancel()
    {
        var editor = New(own: ["Jóvenes"]);

        var replaced = editor.SaveAsNew(_ => "Jóvenes", _ => true);
        Assert.True(replaced!.Replace);

        Assert.Null(editor.SaveAsNew(_ => "Jóvenes", _ => null));
        Assert.Null(editor.SaveAsNew(_ => null, _ => true));
        Assert.Equal(editor.SuggestedName, editor.SaveAsNew(_ => "  ", _ => true)!.NewName);
    }

    [Fact]
    public void A_design_of_its_own_starts_the_new_name_on_its_own_name()
    {
        var own = SermonDesigns.All[1] with { Name = "Jóvenes" };

        Assert.Equal("Jóvenes", New(own, ["Jóvenes"], isOwn: true).SuggestedName);
    }
}
