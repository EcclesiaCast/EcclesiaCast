using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// The sermon formats of the song designer on the Mac (tanda 28n): what WPF's
/// designer does with a sermon (SongDesignerWindow.xaml.cs), done by the
/// shared view model the Avalonia window uses.
/// </summary>
public sealed class SongDesignerSermonTests
{
    private static readonly SlideTheme Theme = new()
    {
        FontFamily = "Segoe UI",
        MaxFontSize = 92,
        MarginHorizontal = 110,
        MarginVertical = 80,
        TextColor = "#FFFFFF",
    };

    private static Song Sermon(params SongSection[] sections) =>
        new() { Title = "La gracia", IsSermon = true, Sections = [.. sections] };

    private static SongDesignerViewModel New(Song song, SlideTheme? theme = null) =>
        new(song, theme ?? Theme, new FixedColorPicker("#123456"), new NoFonts());

    /// <summary>A design as text: the records hold lists, which compare by reference.</summary>
    private static string Json(SlideOverride? over) => System.Text.Json.JsonSerializer.Serialize(over);

    private static SongSection Made(SermonFormat format, string? title = null) =>
        SermonSlides.Create(format, Theme.TextColor, title);

    [Fact]
    public void The_new_slide_menu_offers_WPFs_formats_in_its_order()
    {
        Assert.Equal(
            ["Título", "Título y texto", "Título y puntos", "Título, puntos y texto", "Versículos de la Biblia…",
             "Anuncio con QR…", "En blanco"],
            SongDesignerViewModel.SermonFormats.Select(f => f.Name));
    }

    [Theory]
    [InlineData(SermonFormat.Title, "Título", false)]
    [InlineData(SermonFormat.TitleAndText, "Texto", false)]
    [InlineData(SermonFormat.TitleAndPoints, "Puntos", false)]
    [InlineData(SermonFormat.TitlePointsAndText, "Puntos y texto", false)]
    [InlineData(SermonFormat.Verse, "Versículo", false)]
    [InlineData(SermonFormat.Blank, "Diapositiva", true)]
    public void A_format_adds_its_slide_after_the_chosen_one_as_WPF_makes_it(SermonFormat format, string label, bool write)
    {
        var song = Sermon(Made(SermonFormat.Title, "La gracia"), Made(SermonFormat.TitleAndPoints));
        var vm = New(song);

        var (at, opensToWrite) = vm.InsertSermonSlide(0, format);

        Assert.Equal(1, at);
        Assert.Equal(write, opensToWrite);
        Assert.Equal(3, vm.SlideCount);
        Assert.Equal(label, vm.SlideLabel(1));
        var expected = SermonSlides.Create(format, Theme.TextColor, design: SermonDesign.Of(Theme));
        Assert.Equal(Json(expected.GetOverride()), Json(vm.OverrideOf(1)));
        Assert.Equal(expected.Text, vm.BuildSlide(1).MainText);
    }

    [Fact]
    public void A_slide_of_a_format_wears_the_sermons_design()
    {
        var design = SermonDesigns.All[1];
        var theme = design.ApplyTo(Theme);
        var vm = New(Sermon(Made(SermonFormat.Title)), theme);

        var (at, _) = vm.InsertSermonSlide(0, SermonFormat.TitleAndPoints);

        Assert.Equal(
            Json(SermonSlides.Create(SermonFormat.TitleAndPoints, theme.TextColor, design: SermonDesign.Of(theme)).GetOverride()),
            Json(vm.OverrideOf(at)));
    }

    [Fact]
    public void A_slide_of_a_format_is_saved_even_untouched_and_an_empty_blank_one_is_not()
    {
        var song = Sermon(Made(SermonFormat.Title, "La gracia"));
        var vm = New(song);

        vm.InsertSermonSlide(0, SermonFormat.TitleAndPoints);
        vm.InsertSermonSlide(1, SermonFormat.Blank);
        vm.Save();

        Assert.Equal(["Título", "Puntos"], song.Sections.Select(s => s.Label));
        Assert.Equal([0, 1], song.Sections.Select(s => s.Order));
    }

    [Fact]
    public void A_sermon_slide_may_end_up_with_no_words_of_its_own()
    {
        var song = Sermon(Made(SermonFormat.TitleAndPoints));
        var vm = New(song);

        vm.SelectSlide(0);
        vm.CommitEdit(0, "   ");
        vm.Save();

        Assert.Equal(string.Empty, song.Sections[0].Text);
    }

    [Fact]
    public void Applying_the_format_goes_only_to_the_slides_of_the_same_kind_and_keeps_their_words()
    {
        var first = Made(SermonFormat.TitleAndPoints, "Uno");
        var title = Made(SermonFormat.Title, "La gracia");
        var second = Made(SermonFormat.TitleAndPoints, "Dos");
        var song = Sermon(first, title, second);
        var vm = New(song);

        vm.SelectSlide(0);
        vm.ApplyStyle(0, new SongStyleForm("Georgia", 50, true, false, "#FF0000", HAlign.Right, VAlign.Top));
        var titleBefore = vm.OverrideOf(1);
        vm.ApplyToAll(0);

        Assert.Same(titleBefore, vm.OverrideOf(1));
        Assert.Equal(Json(SlideFormats.CopyFormat(vm.OverrideOf(0), second.GetOverride())), Json(vm.OverrideOf(2)));
        Assert.Equal("#FF0000", vm.OverrideOf(2)!.TextColor);
        Assert.Equal("Dos", vm.OverrideOf(2)!.TextBoxes[0].Text);

        vm.Save();
        Assert.Equal("#FF0000", song.Sections[2].GetOverride()!.TextColor);
    }

