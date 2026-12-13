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
        var wide = PdfPageLayout.For(842, 595, 0, 3840);
        Assert.Equal((3840, 2714), (wide.Width, wide.Height));

        var tall = PdfPageLayout.For(595, 842, 0, 3840);
        Assert.Equal((2714, 3840), (tall.Width, tall.Height));

        var square = PdfPageLayout.For(500, 500, 0, 1000);
        Assert.Equal((1000, 1000, 2d), (square.Width, square.Height, square.Scale));
    }

    [Theory]
    [InlineData(0, 200, 400)]
    [InlineData(90, 400, 200)]
    [InlineData(180, 200, 400)]
    [InlineData(270, 400, 200)]
    [InlineData(-90, 400, 200)]
    [InlineData(450, 400, 200)]
    public void A_quarter_turn_changes_which_side_is_the_long_one(int rotation, int width, int height)
    {
        var layout = PdfPageLayout.For(100, 200, rotation, 400);

        Assert.Equal((width, height, 2d), (layout.Width, layout.Height, layout.Scale));
    }

    [Fact]
    public void A_page_without_size_is_refused()
    {
        Assert.Throws<InvalidOperationException>(() => PdfPageLayout.For(0, 100, 0, 400));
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
    /// on the left quarter); the third has a crop box that leaves a green strip out;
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
                // Near the corners: a page not turned, or not moved to its box, differs in one.
                Assert.True(IsRed(page, 20, 20) && IsRed(page, 20, 180), $"página {index + 1}: la izquierda tiene que ser roja");
                Assert.True(IsWhite(page, 380, 20) && IsWhite(page, 380, 180), $"página {index + 1}: la derecha tiene que ser blanca");
                if (index == 1)
                    Assert.True(IsWhite(page, 150, 100), "página 2: el rojo tiene que llegar sólo a un cuarto");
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
    /// What is written over a page (an annotation: a text box, a stamp, a
    /// filled field) comes out in the picture, as on Windows.
    /// </summary>
    [AvaloniaFact]
    public async Task On_the_Mac_an_annotation_is_drawn()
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
            Assert.True(IsRed(page, 20, 100), "la anotación roja de la izquierda no salió");
            Assert.True(IsWhite(page, 380, 100), "la derecha tiene que ser blanca");
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>True when every channel of the pixel is close to full, whatever their order.</summary>
    private static bool IsWhite(Bitmap bitmap, int x, int y)
    {
        var pixel = Pixel(bitmap, x, y);
        return pixel[0] > 240 && pixel[1] > 240 && pixel[2] > 240;
    }

    /// <summary>Red, whether the picture gives it first or third; neither white nor green.</summary>
    private static bool IsRed(Bitmap bitmap, int x, int y)
    {
        var pixel = Pixel(bitmap, x, y);
        return pixel[1] < 90 && (pixel[0] > 200) != (pixel[2] > 200);
    }

    private static byte[] Pixel(Bitmap bitmap, int x, int y)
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
        return pixel;
    }

    private const string RedLeftHalf = "1 0 0 rg 0 0 100 100 re f";

    private static byte[] FourPages() => Pdf(
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R 5 0 R 7 0 R 9 0 R] /Count 4 >>",
            // Landscape, 200 by 100, red on the left half.
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 200 100] /Contents 4 0 R >>",
            Stream(RedLeftHalf),
            // Portrait, 100 by 200, red on the bottom quarter, turned a quarter clockwise.
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 100 200] /Rotate 90 /Contents 6 0 R >>",
            Stream("1 0 0 rg 0 0 100 50 re f"),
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
