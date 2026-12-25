using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Ui;

namespace EcclesiaCast.Core.Tests.Presentation;

/// <summary>What the slide designer works out: sizes of pictures, typed numbers and pictures brought in.</summary>
public sealed class SlideEditingTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    public SlideEditingTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData(1, 1)]
    [InlineData(0.5, 0.5)]
    [InlineData(1, 1.5)] // a 3:2 screen: drawn taller, as the box over 1920×1080 is
    public void A_circle_resized_by_percent_stays_round_on_the_slide(double scaleX, double scaleY)
    {
        var circle = new SlideElement(ElementKind.Circle, 0, 0, 300, 300);

        var height = circle.HeightFor(600 * scaleX, scaleX, scaleY);

        Assert.Equal(600, height / scaleY, 6);
    }

    [Fact]
    public void A_side_not_typed_keeps_its_size_however_thin()
    {
        // The field shows the rounded number of what the canvas has.
        Assert.Equal(3.2, SlideElement.TypedSide(typed: 6, now: 3.2, scale: 0.5, most: 540));
        Assert.Equal(50, SlideElement.TypedSide(typed: 100, now: 3.2, scale: 0.5, most: 540));
        Assert.Equal(0.5, SlideElement.TypedSide(typed: 0, now: 3.2, scale: 0.5, most: 540));
        Assert.Equal(540, SlideElement.TypedSide(typed: 5000, now: 3.2, scale: 0.5, most: 540));
    }

    [Theory]
    [InlineData("1.15", true)]
    [InlineData(" 92 ", true)]
    [InlineData("NaN", false)]
    [InlineData("Infinity", false)]
    [InlineData("1e999", false)]
    [InlineData("-", false)]
    public void Only_a_number_is_taken_as_one(string text, bool taken) =>
        Assert.Equal(taken, NumberText.TryParse(text, out _));

    private static readonly byte[] Png =
    [
        0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10,
        0, 0, 0, 2, (byte)'I', (byte)'D', (byte)'A', (byte)'T', 1, 2, 0, 0, 0, 0,
        0, 0, 0, 0, (byte)'I', (byte)'E', (byte)'N', (byte)'D', 0, 0, 0, 0,
    ];

    // A header with a thumbnail's end mark inside, then the picture.
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF, 0xE1, 0, 4, 0xFF, 0xD9, 0xFF, 0xDA, 0, 2, 1, 2, 3, 0xFF, 0xD9, 9];

    private static readonly byte[] Bmp = [(byte)'B', (byte)'M', 10, 0, 0, 0, 1, 2, 3, 4];

    private string File_(string name, byte[] bytes)
    {
        var path = Path.Combine(_folder, name);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    [Fact]
    public void A_picture_cut_short_is_not_whole()
    {
        foreach (var (name, bytes, cut) in new[] { ("a.png", Png, 14), ("a.jpg", Jpg, 4), ("a.bmp", Bmp, 3) })
        {
            Assert.True(SlideImages.IsWhole(File_(name, bytes)), name);
            Assert.False(SlideImages.IsWhole(File_(name, bytes[..^cut])), name + " cut");
        }
    }

    [Fact]
    public void A_bitmap_that_says_a_wrong_size_is_whole_when_its_picture_is()
    {
        // 2×2 of 24 bits: a header of 54 and two rows of 8 bytes. It says it is 5000 long.
        var bmp = new byte[70];
        (bmp[0], bmp[1], bmp[2], bmp[3]) = ((byte)'B', (byte)'M', 0x88, 0x13);
        (bmp[10], bmp[14], bmp[18], bmp[22], bmp[28]) = (54, 40, 2, 2, 24);

        Assert.True(SlideImages.IsWhole(File_("a.bmp", bmp)));
        Assert.False(SlideImages.IsWhole(File_("cut.bmp", bmp[..^3])));
    }

    [Fact]
    public void Another_kind_of_picture_is_left_to_the_decoder()
    {
        // A WebP or a GIF with the name of a JPG, as some programs save them.
        Assert.True(SlideImages.IsWhole(File_("w.jpg", [.. "RIFF\0\0\0\0WEBPVP8 "u8])));
        Assert.True(SlideImages.IsWhole(File_("g.png", [.. "GIF89a"u8, 1, 0, 1, 0])));
        Assert.Throws<NotSupportedException>(() => SlideImages.Import(File_("w.webp", [1]), _folder));
    }

    [Fact]
    public void A_full_disk_leaves_no_half_picture_with_the_name_of_the_whole_one()
    {
        var source = Path.Combine(_folder, "logo.png");
        File.WriteAllBytes(source, [1, 2, 3, 4]);
        var images = Path.Combine(_folder, "imagenes");

        Assert.Throws<IOException>(() => SlideImages.Import(source, images, out _, (path, bytes) =>
        {
            File.WriteAllBytes(path, bytes[..2]);
            throw new IOException("disk full");
        }));
        Assert.Empty(Directory.GetFiles(images));

        var name = SlideImages.Import(source, images, out var added);
        Assert.True(added);
        Assert.Equal(4, new FileInfo(Path.Combine(images, name)).Length);
    }

    [Fact]
    public void Nothing_outside_the_folder_is_ever_taken_out()
    {
        var library = Path.Combine(_folder, "imagenes");
        var original = File_("mine.png", Png);
        var name = SlideImages.Import(original, library);
        var sibling = File_(name, Png);

        SlideImages.DropUnused(["mine.png", original, "../" + name, name], [], library);

        Assert.True(File.Exists(original));
        Assert.True(File.Exists(sibling));
        Assert.False(File.Exists(Path.Combine(library, name)));
    }

    [Theory]
    [InlineData(false, false, false, false)] // the screen was on before the pattern
    [InlineData(true, false, true, true)]    // the pattern turned it on
    [InlineData(true, true, true, false)]    // and the operator went live on it
    [InlineData(true, false, false, false)]  // or turned it off by hand
    public void The_pattern_only_takes_with_it_a_screen_nobody_took(bool turnedOn, bool taken, bool isOn, bool goesOff)
    {
        var screen = new PatternScreen();
        if (turnedOn)
            screen.TurnedOn();
        if (taken)
            screen.Taken();

        Assert.Equal(goesOff, screen.GoesOff(isOn));
        Assert.False(screen.GoesOff(true)); // once: the next pattern starts again
    }

    /// <summary>What goes on by itself puts something up without taking the screen from the pattern.</summary>
    [Theory]
    [InlineData(false, true)]  // the pattern still has it
    [InlineData(true, false)]  // the operator had taken it before
    public void What_goes_on_by_itself_leaves_the_screen_with_whoever_had_it(bool taken, bool goesOff)
    {
        var screen = new PatternScreen();
        screen.TurnedOn();
        if (taken)
            screen.Taken();

        screen.ByItself(screen.Taken); // whatever goes up takes the screen

        Assert.Equal(goesOff, screen.GoesOff(isOn: true));
    }

    [Theory]
    [InlineData(50, 1920, 1920, 50)]
    [InlineData(50, 480, 1920, 12.5)]
    [InlineData(500, 960, 1920, 50)]
    [InlineData(50, 0, 1920, 0)] // not laid out yet
    [InlineData(50, 480, 0, 0)]
    public void The_blur_of_a_small_preview_is_in_its_proportion(double amount, double shown, double canvas, double expected) =>
        Assert.Equal(expected, PreviewBlur.Amount(amount, shown, canvas));

    [Fact]
    public void Only_the_pictures_brought_and_not_used_are_taken_out()
    {
        var library = Path.Combine(_folder, "imagenes");
        var had = SlideImages.Import(File_("one.png", Png), library, out var first);
        SlideImages.Import(File_("same.png", Png), library, out var again);
        var used = SlideImages.Import(File_("two.jpg", Jpg), library, out _);
        var unused = SlideImages.Import(File_("three.bmp", Bmp), library, out _);
        Assert.Equal((true, false), (first, again));

        SlideImages.DropUnused([used, unused], [used, null], library);

        Assert.True(File.Exists(Path.Combine(library, had)));
        Assert.True(File.Exists(Path.Combine(library, used)));
        Assert.False(File.Exists(Path.Combine(library, unused)));
    }
}
