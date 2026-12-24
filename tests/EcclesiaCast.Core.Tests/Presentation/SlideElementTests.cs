using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Tests.Updates;

namespace EcclesiaCast.Core.Tests.Presentation;

public class SlideElementTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"ecclesiacast-elements-test-{Guid.NewGuid():N}");

    public SlideElementTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }

    private static readonly SlideElement Logo = new(ElementKind.Image, 100, 100, 400, 200, Image: "logo.png");

    [Fact]
    public void A_new_picture_keeps_its_proportion_and_takes_at_most_half_the_screen()
    {
        var big = SlideElement.Picture("a.png", 4000, 1000);
        var small = SlideElement.Picture("b.png", 120, 80);

        Assert.Equal((960, 240), (big.Width, big.Height));
        Assert.Equal((120, 80), (small.Width, small.Height));
        Assert.Equal(480, big.X);
    }

    [Theory]
    [InlineData(600, 200, 600, 300)]
    [InlineData(400, 100, 200, 100)]
    [InlineData(4000, 200, 1920, 960)]
    public void A_picture_is_resized_without_being_deformed(double width, double height, double w, double h) =>
        Assert.Equal((w, h), Logo.Proportional(width, height));

    [Fact]
    public void A_rectangle_takes_the_size_asked()
    {
        Assert.Equal((500d, 90d), SlideElement.Fresh(ElementKind.Rectangle).Proportional(500, 90));
    }

    [Fact]
    public void On_a_wider_screen_a_picture_keeps_its_shape_and_a_rectangle_stretches()
    {
        var wide = SlideCanvas.ForRatio(2.5);

        var picture = Logo.On(wide);
        var card = (Logo with { Kind = ElementKind.Rectangle }).On(wide);

        Assert.Equal(2.0, picture.Width / picture.Height, 3);
        Assert.Equal(400 * wide.ScaleX, card.Width, 3);
        Assert.Equal(card.X + card.Width / 2, picture.X + picture.Width / 2, 3);
    }

    [Fact]
    public void A_slide_keeps_its_elements_through_saving_and_is_not_empty_with_them()
    {
        var over = new SlideOverride(Elements: [Logo with { Shadow = new ElementShadow(), Border = new ElementBorder(6, "#FF0000") }]);
        var section = new SongSection();
        section.SetOverride(over);

        Assert.False(over.IsEmpty);
        Assert.Equal(over.FreeElements, section.GetOverride()!.FreeElements);
    }

    [Fact]
    public void Copying_a_format_leaves_each_slide_its_own_pictures()
    {
        var source = new SlideOverride(FontSize: 80, Elements: [Logo]);
        var target = new SlideOverride(Elements: [Logo with { Image = "otro.png" }]);

        var copied = SlideFormats.CopyFormat(source, target)!;

        Assert.Equal("otro.png", Assert.Single(copied.FreeElements).Image);
        Assert.Equal(80, copied.FontSize);
    }

    [Fact]
    public void A_picture_is_copied_in_once_under_a_name_of_its_contents()
    {
        var folder = Path.Combine(_root, "imagenes");
        var first = Path.Combine(_root, "logo.PNG");
        var same = Path.Combine(_root, "otra-vez.png");
        File.WriteAllBytes(first, [1, 2, 3]);
        File.WriteAllBytes(same, [1, 2, 3]);

        var name = SlideImages.Import(first, folder);

        Assert.Equal(name, SlideImages.Import(same, folder));
        Assert.Single(Directory.GetFiles(folder));
        Assert.EndsWith(".png", name);
        Assert.Throws<NotSupportedException>(() => SlideImages.Import(Path.Combine(_root, "x.exe"), folder));
    }

    [Theory]
    [InlineData("0123456789abcdef0123456789abcdef.png", true)]
    [InlineData("C:x.png", false)]
    [InlineData("..\\0123456789abcdef0123456789abcd.png", false)]
    [InlineData("0123456789abcdef0123456789abcdef.exe", false)]
    [InlineData("0123456789abcdef0123456789abcdef", false)]
    public void Only_the_names_the_program_gives_are_trusted(string name, bool trusted) =>
        Assert.Equal(trusted, SlideImages.IsName(name));

    [Fact]
    public void A_design_saved_goes_to_another_slide_keeping_what_that_one_says()
    {
        var layouts = new OwnSlideLayouts(new MemorySettings());
        var designed = new SlideOverride(100, 100, 800, 400, Elements: [Logo],
            Boxes: [SlideTextBox.Fresh("Título de ejemplo"), SlideTextBox.Fresh("Pie de ejemplo")]);

        layouts.Add(designed, "Anuncio");
        layouts.Add(designed, "anuncio");
        var saved = layouts.All;
        var applied = OwnSlideLayouts.Apply(saved[0].Look, new SlideOverride(Boxes: [SlideTextBox.Fresh("Domingo 10 h")]));

        Assert.Equal(["Anuncio", "anuncio 2"], saved.Select(l => l.Name));
        Assert.Equal(["Domingo 10 h", "Pie de ejemplo"], applied.TextBoxes.Select(b => b.Text));
        Assert.Equal(Logo, Assert.Single(applied.FreeElements));
        Assert.Equal(100, applied.BoxX);
        Assert.True(layouts.Delete("Anuncio"));
        Assert.Single(layouts.All);
    }

    [Fact]
    public void A_design_saved_leaves_every_slide_its_own_background()
    {
        var layouts = new OwnSlideLayouts(new MemorySettings());
        layouts.Add(new SlideOverride(100, 100, 800, 400, Elements: [Logo], BackgroundMediaId: 7), "Anuncio");
        var look = Assert.Single(layouts.All).Look;

        Assert.Null(look.BackgroundMediaId);
        Assert.Equal(9, OwnSlideLayouts.Apply(look, new SlideOverride(BackgroundMediaId: 9)).BackgroundMediaId);
        Assert.Null(OwnSlideLayouts.Apply(look, null).BackgroundMediaId);
    }
}
