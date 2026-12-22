using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// The look of a sermon or a song from inside the designer on the Mac (tanda
/// 28n): «🎨 Diseño…» / «🎨 Tema…» and «✏ Retocar…», as WPF's
/// SongDesignerWindow.Look.cs.
/// </summary>
public sealed class SongDesignerLookTests
{
    private static readonly SlideTheme Theme = new() { Name = "Principal", TextColor = "#FFFFFF", FontFamily = "Segoe UI" };

    private static Song Sermon() => new()
    {
        Title = "La gracia",
        IsSermon = true,
        Sections =
        [
            SermonSlides.Create(SermonFormat.Title, "#FFFFFF", "La gracia"),
            SermonSlides.Create(SermonFormat.TitleAndPoints, "#FFFFFF", "Puntos"),
        ],
    };

    private sealed class Look
    {
        public LookGalleryRequest? Asked;
        public LookGalleryAnswer? Answer;
        public IReadOnlyList<GallerySlide>? DesignSlides;
        public SlideTheme? DesignTheme;
        public int ThemeEdits;

        public SermonLook Make(bool sermon, SermonLookStart start = SermonLookStart.None) => new()
        {
            StartWith = start,
            Choices = pending => LookChoices.ForSermon(Theme, true, pending?.Design, []),
            ChooseLook = request =>
            {
                Asked = request;
                return Answer;
            },
            EditTheme = _ =>
            {
                ThemeEdits++;
                return new SlideTheme { Name = "Retocado", TextColor = "#00FF00", FontFamily = "Segoe UI" };
            },
            EditDesign = !sermon ? null : (_, slides) =>
            {
                DesignSlides = slides;
                return DesignTheme;
            },
        };
    }

    private static SongDesignerViewModel New(Song song, SermonLook look) =>
        new(song, Theme, new FixedColorPicker("#123456"), new NoFonts(), look);

    [Fact]
    public void The_buttons_say_what_WPFs_say()
    {
        var sermon = New(Sermon(), new Look().Make(sermon: true));

        Assert.True(sermon.HasLook);
        Assert.Equal("Retocar el diseño…", sermon.RetouchText);
        Assert.StartsWith("Abre el editor del diseño del sermón", sermon.RetouchHelp);
        Assert.StartsWith("Elegí entre los diseños listos", sermon.LookHelp);
        Assert.StartsWith("Diseño", sermon.LookButtonText);

        var song = New(new Song { Title = "Cántico", Sections = [new SongSection { Label = "Coro", Text = "x" }] },
            new Look().Make(sermon: false));
        Assert.Equal("Retocar letra y colores…", song.RetouchText);
        Assert.StartsWith("Tema", song.LookButtonText);
        Assert.False(New(Sermon(), new Look().Make(sermon: true)).StartsRetouching);
        Assert.True(New(Sermon(), new Look().Make(sermon: true, SermonLookStart.Theme)).StartsRetouching);
    }

    [Fact]
    public void The_gallery_is_asked_from_the_editor_on_its_slides_and_waits_for_saving()
    {
        var look = new Look();
        var song = Sermon();
        var vm = New(song, look.Make(sermon: true));
        var before = song.Sections.Select(s => s.StyleJson).ToList();
        var design = SermonDesigns.All[2];
        look.Answer = new LookGalleryAnswer(
            LookChoices.ForSermon(Theme, true, null, []).First(c => c.Design == design), Retouch: false);

        var retouch = vm.ChooseLook(1);

        Assert.False(retouch);
        Assert.True(look.Asked!.InEditor);
        Assert.True(look.Asked.IsSermon);
        Assert.Equal("Diseño del sermón «La gracia»", look.Asked.Title);
        Assert.Contains(look.Asked.Slides, s => s.Label == "Puntos");
        // Drawn at once, but the sermon is not touched until it is saved.
        Assert.Equal(design.Part(SermonPartKind.Title).Color, vm.OverrideOf(0)!.TextColor);
        Assert.Equal(before, song.Sections.Select(s => s.StyleJson));
        Assert.Equal($"Diseño: {design.Name}…", vm.LookButtonText);

        vm.Save();
        Assert.NotEqual(before, song.Sections.Select(s => s.StyleJson));
    }

    [Fact]
    public void Closing_the_gallery_changes_nothing()
    {
        var look = new Look();
        var song = Sermon();
        var vm = New(song, look.Make(sermon: true));
        var before = Enumerable.Range(0, vm.SlideCount).Select(i => vm.OverrideOf(i)).ToList();

        Assert.False(vm.ChooseLook(0));
        Assert.Equal(before, Enumerable.Range(0, vm.SlideCount).Select(i => vm.OverrideOf(i)));
    }

    [Fact]
    public void Retouching_a_sermon_opens_its_design_editor_and_dresses_the_slides()
    {
        var look = new Look();
        var design = SermonDesigns.All[3];
        look.DesignTheme = design.ApplyTo(Theme);
        var song = Sermon();
        var vm = New(song, look.Make(sermon: true));

        vm.EditTheme();

        Assert.Equal(3, look.DesignSlides!.Count); // title, points and a verse of example
        Assert.Equal(0, look.ThemeEdits);
        Assert.Equal(design.Part(SermonPartKind.Title).Color, vm.OverrideOf(0)!.TextColor);
        vm.Save();
        Assert.Equal(design.Part(SermonPartKind.Title).Color, song.Sections[0].GetOverride()!.TextColor);
    }

    [Fact]
    public void Retouching_a_sermon_and_cancelling_leaves_it_as_it_was()
    {
        var look = new Look();
        var song = Sermon();
        var before = song.Sections.Select(s => s.StyleJson).ToList();
        var vm = New(song, look.Make(sermon: true));

        vm.EditTheme();
        vm.Save();

        Assert.Equal(before, song.Sections.Select(s => s.StyleJson));
    }

    [Fact]
    public void Retouching_a_song_opens_the_theme_editor_and_draws_with_its_theme()
    {
        var look = new Look();
        var vm = New(new Song { Title = "Cántico", Sections = [new SongSection { Label = "Coro", Text = "x" }] },
            look.Make(sermon: false));

        vm.EditTheme();

        Assert.Equal(1, look.ThemeEdits);
        Assert.Equal("#00FF00", vm.BuildSlide(0).Theme!.TextColor);
    }
}
