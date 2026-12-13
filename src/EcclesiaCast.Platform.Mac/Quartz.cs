using System.Runtime.InteropServices;
using static EcclesiaCast.Platform.Mac.ObjC;

namespace EcclesiaCast.Platform.Mac;

/// <summary>
/// The plain C calls of CoreFoundation, CoreGraphics and ImageIO that draw a
/// PDF page into a PNG. They come with every macOS, so the <c>.app</c> carries
/// nothing for them. Only ever reached on a Mac.
/// </summary>
internal static class Quartz
{
    /// <summary>The 2×3 matrix of CoreGraphics: X = A·x + C·y + Tx, Y = B·x + D·y + Ty.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CGAffineTransform
    {
        public double A, B, C, D, Tx, Ty;
    }

    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    private const string ImageIO = "/System/Library/Frameworks/ImageIO.framework/ImageIO";

    /// <summary>kCGPDFMediaBox: the paper of the page.</summary>
    public const int MediaBox = 0;

    /// <summary>kCGPDFCropBox: the part of the page a reader shows.</summary>
    public const int CropBox = 1;

    /// <summary>kCGImageAlphaNoneSkipLast: red, green, blue and a fourth byte left out (a page is opaque).</summary>
    public const uint RgbWithoutAlpha = 5;

    /// <summary>kCGInterpolationHigh, for the pictures inside a page.</summary>
    public const int InterpolationHigh = 3;

    private const uint Utf8 = 0x08000100;

    [DllImport(CoreFoundation)]
    public static extern void CFRelease(IntPtr value);

    [DllImport(CoreFoundation)]
    private static extern IntPtr CFURLCreateFromFileSystemRepresentation(
        IntPtr allocator, byte[] path, nint length, [MarshalAs(UnmanagedType.I1)] bool isDirectory);

    [DllImport(CoreFoundation)]
    private static extern IntPtr CFStringCreateWithCString(IntPtr allocator, byte[] text, uint encoding);

    [DllImport(CoreGraphics)]
    public static extern IntPtr CGPDFDocumentCreateWithURL(IntPtr url);

    [DllImport(CoreGraphics)]
    public static extern void CGPDFDocumentRelease(IntPtr document);

    [DllImport(CoreGraphics)]
    public static extern nuint CGPDFDocumentGetNumberOfPages(IntPtr document);

    [DllImport(CoreGraphics)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool CGPDFDocumentIsUnlocked(IntPtr document);

    [DllImport(CoreGraphics)]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool CGPDFDocumentUnlockWithPassword(IntPtr document, byte[] password);

    /// <summary>The page, counted from 1; it belongs to the document (not released).</summary>
    [DllImport(CoreGraphics)]
    public static extern IntPtr CGPDFDocumentGetPage(IntPtr document, nuint pageNumber);

    [DllImport(CoreGraphics)]
    public static extern CGRect CGPDFPageGetBoxRect(IntPtr page, int box);

    [DllImport(CoreGraphics)]
    public static extern int CGPDFPageGetRotationAngle(IntPtr page);

    [DllImport(CoreGraphics)]
    private static extern IntPtr CGColorSpaceCreateWithName(IntPtr name);

    [DllImport(CoreGraphics)]
    private static extern IntPtr CGColorSpaceCreateDeviceRGB();

    [DllImport(CoreGraphics)]
    public static extern void CGColorSpaceRelease(IntPtr space);

    [DllImport(CoreGraphics)]
    public static extern IntPtr CGBitmapContextCreate(
        IntPtr data, nuint width, nuint height, nuint bitsPerComponent, nuint bytesPerRow, IntPtr space, uint bitmapInfo);

    [DllImport(CoreGraphics)]
    public static extern IntPtr CGBitmapContextCreateImage(IntPtr context);

    [DllImport(CoreGraphics)]
    public static extern void CGContextRelease(IntPtr context);

    [DllImport(CoreGraphics)]
    public static extern void CGContextSetRGBFillColor(IntPtr context, double red, double green, double blue, double alpha);

    [DllImport(CoreGraphics)]
    public static extern void CGContextFillRect(IntPtr context, CGRect rect);

    [DllImport(CoreGraphics)]
    public static extern void CGContextConcatCTM(IntPtr context, CGAffineTransform transform);

    [DllImport(CoreGraphics)]
    public static extern void CGContextClipToRect(IntPtr context, CGRect rect);

    [DllImport(CoreGraphics)]
    public static extern void CGContextSetInterpolationQuality(IntPtr context, int quality);

    [DllImport(CoreGraphics)]
    public static extern void CGContextDrawPDFPage(IntPtr context, IntPtr page);

    [DllImport(CoreGraphics)]
    public static extern void CGImageRelease(IntPtr image);

    [DllImport(ImageIO)]
    private static extern IntPtr CGImageDestinationCreateWithURL(IntPtr url, IntPtr type, nuint count, IntPtr options);

    [DllImport(ImageIO)]
    private static extern void CGImageDestinationAddImage(IntPtr destination, IntPtr image, IntPtr properties);

    [DllImport(ImageIO)]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool CGImageDestinationFinalize(IntPtr destination);

    /// <summary>A file URL for <paramref name="path"/> (released by the caller), or zero.</summary>
    public static IntPtr FileUrl(string path)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(Path.GetFullPath(path));
        return CFURLCreateFromFileSystemRepresentation(IntPtr.Zero, bytes, bytes.Length, false);
    }

    /// <summary>
    /// Opens a PDF that has a password only to be printed or copied (an empty
    /// one opens it, as Vista Previa does). False when it asks for one to be read.
    /// </summary>
    public static bool Unlock(IntPtr document) =>
        CGPDFDocumentIsUnlocked(document) || CGPDFDocumentUnlockWithPassword(document, [0]);

    /// <summary>
    /// sRGB, the color of a PDF and of a PNG, so a page looks the same as in
    /// Windows; the screen's RGB if this macOS cannot name it. Released by the caller.
    /// </summary>
    public static IntPtr Srgb()
    {
        // kCGColorSpaceSRGB is a constant of CoreGraphics: its address holds the name.
        if (NativeLibrary.TryLoad(CoreGraphics, out var library)
            && NativeLibrary.TryGetExport(library, "kCGColorSpaceSRGB", out var constant)
            && Marshal.ReadIntPtr(constant) is var name and not 0
            && CGColorSpaceCreateWithName(name) is var space and not 0)
            return space;
        return CGColorSpaceCreateDeviceRGB();
    }

    /// <summary>Writes <paramref name="image"/> as a PNG at <paramref name="path"/>; false when it could not.</summary>
    public static bool WritePng(IntPtr image, string path)
    {
        var url = FileUrl(path);
        var type = CFStringCreateWithCString(IntPtr.Zero, System.Text.Encoding.UTF8.GetBytes("public.png\0"), Utf8);
        var destination = IntPtr.Zero;
        try
        {
            if (url == IntPtr.Zero || type == IntPtr.Zero)
                return false;
            destination = CGImageDestinationCreateWithURL(url, type, 1, IntPtr.Zero);
            if (destination == IntPtr.Zero)
                return false;
            CGImageDestinationAddImage(destination, image, IntPtr.Zero);
            return CGImageDestinationFinalize(destination);
        }
        finally
        {
            if (destination != IntPtr.Zero)
                CFRelease(destination);
            if (type != IntPtr.Zero)
                CFRelease(type);
            if (url != IntPtr.Zero)
                CFRelease(url);
        }
    }
}
