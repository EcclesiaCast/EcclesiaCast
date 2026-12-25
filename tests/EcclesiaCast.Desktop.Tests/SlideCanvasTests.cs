using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Stage;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Rendering;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using Path = System.IO.Path;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// What a slide of 1.7.0 projects (batch 28w): pictures and shapes, the words
/// in the second letter, a QR code in a box, the shape of the output, and the
/// quick text beside a name plate. Drawn in memory, as the projector and the cards do.
/// </summary>
public sealed class SlideCanvasTests
{
    private static readonly SlideTheme Theme = new()
    {
        BackgroundColor = "#000000", ShowCaption = false, FontFamily = "Segoe UI", MaxFontSize = 90, TextColor = "#FFFFFF",
        EmphasisColor = "#FFD400",
    };

    private static readonly SlideCanvas Led = SlideCanvas.ForRatio(3.0 / 2);

    private static SlideView View(SlideContent slide, OutputCanvas? canvas = null) =>
        new() { AnimateTransitions = false, CanvasSource = canvas, Slide = slide, State = OutputState.Content };

    private static (int B, int G, int R) At(SlideDrawing drawing, double x, double y) =>
        MediaBrightnessTests.Pixel(drawing.Capture(), (int)x, (int)y);

    /// <summary>One point of a frame that is read many times (<c>MediaBrightnessTests.Pixel</c> closes it).</summary>
    internal static (int B, int G, int R) Peek(WriteableBitmap frame, int x, int y)
    {
        using var pixels = frame.Lock();
        var at = pixels.Address + y * pixels.RowBytes + x * 4;
        var (first, g, third) = (Marshal.ReadByte(at), Marshal.ReadByte(at + 1), Marshal.ReadByte(at + 2));
        return pixels.Format == PixelFormat.Rgba8888 ? (third, g, first) : (first, g, third);
    }

    private static void IsColour(string expected, (int B, int G, int R) pixel)
    {
        var c = Color.Parse(expected);
        Assert.InRange(pixel.R, c.R - 4, c.R + 4);
        Assert.InRange(pixel.G, c.G - 4, c.G + 4);
        Assert.InRange(pixel.B, c.B - 4, c.B + 4);
    }

    private static SlideContent With(params SlideElement[] elements) =>
        new("", Theme: Theme, Override: new SlideOverride { Elements = elements });

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Shapes_are_drawn_where_they_are_on_the_screen_and_on_the_card(bool card)
    {
        var slide = With(
            new SlideElement(ElementKind.Rectangle, 100, 100, 400, 300, Color: "#FF0000", Behind: true),
            new SlideElement(ElementKind.Circle, 800, 100, 600, 300, Color: "#00FF00"),
            new SlideElement(ElementKind.Line, 100, 700, 800, 40, Color: "#0000FF", Thickness: 10));
        Control view = card ? new SlideThumbnail { Width = 1920, Height = 1080, Slide = slide } : View(slide);
        using var drawing = new SlideDrawing(view);

        IsColour("#FF0000", At(drawing, 110, 110));
        // A circle is as big as fits its box, in its middle.
        IsColour("#00FF00", At(drawing, 1100, 250));
        IsColour("#000000", At(drawing, 820, 250));
        // A line runs along the middle of its box, as thick as it says.
        IsColour("#0000FF", At(drawing, 500, 720));
        IsColour("#000000", At(drawing, 500, 705));
    }

    [AvaloniaFact]
    public void One_shape_goes_under_the_words_and_the_other_over_them()
    {
        var slide = new SlideContent("HOLA", Theme: Theme, Override: new SlideOverride
        {
            Elements =
            [
                new SlideElement(ElementKind.Rectangle, 0, 0, 1920, 1080, Color: "#204060", Behind: true),
                new SlideElement(ElementKind.Rectangle, 0, 0, 960, 1080, Color: "#FF0000"),
            ],
        });
        using var drawing = new SlideDrawing(View(slide));
        using var frame = drawing.Capture();

        var left = 0;
        var right = 0;
        for (var x = 600; x < 1320; x += 3)
        for (var y = 480; y < 600; y += 3)
        {
            var (b, g, r) = Peek(frame, x, y);
            if (r > 240 && g > 240 && b > 240)
                _ = x < 960 ? left++ : right++;
        }

        Assert.Equal(0, left);
        Assert.True(right > 50, $"Sólo {right} puntos de letra.");
    }

    /// <summary>A name as the program gives them: any other is not read.</summary>
    private const string Photo = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.png";

