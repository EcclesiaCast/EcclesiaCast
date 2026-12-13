using EcclesiaCast.Presentation.Platform;
using static EcclesiaCast.Platform.Mac.ObjC;
using static EcclesiaCast.Platform.Mac.Quartz;

namespace EcclesiaCast.Platform.Mac;

/// <summary>
/// Draws PDF pages with the Mac's own PDF reader (CoreGraphics, the one
/// Vista Previa uses), which adds nothing to the <c>.app</c>: the twin of
/// <c>WindowsPdfRenderer</c>. Each page goes on white, with its crop box and
/// its turn (/Rotate), into a PNG of the size Windows makes. On any other
/// system it opens nothing.
/// </summary>
public sealed class MacPdfRenderer : IDocumentRenderer
{
    /// <summary>The reader of this system for the Avalonia program: this one on a Mac, none elsewhere.</summary>
    public static IDocumentRenderer? ForThisSystem() => OperatingSystem.IsMacOS() ? new MacPdfRenderer() : null;

    public Task<IRenderableDocument> OpenAsync(string pdfPath)
    {
        if (!OperatingSystem.IsMacOS())
            throw new PlatformNotSupportedException("Este lector de PDF es el de la Mac.");

        // Reading a big file takes a moment: off the screen's thread.
        return Task.Run<IRenderableDocument>(() => Document.Open(pdfPath));
    }

    private sealed class Document : IRenderableDocument, IDisposable
    {
        private readonly object _gate = new();
        private IntPtr _document;

        private Document(IntPtr document, int pageCount)
        {
            _document = document;
            PageCount = pageCount;
        }

        // The importer keeps no reference to dispose: the GC lets the file go.
        ~Document() => Release();

        public int PageCount { get; }

        public static Document Open(string path)
        {
            var url = FileUrl(path);
            if (url == IntPtr.Zero)
                throw new FileNotFoundException("no se encontró el archivo.", path);

            IntPtr document;
            try
            {
                document = CGPDFDocumentCreateWithURL(url);
            }
            finally
            {
                CFRelease(url);
            }

            if (document == IntPtr.Zero)
                throw new InvalidOperationException("el archivo no es un PDF o está dañado.");

            if (!Unlock(document))
            {
                CGPDFDocumentRelease(document);
                throw new InvalidOperationException(
                    "el PDF tiene contraseña. Abrilo en Vista Previa, escribí la contraseña y guardalo de nuevo sin ella.");
            }

            return new Document(document, (int)CGPDFDocumentGetNumberOfPages(document));
        }

        // A 4K page takes a while to draw: off the screen's thread, one page at a time.
        public Task RenderPageAsync(int index, string target, int longEdge) =>
            Task.Run(() =>
            {
                lock (_gate)
                    Render(index, target, longEdge);
            });

        public void Dispose()
        {
            Release();
            GC.SuppressFinalize(this);
        }

        private void Render(int index, string target, int longEdge)
        {
            ObjectDisposedException.ThrowIf(_document == IntPtr.Zero, this);
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, PageCount);

            var page = CGPDFDocumentGetPage(_document, (nuint)(index + 1));
            if (page == IntPtr.Zero)
                throw new InvalidOperationException($"no se pudo leer la página {index + 1}.");

            var crop = CGPDFPageGetBoxRect(page, CropBox);
            var media = CGPDFPageGetBoxRect(page, MediaBox);
            var shown = PdfPageLayout.Visible(
                (crop.X, crop.Y, crop.Width, crop.Height), (media.X, media.Y, media.Width, media.Height));
            var box = new CGRect { X = shown.X, Y = shown.Y, Width = shown.Width, Height = shown.Height };
            var layout = PdfPageLayout.For(box.X, box.Y, box.Width, box.Height, CGPDFPageGetRotationAngle(page), longEdge);

            var space = Srgb();
            var context = IntPtr.Zero;
            var image = IntPtr.Zero;
            try
            {
                context = CGBitmapContextCreate(IntPtr.Zero, (nuint)layout.Width, (nuint)layout.Height, 8, 0, space, RgbWithoutAlpha);
                if (context == IntPtr.Zero)
                    throw new InvalidOperationException($"no hay memoria para dibujar la página {index + 1}.");

                // White paper first, as Windows draws it.
                CGContextSetRGBFillColor(context, 1, 1, 1, 1);
                CGContextFillRect(context, new CGRect { Width = layout.Width, Height = layout.Height });

                CGContextSetInterpolationQuality(context, InterpolationHigh);
                CGContextConcatCTM(context, new CGAffineTransform
                {
                    A = layout.A, B = layout.B, C = layout.C, D = layout.D, Tx = layout.Tx, Ty = layout.Ty,
                });
                // What lies outside the crop box is not part of the page.
                CGContextClipToRect(context, box);
                CGContextDrawPDFPage(context, page);

                image = CGBitmapContextCreateImage(context);
                if (image == IntPtr.Zero)
                    throw new InvalidOperationException($"no se pudo dibujar la página {index + 1}.");

                // The importer draws over a page that was there before.
                File.Delete(target);
                if (!WritePng(image, target))
                    throw new IOException($"no se pudo guardar la página {index + 1} en {target}.");
            }
            finally
            {
                if (image != IntPtr.Zero)
                    CGImageRelease(image);
                if (context != IntPtr.Zero)
                    CGContextRelease(context);
                if (space != IntPtr.Zero)
                    CGColorSpaceRelease(space);
            }
        }

        private void Release()
        {
            var document = Interlocked.Exchange(ref _document, IntPtr.Zero);
            if (document != IntPtr.Zero)
                CGPDFDocumentRelease(document);
        }
    }
}