    [Fact]
    public void Resetting_a_sermon_slide_brings_back_its_format_with_its_words()
    {
        var slide = Made(SermonFormat.TitleAndPoints, "Mi título");
        var song = Sermon(slide);
        var vm = New(song);

        vm.SelectSlide(0);
        vm.SetBoxGeometry(0, 10, 10, 200, 100);
        vm.AddTextBox(0);
        var reset = vm.ResetSlide(0);

        Assert.Equal(-1, vm.SelectedBox);
        Assert.Equal(Json(SermonSlides.Restore("Puntos", reset, Theme.TextColor, SermonDesign.Of(Theme))), Json(reset));
        Assert.Equal("Mi título", reset.TextBoxes[0].Text);
        Assert.Equal(120, reset.BoxX);
    }

    /// <summary>The pictures and the slide's own background are not its format: no reset takes them away.</summary>
    [Theory]
    [InlineData("Puntos", null)]
    [InlineData("Versículo", VerseLook.Sermon)]
    [InlineData("Versículo", VerseLook.Bible)]
    [InlineData("Mía", null)]
    public void Resetting_a_sermon_slide_keeps_its_pictures_and_its_background(string label, VerseLook? look)
    {
        var slide = new SongSection { Label = label, Text = "Algo" };
        var verses = look is { } l ? new SlideVerses("p1", 43, "Juan", 3, 16, 16) { Look = l } : null;
        slide.SetOverride(new SlideOverride(TextColor: "#FF0000", Verses: verses, BackgroundMediaId: 7,
            Elements: [new SlideElement(ElementKind.Circle, 10, 20, 300, 300)]));
        var song = Sermon(slide);
        var vm = New(song);

        vm.SelectSlide(0);
        vm.ResetSlide(0);
        vm.Save();

        var saved = song.Sections[0].GetOverride()!;
        Assert.NotEqual("#FF0000", saved.TextColor);
        Assert.Equal(7, saved.BackgroundMediaId);
        Assert.Equal(ElementKind.Circle, Assert.Single(saved.FreeElements).Kind);
    }

    [Fact]
    public void Resetting_a_slide_with_no_format_puts_it_back_under_the_theme()
    {
        var song = Sermon(new SongSection { Label = "Mía", Text = "Algo" });
        var vm = New(song);

        vm.SelectSlide(0);
        vm.ApplyStyle(0, new SongStyleForm("Georgia", 50, true, false, "#FF0000", HAlign.Right, VAlign.Top));
        var reset = vm.ResetSlide(0);

        Assert.Null(reset.TextColor);
        Assert.Equal(Theme.MarginHorizontal, reset.BoxX);
    }

    [Fact]
    public void The_words_of_a_verse_are_not_written_but_its_boxes_are()
    {
        var verse = Made(SermonFormat.Verse);
        verse.SetOverride(verse.GetOverride()! with
        {
            Verses = new SlideVerses("p1", 43, "Juan", 3, 16, 16),
        });
        var vm = New(Sermon(verse));

        vm.SelectSlide(0);
        Assert.False(vm.CanWrite(0));
        vm.SelectedBox = 0;
        Assert.True(vm.CanWrite(0));
    }

    [Fact]
    public void A_sermons_boxes_are_named_as_in_WPF()
    {
        var vm = New(Sermon(Made(SermonFormat.TitleAndPoints)));

        vm.SelectSlide(0);

        Assert.Equal(["Texto principal", "Cuadro 1"], vm.BoxNames(0));
        Assert.Equal("Sermón: La gracia", vm.SermonTitle);
        vm.SelectedBox = 0;
        Assert.Contains(vm.Ghosts(0), g => g.Label == "Texto");
    }

    [Fact]
    public void A_song_keeps_its_names_and_its_reset()
    {
        var song = new Song
        {
            Title = "Cántico",
            Sections = [new SongSection { Label = "Coro", Text = "Estribillo" }],
        };
        var vm = New(song);

        vm.SelectSlide(0);

        Assert.False(vm.IsSermon);
        Assert.Null(vm.SermonTitle);
        Assert.Equal(["Letra de la canción"], vm.BoxNames(0));
    }

    [Fact]
    public void The_marks_are_those_of_WPF_without_the_returns()
    {
        var (text, start, changed) = SongDesignerViewModel.ToggleMarks("uno\r\ndos", 0, 7, numbered: false);

        Assert.Equal(Bullets.Toggle("uno\ndos", 0, 7), (text, start, changed));
        Assert.StartsWith(Bullets.Mark, text);
    }
}
