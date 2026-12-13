using System.Runtime.InteropServices;
using static EcclesiaCast.Platform.Mac.ObjC;

namespace EcclesiaCast.Platform.Mac;

/// <summary>
/// The plain C calls of CoreFoundation, CoreGraphics and ImageIO around the
/// picture of a PDF page, and the loading of PDFKit, which draws it. They come
/// with every macOS, so the <c>.app</c> carries nothing for them. Only ever
/// reached on a Mac.
/// </summary>
internal static class Quartz
{
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    private const string ImageIO = "/System/Library/Frameworks/ImageIO.framework/ImageIO";

    /// <summary>kPDFDisplayBoxCropBox: the part of the page a reader shows.</summary>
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
    public static extern void CGContextScaleCTM(IntPtr context, double x, double y);

    [DllImport(CoreGraphics)]
    public static extern void CGContextSetInterpolationQuality(IntPtr context, int quality);

    [DllImport(CoreGraphics)]
    public static extern void CGImageRelease(IntPtr image);

    [DllImport(ImageIO)]
    private static extern IntPtr CGImageDestinationCreateWithURL(IntPtr url, IntPtr type, nuint count, IntPtr options);

    [DllImport(ImageIO)]
    private static extern void CGImageDestinationAddImage(IntPtr destination, IntPtr image, IntPtr properties);

    [DllImport(ImageIO)]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool CGImageDestinationFinalize(IntPtr destination);

    /// <summary>The class PDFDocument, loading PDFKit the first time: nothing else in the program does.</summary>
    public static IntPtr PdfDocumentClass()
    {
        NativeLibrary.Load("/System/Library/Frameworks/PDFKit.framework/PDFKit");
        return objc_getClass("PDFDocument");
    }

    /// <summary>A file URL for <paramref name="path"/> (released by the caller), or zero.</summary>
    public static IntPtr FileUrl(string path)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(Path.GetFullPath(path));
        return CFURLCreateFromFileSystemRepresentation(IntPtr.Zero, bytes, bytes.Length, false);
    }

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