    /// <summary>Everything at once, on 16:9 and on an LED, to look at (only with ECCLESIACAST_RENDER_DIR).</summary>
    [AvaloniaFact]
    public void Everything_together_can_be_drawn()
    {
        var shadow = new ElementShadow();
        var slide = SlideContent.FromMarked("Grande es *tu amor*\nSeñor de *los cielos*", theme: Theme, over: new SlideOverride
        {
            Elements =
            [
                new SlideElement(ElementKind.Rounded, 260, 300, 1400, 480, Color: "#204060", Behind: true, Shadow: shadow,
                    Border: new ElementBorder(6, "#FFD400")),
                new SlideElement(ElementKind.Circle, 60, 60, 200, 200, Color: "#C03030", Shadow: shadow),
                new SlideElement(ElementKind.Line, 560, 640, 800, 40),
            ],
            Boxes =
            [
                new SlideTextBox("https://ecclesiacast.org", 1560, 760, 280, 280) { Qr = true, Border = new ElementBorder(8, "#FFD400") },
                new SlideTextBox("Una tarjeta", 100, 860, 500, 120, 60) { Fill = "#703090", Shadow = shadow },
            ],
        });
        using var wide = new SlideDrawing(View(slide));
        using var led = new SlideDrawing(View(slide, new OutputCanvas(Led)));
        using var card = new SlideDrawing(new SlideThumbnail { Width = 960, Height = 540, Slide = slide });
        if (Environment.GetEnvironmentVariable("ECCLESIACAST_RENDER_DIR") is not { Length: > 0 } folder)
            return;
        wide.Save(folder, "todo-16x9");
        led.Save(folder, "todo-led");
        card.Save(folder, "todo-tarjeta");
    }

    [AvaloniaFact]
    public void A_picture_keeps_its_proportion_and_a_missing_one_is_simply_not_there()
    {
        var folder = Directory.CreateTempSubdirectory("ec-imagenes").FullName;
        var before = SlideImages.Folder;
        try
        {
            SlideImages.Folder = folder;
            using (var bitmap = new RenderTargetBitmap(new PixelSize(200, 100)))
            {
                var fill = new Rectangle { Width = 200, Height = 100, Fill = Brushes.Lime };
                fill.Measure(new Size(200, 100));
                fill.Arrange(new Rect(0, 0, 200, 100));
                bitmap.Render(fill);
                bitmap.Save(Path.Combine(folder, Photo), PngBitmapEncoderOptions.Default);
            }

            var slide = With(
                new SlideElement(ElementKind.Image, 100, 100, 400, 400, Image: Photo,
                    Border: new ElementBorder(Color: "#FF0000", Width: 10)),
                new SlideElement(ElementKind.Image, 900, 100, 400, 400, Image: new string('b', Photo.Length - 4) + ".png"));
            using var drawing = new SlideDrawing(View(slide));

            IsColour("#00FF00", At(drawing, 300, 300));
            // 400×200 in the middle of its box, with the stroke round the picture itself.
            IsColour("#FF0000", At(drawing, 300, 204));
            IsColour("#000000", At(drawing, 300, 150));
            IsColour("#000000", At(drawing, 1100, 300));
        }
        finally
        {
            SlideImages.Folder = before;
            Directory.Delete(folder, recursive: true);
        }
    }

    [AvaloniaFact]
    public void The_stream_gets_the_elements_as_a_transparent_picture()
    {
        var png = ThumbnailDecor.ElementsPng(
        [
            new SlideElement(ElementKind.Rectangle, 0, 0, 960, 1080, Color: "#FF0000", Behind: true),
            new SlideElement(ElementKind.Rectangle, 960, 0, 960, 1080, Color: "#00FF00"),
        ], behind: true, SlideCanvas.Design);

        using var stream = new MemoryStream(png);
        using var picture = WriteableBitmap.Decode(stream);
        Assert.Equal(new PixelSize(1920, 1080), picture.PixelSize);
        IsColour("#FF0000", Peek(picture, 100, 100));
        using var pixels = picture.Lock();
        var alpha = Marshal.ReadByte(pixels.Address, 100 * pixels.RowBytes + 1500 * 4 + 3);
        Assert.Equal(0, alpha);
    }

    private static readonly SlideElement Shaded = new(ElementKind.Rectangle, 600, 300, 600, 400, Color: "#FFFFFF",
        Shadow: new ElementShadow(Opacity: 1, Distance: 40, Blur: 4));

    [AvaloniaFact]
    public void The_shadow_of_a_shape_falls_down_and_to_the_right()
    {
        var slide = With(new SlideElement(ElementKind.Rectangle, 0, 0, 1920, 1080, Color: "#00FF00", Behind: true), Shaded);
        using var drawing = new SlideDrawing(View(slide));

        IsColour("#000000", At(drawing, 1212, 500));
        IsColour("#000000", At(drawing, 900, 712));
        IsColour("#00FF00", At(drawing, 588, 500));
        IsColour("#00FF00", At(drawing, 900, 288));
    }

