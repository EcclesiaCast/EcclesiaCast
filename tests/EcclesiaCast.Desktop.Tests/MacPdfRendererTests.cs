using System.Runtime.InteropServices;
using System.Text;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using EcclesiaCast.Platform.Mac;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The Mac's PDF reader (batch 23b). The arithmetic of a page (its size in
/// pixels, its crop box and its turn) is proved on any system; the drawing
/// itself only on a Mac (GitHub's, in desktop-mac.yml), with a PDF made here:
/// on Windows that test returns at once.
/// </summary>
public sealed class MacPdfRendererTests
{
    [Fact]
    public void A_landscape_page_is_long_edge_wide_and_a_portrait_one_long_edge_tall()
    {
        var wide = PdfPageLayout.For(0, 0, 842, 595, 0, 3840);
        Assert.Equal((3840, 2714), (wide.Width, wide.Height));

        var tall = PdfPageLayout.For(0, 0, 595, 842, 0, 3840);
        Assert.Equal((2714, 3840), (tall.Width, tall.Height));

        var square = PdfPageLayout.For(0, 0, 500, 500, 0, 1000);
        Assert.Equal((1000, 1000), (square.Width, square.Height));
    }

    [Fact]
    public void The_crop_box_fills_the_picture_from_corner_to_corner()
    {
        // A crop box that does not start at (0, 0).
        var layout = PdfPageLayout.For(100, 50, 200, 100, 0, 400);

        Assert.Equal((400, 200), (layout.Width, layout.Height));
        Assert.Equal((0d, 0d), layout.Apply(100, 50));
        Assert.Equal((400d, 200d), layout.Apply(300, 150));
    }

    /// <summary>
    /// /Rotate turns the page clockwise, as a reader shows it: a portrait
    /// page turned a quarter is landscape, and its top left corner ends up at
    /// the top right (pixels with the y going up, as CoreGraphics draws).
    /// </summary>
    [Theory]
    [InlineData(90, 400d, 200d, 400d, 0d)]
    [InlineData(-270, 400d, 200d, 400d, 0d)]
    [InlineData(450, 400d, 200d, 400d, 0d)]
    [InlineData(180, 200d, 0d, 0d, 0d)]
    [InlineData(270, 0d, 0d, 0d, 200d)]
    [InlineData(0, 0d, 400d, 200d, 400d)]
    public void A_turned_page_lands_the_way_a_reader_shows_it(
        int rotation, double topLeftX, double topLeftY, double topRightX, double topRightY)
    {
        // A portrait page, 100 by 200 points, from (10, 20).
        var layout = PdfPageLayout.For(10, 20, 100, 200, rotation, 400);

        var sideways = rotation is 90 or -270 or 450 or 270;
        Assert.Equal(sideways ? (400, 200) : (200, 400), (layout.Width, layout.Height));
        AssertNear((topLeftX, topLeftY), layout.Apply(10, 220));
        AssertNear((topRightX, topRightY), layout.Apply(110, 220));
    }

    [Fact]
    public void The_crop_box_is_cut_to_the_paper()
    {
        var paper = (0d, 0d, 200d, 100d);

        Assert.Equal(paper, PdfPageLayout.Visible((-50, -50, 300, 200), paper));
        Assert.Equal((100d, 0d, 100d, 100d), PdfPageLayout.Visible((100, 0, 200, 100), paper));
        Assert.Equal((10d, 20d, 30d, 40d), PdfPageLayout.Visible((10, 20, 30, 40), paper));
        // Written from corner to corner the other way round.
        Assert.Equal((10d, 20d, 30d, 40d), PdfPageLayout.Visible((40, 60, -30, -40), paper));
        // A crop box off the paper says nothing: the whole paper.
        Assert.Equal(paper, PdfPageLayout.Visible((500, 500, 10, 10), paper));
    }

    [Fact]
    public void A_page_without_size_is_refused()
    {
        Assert.Throws<InvalidOperationException>(() => PdfPageLayout.For(0, 0, 0, 100, 0, 400));
    }

    [Fact]
    public async Task Off_the_Mac_there_is_no_reader()
    {
        if (OperatingSystem.IsMacOS())
            return;

        Assert.Null(MacPdfRenderer.ForThisSystem());
        await Assert.ThrowsAsync<PlatformNotSupportedException>(() => new MacPdfRenderer().OpenAsync("anuncios.pdf"));
    }

