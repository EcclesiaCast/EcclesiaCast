using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// Designing in the shape of the screen (batch 28ac): the canvas of the
/// designer takes the shape, and everything is still kept over 1920×1080.
/// </summary>
public sealed class DesignShapeGeometryTests
{
    /// <summary>16:9, an LED of 3:2, a vertical screen, a wide LED, and one whose numbers do not come out even.</summary>
    private static readonly double[] All = [16d / 9, 1152d / 768, 9d / 16, 2.5, 1.37];

    public static IEnumerable<object[]> Shapes => All.Select(ratio => new object[] { ratio });

    private static SongDesignerViewModel New(double ratio)
    {
        var song = new Song
        {
            Title = "Cántico",
            Sections = [new SongSection { Label = "Verso 1", Text = "Uno" }, new SongSection { Label = "Coro", Text = "Dos" }],
        };
        var theme = new SlideTheme { FontFamily = "Arial", MaxFontSize = 92, MarginHorizontal = 0, MarginVertical = 0 };
        var vm = new SongDesignerViewModel(song, theme, new FixedColorPicker(null), new NoFonts())
        {
            Canvas = SlideCanvas.ForRatio(ratio),
        };
        vm.SelectSlide(0);
        return vm;
    }

    private static ThemePreviewBox Box(SongDesignerViewModel vm) => vm.PreviewBox(vm.OverrideOf(0)!);

    [Theory]
    [MemberData(nameof(Shapes))]
    public void A_box_across_the_screen_fills_the_canvas_and_can_be_pushed_against_the_edges(double ratio)
    {
        var vm = New(ratio);
        var box = Box(vm);

        Assert.Equal(vm.Canvas.Width / 2, box.Width, 6);
        Assert.Equal(vm.Canvas.Height / 2, box.Height, 6);
        // A hair wider than the canvas (1920 × 1479 / 1920) must not throw.
        var pushed = box.Nudged(1, 1, fine: false).MovedTo(500, 500);
        Assert.Equal((0, 0), (Math.Round(pushed.X, 6), Math.Round(pushed.Y, 6)));
        vm.CommitBox(0, pushed);
        Assert.Equal((0d, 0d, 1920d, 1080d), vm.BoxRect(vm.OverrideOf(0)!));
    }

    /// <summary>Every place, in every shape, read and written back a hundred times over: nothing drifts.</summary>
    [Fact]
    public void Going_through_every_shape_and_back_moves_nothing()
    {
        var vm = New(16d / 9);
        vm.AddTextBox(0);
        vm.SetBoxGeometry(0, 137, 911, 643, 77);
        vm.AddElement(0, SlideElement.Picture("logo.png", 300, 170) with { X = 31, Y = 1, Width = 333.33, Height = 188.89 });
        var before = vm.OverrideOf(0)!;

        for (var round = 0; round < 100; round++)
        {
            foreach (var ratio in All)
            {
                vm.Canvas = SlideCanvas.ForRatio(ratio);
                for (var box = -1; box < 2; box++)
                {
                    vm.SelectedBox = box;
                    var here = Box(vm);
                    Assert.Equal(vm.Canvas, here.Canvas);
                    vm.CommitBox(0, here);
                }
            }
        }

        var after = vm.OverrideOf(0)!;
        Assert.Equal(before.TextBoxes, after.TextBoxes);
        Assert.Equal(before.FreeElements, after.FreeElements);
        Assert.Equal((before.BoxX, before.BoxY, before.BoxWidth, before.BoxHeight), (after.BoxX, after.BoxY, after.BoxWidth, after.BoxHeight));
    }

    /// <summary>The numbers of «Caja» are always over 1920×1080, whatever the shape: typed, shown and kept the same.</summary>
    [Theory]
    [MemberData(nameof(Shapes))]
    public void What_is_typed_is_what_is_kept_and_shown(double ratio)
    {
        var vm = New(ratio);
        vm.CommitBox(0, vm.TypedChosen(0, Box(vm), 200, 300, 960, 270));

        Assert.Equal((200d, 300d, 960d, 270d), vm.BoxRect(vm.OverrideOf(0)!));
        Assert.Equal((200d, 300d, 960d, 270d, 50d), SongDesignerViewModel.BoxInfo(Box(vm)));

        vm.CommitBox(0, SongDesignerViewModel.AlignBox("CC", Box(vm)));
        Assert.Equal((480d, 405d, 960d, 270d), vm.BoxRect(vm.OverrideOf(0)!));
        vm.CommitBox(0, SongDesignerViewModel.AlignBox("HR", Box(vm)));
        vm.CommitBox(0, SongDesignerViewModel.AlignBox("VB", Box(vm)));
        Assert.Equal((960d, 810d, 960d, 270d), vm.BoxRect(vm.OverrideOf(0)!));

        vm.CommitBox(0, vm.PercentChosen(0, Box(vm), 80));
        Assert.Equal((1536d, 864d), (vm.OverrideOf(0)!.BoxWidth, vm.OverrideOf(0)!.BoxHeight));
    }