    [AvaloniaFact]
    public void The_stream_gets_the_shadow_of_a_shape_too()
    {
        using var stream = new MemoryStream(ThumbnailDecor.ElementsPng([Shaded], behind: false, SlideCanvas.Design));
        using var picture = WriteableBitmap.Decode(stream);
        using var pixels = picture.Lock();
        int Alpha(int x, int y) => Marshal.ReadByte(pixels.Address, y * pixels.RowBytes + x * 4 + 3);

        Assert.True(Alpha(1212, 500) > 240);
        Assert.True(Alpha(900, 712) > 240);
        Assert.Equal(0, Alpha(588, 500));
    }

    [AvaloniaFact]
    public void The_bold_of_a_box_is_a_real_bold_as_in_wpf()
    {
        var box = new SlideTextBox("Domingo", 100, 100, 800, 200, 60, Bold: true);
        using var drawing = new SlideDrawing(View(new SlideContent("", Theme: Theme, Override: new SlideOverride { Boxes = [box] })));

        var text = Assert.Single(drawing.Host.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Domingo");
        Assert.Equal(FontWeight.Bold, text.FontWeight);
    }

    [AvaloniaFact]
    public void A_qr_box_draws_a_code_and_not_its_link()
    {
        var box = new SlideTextBox("https://ecclesiacast.org", 700, 300, 500, 400, 40) { Qr = true };
        var slide = new SlideContent("", Theme: Theme, Override: new SlideOverride { Boxes = [box] });
        using var drawing = new SlideDrawing(View(slide));

        // Its white margin, and nothing at the sides: it is square.
        IsColour("#FFFFFF", At(drawing, 760, 310));
        IsColour("#000000", At(drawing, 710, 500));
        Assert.DoesNotContain(drawing.Host.GetVisualDescendants().OfType<TextBlock>(), t => t.Text?.Contains("https") == true && t.IsEffectivelyVisible);
    }

    // ── Destacar ─────────────────────────────────────────────────

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_words_between_asterisks_take_the_second_letter_and_colour(bool card)
    {
        var slide = SlideContent.FromMarked("Grande es *tu amor* Señor", theme: Theme);
        Control view = card ? new SlideThumbnail { Width = 1920, Height = 1080, Slide = slide } : View(slide);
        using var drawing = new SlideDrawing(view);
        drawing.Settle();

        var run = Assert.Single(drawing.Host.GetVisualDescendants().OfType<TextBlock>()
            .SelectMany(t => t.Inlines ?? []).OfType<Run>(), r => r.Text == "tu amor");
        Assert.Equal(Color.Parse("#FFD400"), Assert.IsAssignableFrom<ISolidColorBrush>(run.Foreground).Color);

        using var frame = drawing.Capture();
        var yellow = 0;
        for (var x = 0; x < 1920; x += 2)
        for (var y = 400; y < 680; y += 2)
        {
            var (b, g, r) = Peek(frame, x, y);
            if (r > 240 && g is > 200 and < 225 && b < 30)
                yellow++;
        }

        Assert.True(yellow > 100, $"Sólo {yellow} puntos en el color de destacar.");
    }

    [AvaloniaFact]
    public void The_second_letter_counts_for_the_width_of_the_words()
    {
        var metrics = AvaloniaTextMetrics.Current;
        var plain = metrics.Measure("Grande es tu amor", "Segoe UI", 400, false, 80, 5000, null, 1);
        var heavy = metrics.Measure("Grande es tu amor", "Segoe UI", 400, false, 80, 5000, null, 1,
            new TextEmphasis([new TextSpan(10, 7)], "Segoe UI", 900));

        Assert.True(heavy.Width > plain.Width + 2, $"{heavy.Width} contra {plain.Width}");
    }

    // ── La forma de la salida ────────────────────────────────────

    [AvaloniaFact]
    public void The_slide_takes_the_shape_of_its_output_and_follows_it()
    {
        var output = new OutputCanvas(Led);
        var slide = With(new SlideElement(ElementKind.Rectangle, 0, 0, 1920, 1080, Color: "#FF0000"));
        var view = View(slide, output);
        using var drawing = new SlideDrawing(view);

        Assert.Equal(Led, view.CanvasInUse);
        // 3:2 on a 16:9 screen: bars at the sides, and the shape stretched to the canvas.
        IsColour("#FF0000", At(drawing, 960, 5));
        IsColour("#FF0000", At(drawing, 160, 540));
        IsColour("#000000", At(drawing, 100, 540));

        output.SetRatio(16.0 / 9);
        drawing.Settle();
        Assert.Equal(SlideCanvas.Design, view.CanvasInUse);
        IsColour("#FF0000", At(drawing, 100, 540));
    }

    [AvaloniaFact]
    public void A_view_taken_off_the_screen_stops_following_and_catches_up_when_it_is_back()
    {
        var output = new OutputCanvas(Led);
        var view = View(new SlideContent("Hola", Theme: Theme), output);
        var drawing = new SlideDrawing(view);
        drawing.Host.Children.Clear();
        drawing.Settle();

        output.SetRatio(16.0 / 9);
        Assert.Equal(Led, view.CanvasInUse);

        drawing.Host.Children.Add(view);
        drawing.Settle();
        Assert.Equal(SlideCanvas.Design, view.CanvasInUse);
        drawing.Dispose();
    }

    [AvaloniaFact]
    public void The_projected_view_and_the_cards_of_the_grid_follow_the_projector()
    {
        var before = OutputCanvas.Main.Current;
        try
        {
            OutputCanvas.Main.SetRatio(3.0 / 2);
            var card = new SlideThumbnail { Width = 300, Height = 200, FollowsOutput = true, Slide = new SlideContent("Hola", Theme: Theme) };
            var fixedCard = new SlideThumbnail { Width = 300, Height = 200, Slide = new SlideContent("Hola", Theme: Theme) };
            var projected = new ProjectedView();
            using var drawing = new SlideDrawing(new StackPanel { Children = { card, fixedCard, projected } });

            Assert.Equal(Led.Height, card.Layers.Height);
            Assert.Equal(Led.Width, card.Layers.Width);
            Assert.Equal(1920, fixedCard.Layers.Width);
            Assert.Equal(1080, fixedCard.Layers.Height);
            Assert.Same(OutputCanvas.Main, projected.CanvasSource);
        }
        finally
        {
            OutputCanvas.Main.SetRatio(before.Width / before.Height);
        }
    }

    [AvaloniaFact]
    public void The_stage_takes_the_shape_of_its_own_monitor_and_its_mirror_that_of_its_box()
    {
        var before = OutputCanvas.Stage.Current;
        try
        {
            var layout = new StageLayout
            {
                Boxes = [new StageBox { Kind = StageBoxKind.Mirror, X = 0, Y = 0, Width = 1920, Height = 1080 }],
            };
            var stage = new StageView { DataContext = new ProjectionViewModel(new PresentationService(), new EcclesiaCast.Core.Timing.MeetingClocks()), Layout = layout };
            using var drawing = new SlideDrawing(stage);

            OutputCanvas.Stage.SetRatio(4.0 / 3);
            drawing.Settle();

            var shape = SlideCanvas.ForRatio(4.0 / 3);
            var box = Assert.Single(stage.GetVisualDescendants().OfType<StageBoxView>());
            Assert.Equal(shape.Width, box.Width);
            Assert.Equal(shape.Height, box.Height);
            var mirror = Assert.Single(stage.GetVisualDescendants().OfType<ProjectedView>());
            Assert.Equal(shape, mirror.CanvasSource.Current);
            Assert.Equal(SlideCanvas.Design, OutputCanvas.Main.Current);
        }
        finally
        {
            OutputCanvas.Stage.SetRatio(before.Width / before.Height);
        }
    }

    // ── El texto rápido junto a la placa ─────────────────────────

    [AvaloniaFact]
    public void The_quick_text_goes_up_above_the_plate_and_a_song_is_hidden_by_it()
    {
        var words = new SlideContent("El tema del mensaje", Theme: Theme, Override: new SlideOverride
        {
            BoxX = 200, BoxY = 100, BoxWidth = 1500, BoxHeight = 900, AlignV = VAlign.Bottom,
        }) { BesideNamePlate = true };
        var view = View(words);
        using var drawing = new SlideDrawing(view);
        var text = view.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "MainText");
        double Bottom() => text.TranslatePoint(new Point(0, text.Bounds.Height), drawing.Host)!.Value.Y;
        var low = Bottom();

        view.NamePlate = new NamePlate("Juan Pérez", "Pastor");
        drawing.Settle();
        drawing.Settle();
        var plate = view.GetVisualDescendants().OfType<Control>().Single(c => c.Name == "NamePlateLayer");
        var plateTop = plate.TranslatePoint(new Point(0, 0), drawing.Host)!.Value.Y;
        Assert.True(Bottom() <= plateTop, $"La letra termina en {Bottom()} y la placa empieza en {plateTop}.");
        Assert.Equal(1, view.GetVisualDescendants().OfType<Control>().Single(c => c.Name == "WordsLayer").Opacity);

        view.Slide = new SlideContent("Una canción", Theme: Theme);
        drawing.Settle();
        Assert.Equal(0, view.GetVisualDescendants().OfType<Control>().Single(c => c.Name == "WordsLayer").Opacity);

        view.Slide = words;
        view.NamePlate = null;
        drawing.Settle();
        drawing.Settle();
        Assert.Equal(low, Bottom(), 1.0);
    }
}
