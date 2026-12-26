using EcclesiaCast.Core.Localization;
using EcclesiaCast.Presentation.Platform;
using static EcclesiaCast.Platform.Mac.ObjC;
using static EcclesiaCast.Platform.Mac.Quartz;

namespace EcclesiaCast.Platform.Mac;

/// <summary>
/// Draws PDF pages with the Mac's own PDF reader (PDFKit, the one of Vista
/// Previa), which adds nothing to the <c>.app</c>: the twin of
/// <c>WindowsPdfRenderer</c>. Each page goes on white, with its crop box, its
/// turn (/Rotate) and what is written over it (annotations), into a PNG of the
/// size Windows makes. CoreGraphics alone leaves the annotations out. On any
/// other system it opens nothing.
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
            using var pool = new AutoreleasePool();

            var url = FileUrl(path);
            if (url == IntPtr.Zero)
                throw new FileNotFoundException(Say.T("no se encontró el archivo."), path);

            IntPtr document;
            try
            {
                // A CFURL is an NSURL too. initWithURL: frees what alloc made when it fails.
                document = SendPtrPtr(SendPtr(PdfDocumentClass(), "alloc"), "initWithURL:", url);
            }
            finally
            {
                CFRelease(url);
            }

            if (document == IntPtr.Zero)
                throw new InvalidOperationException(Say.T("el archivo no es un PDF o está dañado."));

            // One with a password only to be printed or copied opens with an empty one, as in Vista Previa.
            if (SendBoolResult(document, "isLocked")
                && !SendBoolPtr(document, "unlockWithPassword:", NSString(string.Empty)))
            {
                SendVoid(document, "release");
                throw new InvalidOperationException(
                    Say.T("el PDF tiene contraseña. Abrilo en Vista Previa, escribí la contraseña y guardalo de nuevo sin ella."));
            }

            return new Document(document, (int)SendULong(document, "pageCount"));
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

            // The page belongs to the document and lives at least as long as this pool.
            using var pool = new AutoreleasePool();

            var page = SendPtrLong(_document, "pageAtIndex:", index);
            if (page == IntPtr.Zero)
                throw new InvalidOperationException(Say.F("no se pudo leer la página {0}.", index + 1));

            // The crop box, already cut to the paper, before the page is turned.
            var box = SendRectLong(page, "boundsForBox:", CropBox);
            var layout = PdfPageLayout.For(box.Width, box.Height, (int)SendLong(page, "rotation"), longEdge);

            var space = Srgb();
            var context = IntPtr.Zero;
            var image = IntPtr.Zero;
            try
            {
                context = CGBitmapContextCreate(IntPtr.Zero, (nuint)layout.Width, (nuint)layout.Height, 8, 0, space, RgbWithoutAlpha);
                if (context == IntPtr.Zero)
                    throw new InvalidOperationException(Say.F("no hay memoria para dibujar la página {0}.", index + 1));

                // White paper first, as Windows draws it.
                CGContextSetRGBFillColor(context, 1, 1, 1, 1);
                CGContextFillRect(context, new CGRect { Width = layout.Width, Height = layout.Height });

                CGContextSetInterpolationQuality(context, InterpolationHigh);
                CGContextScaleCTM(context, layout.Scale, layout.Scale);
                // PDFKit turns the page and puts the corner of its box at zero.
                SendVoidLongPtr(page, "drawWithBox:toContext:", CropBox, context);

                image = CGBitmapContextCreateImage(context);
                if (image == IntPtr.Zero)
                    throw new InvalidOperationException(Say.F("no se pudo dibujar la página {0}.", index + 1));

                // The importer draws over a page that was there before.
                File.Delete(target);
                if (!WritePng(image, target))
                    throw new IOException(Say.F("no se pudo guardar la página {0} en {1}.", index + 1, target));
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
            if (document == IntPtr.Zero)
                return;

            using var pool = new AutoreleasePool();
            SendVoid(document, "release");
        }
    }
}
