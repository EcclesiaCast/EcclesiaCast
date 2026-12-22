using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The eight ready designs of the name plates on the Avalonia screen (batch 28m).</summary>
public sealed class NamePlateArtTests
{
    private static NamePlateStyle Design(NamePlateDesign design) =>
        NamePlateStyle.Presets.Single(s => s.Design == design);

    private static NamePlate PlateOf(NamePlateStyle style, string link = "") =>
        new("Juan Pérez", "Predicación", StyleName: style.Name) { Style = style, Link = link };

    private static SlideView Drawn(NamePlate? plate, out SlideDrawing drawing, string lyric = "Cantad alegres al Señor")
    {
        var view = new SlideView { AnimateTransitions = false, Slide = new SlideContent(lyric) };
        drawing = new SlideDrawing(view);
        view.NamePlate = plate;
        drawing.Settle();
        return view;
    }

    private static T Named<T>(SlideView view, string name) where T : Control =>
        view.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    private static IEnumerable<string> Words(Visual root) =>
        root.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? "");

    public static TheoryData<NamePlateDesign> ReadyDesigns() =>
        [.. Enum.GetValues<NamePlateDesign>().Where(d => d != NamePlateDesign.Classic)];

    [AvaloniaTheory]
    [MemberData(nameof(ReadyDesigns))]
    public void Each_ready_design_is_drawn_with_the_words_of_the_plate_in_place_of_the_classic_card(NamePlateDesign design)
    {
        var view = Drawn(PlateOf(Design(design)), out var drawing);
        using var _ = drawing;

        var host = Named<Border>(view, "NamePlateArtHost");
        Assert.True(host.IsVisible);
        Assert.False(Named<Border>(view, "NamePlateCard").IsVisible);
        Assert.NotNull(host.Child);
        Assert.True(host.Bounds.Width > 150 && host.Bounds.Height > 80);

        var words = Words(host).ToList();
        Assert.Contains(words, w => w.Equals("Juan Pérez", StringComparison.OrdinalIgnoreCase));
        // «Elegante» spaces the role's capitals (WPF has no letter spacing).
        Assert.Contains(words, w => w.Replace(" ", "").Equals("Predicación", StringComparison.OrdinalIgnoreCase));
    }

    [AvaloniaFact]
    public void The_classic_plate_does_not_use_the_art()
    {
        var view = Drawn(PlateOf(NamePlateStyle.Classic), out var drawing);
        using var _ = drawing;

        Assert.False(Named<Border>(view, "NamePlateArtHost").IsVisible);
        Assert.Null(Named<Border>(view, "NamePlateArtHost").Child);
        Assert.True(Named<Border>(view, "NamePlateCard").IsVisible);
    }

    [AvaloniaFact]
    public void The_slides_words_go_off_while_a_plate_is_up_and_come_back_after()
    {
        var view = Drawn(PlateOf(NamePlateStyle.Classic), out var drawing);
        using var _ = drawing;
        Assert.Equal(0, Named<Grid>(view, "WordsLayer").Opacity);

        view.NamePlate = null;
        drawing.Settle();

        Assert.Equal(1, Named<Grid>(view, "WordsLayer").Opacity);
        Assert.Null(Named<Border>(view, "NamePlateArtHost").Child);
    }

    [AvaloniaFact]
    public void The_size_of_the_style_grows_the_whole_plate_from_the_corner_it_sits_in()
    {
        var big = Design(NamePlateDesign.Blocks) with { Scale = 150 };
        var view = Drawn(PlateOf(big), out var drawing);
        using var _ = drawing;

        var layer = Named<Grid>(view, "NamePlateLayer");
        var group = Assert.IsType<Avalonia.Media.TransformGroup>(layer.RenderTransform);
        var size = group.Children.OfType<Avalonia.Media.ScaleTransform>().First();
        Assert.Equal(1.5, size.ScaleX);
        Assert.Equal(1.5, size.ScaleY);
        Assert.Equal(new RelativePoint(0, 1, RelativeUnit.Relative), layer.RenderTransformOrigin);

        var right = Design(NamePlateDesign.Social) with { Scale = 100 };
        view.NamePlate = PlateOf(right);
        drawing.Settle();
        Assert.Equal(new RelativePoint(1, 1, RelativeUnit.Relative), layer.RenderTransformOrigin);
        Assert.Equal(1, size.ScaleX);
    }

    public static TheoryData<NamePlateDesign> AllDesigns() => [.. Enum.GetValues<NamePlateDesign>()];

    [AvaloniaTheory]
    [MemberData(nameof(AllDesigns))]
    public void At_the_biggest_size_a_long_name_wraps_and_the_plate_stays_on_the_screen(NamePlateDesign design)
    {
        // WPF scales the plate's layout: at 200 % it has half the room and its
        // words wrap. A drawn scale must be given that room or it runs off the side.
        foreach (var align in Enum.GetValues<NamePlateAlign>())
        {
            var style = NamePlateStyle.Presets.First(s => s.Design == design) with { Scale = 200, Align = align };
            var plate = new NamePlate(
                "Juan Pérez de la Santísima Trinidad y de todos los santos del cielo",
                "Pastor de jóvenes, adolescentes, matrimonios y familias de la congregación",
                StyleName: style.Name) { Style = style };
            var view = Drawn(plate, out var drawing);
            using var _ = drawing;

            var layer = Named<Grid>(view, "NamePlateLayer");
            var root = Named<Grid>(view, "RootCanvas");
            var topLeft = layer.TranslatePoint(default, root)!.Value;
            var bottomRight = layer.TranslatePoint(new Point(layer.Bounds.Width, layer.Bounds.Height), root)!.Value;
            Assert.True(topLeft.X >= -0.5, $"{design} {align}: left edge at {topLeft.X}");
            Assert.True(bottomRight.X <= 1920.5, $"{design} {align}: right edge at {bottomRight.X}");
            Assert.True(bottomRight.X - topLeft.X > layer.Bounds.Width * 1.9, $"{design} {align}: not drawn at 200 %");
        }
    }

    [AvaloniaFact]
    public void The_label_of_the_plate_is_drawn_and_without_one_the_style_brings_its_own()
    {
        var card = Design(NamePlateDesign.PhotoCard);
        var plain = Drawn(PlateOf(card), out var d1);
        using var _1 = d1;
        Assert.DoesNotContain(Words(Named<Border>(plain, "NamePlateArtHost")), w => w == "MINISTERIO DE ALABANZA");

        var tagged = Drawn(PlateOf(card) with { Tag = "Ministerio de alabanza" }, out var d2);
        using var _2 = d2;
        Assert.Contains(Words(Named<Border>(tagged, "NamePlateArtHost")), w => w == "MINISTERIO DE ALABANZA");

        // «El mensaje de hoy» is the style's own: spaced letters.
        var message = Drawn(PlateOf(Design(NamePlateDesign.Message)), out var d3);
        using var _3 = d3;
        Assert.Contains(Words(Named<Border>(message, "NamePlateArtHost")),
            w => w == string.Join(' ', "EL MENSAJE DE HOY".ToCharArray()));
    }

    [AvaloniaFact]
    public void The_qr_code_of_the_link_is_drawn_dark_on_white_and_without_a_link_there_is_none()
    {
        var social = Design(NamePlateDesign.Social);
        var without = Drawn(PlateOf(social), out var d1);
        using var _1 = d1;
        Assert.Empty(Named<Border>(without, "NamePlateArtHost").GetVisualDescendants().OfType<Viewbox>());

        var with = Drawn(PlateOf(social, "https://ecclesiacast.org"), out var d2);
        using var _2 = d2;
        var qr = Named<Border>(with, "NamePlateArtHost").GetVisualDescendants().OfType<Viewbox>().Single();
        Assert.Equal(220, qr.Width);
        var canvas = Assert.IsType<Canvas>(qr.Child);
        var modules = NamePlateGlyphs.QrModules("https://ecclesiacast.org")!;
        Assert.Equal(modules.GetLength(0), canvas.Width);
        Assert.Equal(Avalonia.Media.Brushes.White, canvas.Background);
        Assert.Single(canvas.Children.OfType<Avalonia.Controls.Shapes.Path>());
    }

    [Fact]
    public void The_qr_modules_follow_the_link_and_a_blank_one_has_none()
    {
        Assert.Null(NamePlateGlyphs.QrModules(null));
        Assert.Null(NamePlateGlyphs.QrModules("   "));

        var a = NamePlateGlyphs.QrModules("https://ecclesiacast.org")!;
        var b = NamePlateGlyphs.QrModules(" https://ecclesiacast.org ")!;
        Assert.Equal(a.GetLength(0), a.GetLength(1));
        Assert.Equal(a.Cast<bool>(), b.Cast<bool>());
        // A quiet zone of light modules around the code (as WPF draws it), and dark modules inside.
        Assert.False(a[0, 0]);
        Assert.Contains(true, a.Cast<bool>());
        Assert.NotEqual(a.Cast<bool>(), NamePlateGlyphs.QrModules("https://otra.example")!.Cast<bool>());
    }

    [AvaloniaFact]
    public void The_plate_picture_goes_in_the_square_or_the_circle_of_the_design()
    {
        var file = Path_Of_A_Picture();
        try
        {
            var style = Design(NamePlateDesign.GradientPhoto);
            var view = Drawn(PlateOf(style) with { ImagePath = file }, out var drawing);
            using var _ = drawing;

            var host = Named<Border>(view, "NamePlateArtHost");
            Assert.Contains(host.GetVisualDescendants().OfType<Border>(), b => b.Background is Avalonia.Media.ImageBrush);
            // With the picture there is no figure to draw in its place.
            Assert.Empty(host.GetVisualDescendants().OfType<Viewbox>());
        }
        finally
        {
            File.Delete(file);
        }
    }

    [AvaloniaFact]
    public void A_plate_with_no_picture_draws_the_figure_or_the_icon_of_the_style()
    {
        var view = Drawn(PlateOf(Design(NamePlateDesign.Song)), out var drawing);
        using var _ = drawing;

        var host = Named<Border>(view, "NamePlateArtHost");
        // The music circle: one icon, drawn as one filled shape.
        var shapes = host.GetVisualDescendants().OfType<Viewbox>().Single().GetVisualDescendants()
            .OfType<Avalonia.Controls.Shapes.Path>().ToList();
        Assert.Single(shapes);
    }

    [AvaloniaFact]
    public void The_ready_designs_sit_where_the_style_puts_them()
    {
        var view = Drawn(PlateOf(Design(NamePlateDesign.Social)), out var drawing);
        using var _ = drawing;

        var layer = Named<Grid>(view, "NamePlateLayer");
        Assert.Equal(HorizontalAlignment.Right, layer.HorizontalAlignment);
        // As wide as the screen leaves it beside its margin (WPF: 1920, and the room there is).
        Assert.Equal(1920 - 90, layer.MaxWidth);
        Assert.Equal(new Thickness(0, 0, 90, 100), layer.Margin);
    }

    [AvaloniaTheory]
    [MemberData(nameof(ReadyDesigns))]
    public void Each_design_goes_to_the_stream_page_as_a_transparent_picture(NamePlateDesign design)
    {
        var file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"placa-{Guid.NewGuid():N}.png");
        try
        {
            NamePlateArt.SavePng(PlateOf(Design(design), "https://ecclesiacast.org"), Design(design), file);

            using var stream = File.OpenRead(file);
            using var picture = Avalonia.Media.Imaging.WriteableBitmap.Decode(stream);
            Assert.True(picture.PixelSize.Width > 150 && picture.PixelSize.Height > 80);
            using var frame = picture.Lock();
            var pixels = new byte[frame.RowBytes * frame.Size.Height];
            System.Runtime.InteropServices.Marshal.Copy(frame.Address, pixels, 0, pixels.Length);
            // Something is drawn (opaque pixels) and the picture is not a block: there is clear space too.
            var alphas = Enumerable.Range(0, pixels.Length / 4).Select(i => pixels[(i * 4) + 3]).ToList();
            Assert.Contains(alphas, a => a == 255 || a > 128);
            Assert.Contains(alphas, a => a < 255);
        }
        finally
        {
            File.Delete(file);
        }
    }

    private static string Path_Of_A_Picture()
    {
        var file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"placa-{Guid.NewGuid():N}.png");
        using (var bitmap = new Avalonia.Media.Imaging.WriteableBitmap(
                   new PixelSize(8, 8), new Vector(96, 96), Avalonia.Platform.PixelFormat.Bgra8888))
            bitmap.Save(file, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        return file;
    }
}