    /// <summary>A picture keeps the proportion of the file however it is resized, on every shape.</summary>
    [Theory]
    [MemberData(nameof(Shapes))]
    public void A_picture_is_never_deformed(double ratio)
    {
        var vm = New(ratio);
        vm.AddElement(0, SlideElement.Picture("logo.png", 800, 400));

        void Whole(string how)
        {
            var e = vm.ChosenElement(0)!;
            Assert.True(Math.Abs(e.Width / e.Height - 2) < 0.01, $"{how}: {e.Width} x {e.Height}");
            var drawn = e.On(vm.Canvas);
            Assert.True(Math.Abs(drawn.Width / drawn.Height - 2) < 0.01, $"{how}: {drawn.Width} x {drawn.Height}");
            Assert.True(drawn.X >= -1 && drawn.Y >= -1 && drawn.X + drawn.Width <= vm.Canvas.Width + 1
                        && drawn.Y + drawn.Height <= vm.Canvas.Height + 1, $"{how}: {drawn}");
        }

        foreach (var handle in new[] { "NW", "N", "NE", "W", "E", "SW", "S", "SE" })
        {
            foreach (var by in new[] { 60, -35 })
            {
                vm.CommitBox(0, vm.ResizeChosen(0, Box(vm), handle, by, by));
                Whole($"{handle} {by}");
            }
        }

        foreach (var percent in new[] { 30, 100, 12 })
        {
            vm.CommitBox(0, vm.PercentChosen(0, Box(vm), percent));
            Whole($"{percent} %");
        }

        vm.CommitBox(0, vm.TypedChosen(0, Box(vm), 10, 10, 700, vm.ChosenElement(0)!.Height));
        Whole("typed");
        Assert.Equal(700, vm.ChosenElement(0)!.Width);
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void The_click_finds_the_box_where_it_is_drawn(double ratio)
    {
        var vm = New(ratio);
        vm.AddTextBox(0);
        vm.SetBoxGeometry(0, 1500, 900, 300, 100);
        var box = Box(vm);

        Assert.Equal(0, vm.BoxAt(0, box.X + 1, box.Y + 1));
        Assert.Equal(0, vm.BoxAt(0, box.X + box.Width - 1, box.Y + box.Height - 1));
        Assert.Equal(-1, vm.BoxAt(0, box.X - 2, box.Y + 1));
        Assert.Equal(-1, vm.BoxAt(0, box.X + 1, box.Y - 2));
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void The_whole_canvas_fits_in_the_room_there_is(double ratio)
    {
        var vm = New(ratio);
        var zoom = vm.FitZoom(700, 400)!.Value;

        Assert.True(zoom * vm.Canvas.Width / 2 <= 700 && zoom * vm.Canvas.Height / 2 <= 400);
        Assert.True(zoom * vm.Canvas.Width / 2 > 670 || zoom * vm.Canvas.Height / 2 > 380);
    }

    /// <summary>The gallery opened from the designer is drawn in the shape being designed in.</summary>
    [Fact]
    public void The_gallery_takes_the_shape_of_the_designer()
    {
        LookGalleryRequest? asked = null;
        var song = new Song { Title = "Cántico", Sections = [new SongSection { Label = "Verso 1", Text = "Uno" }] };
        var look = new SermonLook
        {
            Choices = _ => [], EditTheme = _ => new SlideTheme(),
            ChooseLook = request =>
            {
                asked = request;
                return null;
            },
        };
        var vm = new SongDesignerViewModel(song, new SlideTheme(), new FixedColorPicker(null), new NoFonts(), look)
        {
            Canvas = SlideCanvas.ForRatio(1.5),
        };

        vm.ChooseLook(0);

        Assert.Equal(SlideCanvas.ForRatio(1.5), asked!.Canvas);
    }

    [Fact]
    public void The_shape_is_written_with_the_decimal_sign_of_the_language()
    {
        Assert.Equal("2,5:1", DesignShapes.NameOf(SlideCanvas.ForRatio(2.5)));
        Assert.Equal("3:2", DesignShapes.NameOf(SlideCanvas.ForRatio(1.5)));
    }

    [Fact]
    public void The_outlines_of_a_sermon_design_are_placed_on_the_canvas()
    {
        var sermon = new Song { Title = "Gracia", IsSermon = true };
        var editor = new SermonDesignEditor(new SermonDesignRequest
        {
            Title = "", Song = sermon, Design = SermonDesigns.All[0], Theme = new SlideTheme(),
            Slides = [new GallerySlide("Título", new SlideContent("Gracia"), null)],
        }, _ => null);
        var canvas = SlideCanvas.ForRatio(9d / 16);

        foreach (var (plain, placed) in editor.Outlines().Zip(editor.Outlines(canvas)))
            Assert.Equal(canvas.Place(plain.X, plain.Y, plain.Width, plain.Height), (placed.X, placed.Y, placed.Width, placed.Height));
        Assert.Null(sermon.DesignOnScreenShape);
    }
}