    /// <summary>
    /// On a Mac: four pages with a red half and a white half. The first is
    /// plain; the second is portrait turned a quarter (its red bottom ends up
    /// on the left); the third has a crop box that leaves a green strip out;
    /// the fourth has a crop box bigger than its paper.
    /// </summary>
    [AvaloniaFact]
    public async Task On_the_Mac_the_pages_are_drawn_the_size_and_way_round_of_Windows()
    {
        if (!OperatingSystem.IsMacOS())
            return;

        var folder = Path.Combine(Path.GetTempPath(), "ecclesiacast-pdf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var pdf = Path.Combine(folder, "anuncios.pdf");
            File.WriteAllBytes(pdf, FourPages());

            var reader = MacPdfRenderer.ForThisSystem();
            Assert.NotNull(reader);
            var document = await reader.OpenAsync(pdf);
            Assert.Equal(4, document.PageCount);

            for (var index = 0; index < 4; index++)
            {
                var target = Path.Combine(folder, $"pagina-{index + 1:000}.png");
                await document.RenderPageAsync(index, target, 400);

                using var page = new Bitmap(target);
                Assert.Equal(new PixelSize(400, 200), page.PixelSize);
                Assert.False(IsWhite(page, 20, 100), $"página {index + 1}: la izquierda tiene que ser roja");
                Assert.True(IsWhite(page, 380, 100), $"página {index + 1}: la derecha tiene que ser blanca");
            }

            // Drawn again over the same file, as «Volver a importar» does.
            await document.RenderPageAsync(0, Path.Combine(folder, "pagina-001.png"), 400);

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                () => document.RenderPageAsync(4, Path.Combine(folder, "no.png"), 400));
            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                var broken = Path.Combine(folder, "roto.pdf");
                File.WriteAllText(broken, "esto no es un PDF");
                await reader.OpenAsync(broken);
            });
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>
    /// Asks a Mac whether something written over a page (an annotation: a text
    /// box, a stamp, a filled field) comes out in the picture. Windows draws it
    /// (tried with this same PDF). CoreGraphics is expected to leave it out,
    /// but nothing proves it yet. Either answer passes, so the test program
    /// still gets packed: the answer goes to the summary of the run in GitHub.
    /// </summary>
    [AvaloniaFact]
    public async Task On_the_Mac_it_is_told_whether_an_annotation_is_drawn()
    {
        if (!OperatingSystem.IsMacOS())
            return;

        var folder = Path.Combine(Path.GetTempPath(), "ecclesiacast-pdf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var pdf = Path.Combine(folder, "anotado.pdf");
            File.WriteAllBytes(pdf, AnnotatedPage());
            var target = Path.Combine(folder, "pagina-001.png");

            var document = await MacPdfRenderer.ForThisSystem()!.OpenAsync(pdf);
            await document.RenderPageAsync(0, target, 400);

            using var page = new Bitmap(target);
            Assert.True(IsWhite(page, 380, 100), "la derecha tiene que ser blanca");

            var answer = IsWhite(page, 20, 100)
                ? "PDF en la Mac: las anotaciones NO se dibujan (falta pasar a PDFKit)."
                : "PDF en la Mac: las anotaciones se dibujan.";
            TestContext.Current.TestOutputHelper?.WriteLine(answer);
            if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } summary)
                File.AppendAllText(summary, answer + "\n");
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    private static void AssertNear((double X, double Y) expected, (double X, double Y) actual)
    {
        Assert.Equal(expected.X, actual.X, 6);
        Assert.Equal(expected.Y, actual.Y, 6);
    }

    /// <summary>True when every channel of the pixel is close to full, whatever their order.</summary>
    private static bool IsWhite(Bitmap bitmap, int x, int y)
    {
        var pixel = new byte[4];
        var handle = GCHandle.Alloc(pixel, GCHandleType.Pinned);
        try
        {
            bitmap.CopyPixels(new PixelRect(x, y, 1, 1), handle.AddrOfPinnedObject(), 4, 4);
        }
        finally
        {
            handle.Free();
        }
        return pixel[0] > 240 && pixel[1] > 240 && pixel[2] > 240;
    }

    private const string RedLeftHalf = "1 0 0 rg 0 0 100 100 re f";

    private static byte[] FourPages() => Pdf(
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R 5 0 R 7 0 R 9 0 R] /Count 4 >>",
            // Landscape, 200 by 100, red on the left half.
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 200 100] /Contents 4 0 R >>",
            Stream(RedLeftHalf),
            // Portrait, 100 by 200, red on the bottom half, turned a quarter clockwise.
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 100 200] /Rotate 90 /Contents 6 0 R >>",
            Stream(RedLeftHalf),
            // 300 by 100 with a green strip on the left that the crop box leaves out.
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 300 100] /CropBox [100 0 300 100] /Contents 8 0 R >>",
            Stream("0 1 0 rg 0 0 100 100 re f 1 0 0 rg 100 0 100 100 re f"),
            // Landscape, 200 by 100, with a crop box 50 points bigger on every side.
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 200 100] /CropBox [-50 -50 250 150] /Contents 10 0 R >>",
            Stream(RedLeftHalf),
        ]);

    /// <summary>An empty page whose red left half is only an annotation, with its own appearance.</summary>
    private static byte[] AnnotatedPage() => Pdf(
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 200 100] /Annots [4 0 R] >>",
            "<< /Type /Annot /Subtype /Square /Rect [0 0 100 100] /F 4 /C [1 0 0] /IC [1 0 0] /AP << /N 5 0 R >> >>",
            $"<< /Type /XObject /Subtype /Form /BBox [0 0 100 100] /Length {RedLeftHalf.Length} >>\nstream\n{RedLeftHalf}\nendstream",
        ]);

    private static string Stream(string content) => $"<< /Length {content.Length} >>\nstream\n{content}\nendstream";

    /// <summary>A PDF written by hand from its objects, with its table of where each one starts.</summary>
    private static byte[] Pdf(string[] objects)
    {
        var text = new StringBuilder("%PDF-1.4\n");
        var starts = new List<int>();
        for (var n = 0; n < objects.Length; n++)
        {
            starts.Add(text.Length);
            text.Append($"{n + 1} 0 obj\n{objects[n]}\nendobj\n");
        }

        var table = text.Length;
        text.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var start in starts)
            text.Append($"{start:0000000000} 00000 n \n");
        text.Append($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{table}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(text.ToString());
    }
}
