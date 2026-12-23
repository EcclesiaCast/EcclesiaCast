using System.Runtime.InteropServices;

namespace EcclesiaCast.Platform.Mac;

/// <summary>
/// Plain Objective-C messages (<c>objc_msgSend</c>) from libobjc, one
/// signature per shape of call. Only ever reached on a Mac.
/// </summary>
internal static class ObjC
{
    [StructLayout(LayoutKind.Sequential)]
    public struct CGRect
    {
        public double X, Y, Width, Height;
    }

    private const string Library = "/usr/lib/libobjc.A.dylib";

    [DllImport(Library, CharSet = CharSet.Ansi)]
    public static extern IntPtr objc_getClass(string name);

    [DllImport(Library, CharSet = CharSet.Ansi)]
    private static extern IntPtr sel_registerName(string name);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern IntPtr MsgPtr(IntPtr receiver, IntPtr selector);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern long MsgLong(IntPtr receiver, IntPtr selector);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern ulong MsgULong(IntPtr receiver, IntPtr selector);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool MsgBoolResult(IntPtr receiver, IntPtr selector);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern CGRect MsgRect(IntPtr receiver, IntPtr selector);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern void MsgSetLong(IntPtr receiver, IntPtr selector, long value);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern void MsgSetULong(IntPtr receiver, IntPtr selector, ulong value);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern void MsgSetBool(IntPtr receiver, IntPtr selector, [MarshalAs(UnmanagedType.I1)] bool value);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern void MsgSetRectBool(IntPtr receiver, IntPtr selector, CGRect rect, [MarshalAs(UnmanagedType.I1)] bool value);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern IntPtr MsgPtrPtr(IntPtr receiver, IntPtr selector, IntPtr argument);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern void MsgVoidPtr(IntPtr receiver, IntPtr selector, IntPtr argument);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern IntPtr MsgPtrULongPtr(IntPtr receiver, IntPtr selector, ulong options, IntPtr argument);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern IntPtr MsgPtrInt(IntPtr receiver, IntPtr selector, int argument);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool MsgBoolULong(IntPtr receiver, IntPtr selector, ulong argument);

    [DllImport(Library)]
    private static extern IntPtr objc_autoreleasePoolPush();

    [DllImport(Library)]
    private static extern void objc_autoreleasePoolPop(IntPtr pool);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern void MsgVoid(IntPtr receiver, IntPtr selector);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern IntPtr MsgPtrLong(IntPtr receiver, IntPtr selector, long argument);

    // Apple chips, the only build there is, return a CGRect through objc_msgSend.
    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern CGRect MsgRectLong(IntPtr receiver, IntPtr selector, long argument);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern void MsgVoidLongPtr(IntPtr receiver, IntPtr selector, long first, IntPtr second);

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool MsgBoolPtr(IntPtr receiver, IntPtr selector, IntPtr argument);

    public static void SendVoid(IntPtr receiver, string selector) => MsgVoid(receiver, sel_registerName(selector));

    public static IntPtr SendPtrLong(IntPtr receiver, string selector, long argument) =>
        MsgPtrLong(receiver, sel_registerName(selector), argument);

    public static CGRect SendRectLong(IntPtr receiver, string selector, long argument) =>
        MsgRectLong(receiver, sel_registerName(selector), argument);

    public static void SendVoidLongPtr(IntPtr receiver, string selector, long first, IntPtr second) =>
        MsgVoidLongPtr(receiver, sel_registerName(selector), first, second);

    public static bool SendBoolPtr(IntPtr receiver, string selector, IntPtr argument) =>
        MsgBoolPtr(receiver, sel_registerName(selector), argument);

    /// <summary>
    /// Where what Objective-C autoreleases goes until disposed: the threads of
    /// .NET have no pool of their own, as the ones of AppKit do.
    /// </summary>
    public readonly struct AutoreleasePool() : IDisposable
    {
        private readonly IntPtr _pool = objc_autoreleasePoolPush();

        public void Dispose() => objc_autoreleasePoolPop(_pool);
    }

    public static IntPtr SendPtrInt(IntPtr receiver, string selector, int argument) =>
        MsgPtrInt(receiver, sel_registerName(selector), argument);

    public static bool SendBoolULong(IntPtr receiver, string selector, ulong argument) =>
        MsgBoolULong(receiver, sel_registerName(selector), argument);

    public static IntPtr SendPtr(IntPtr receiver, string selector) => MsgPtr(receiver, sel_registerName(selector));
    public static long SendLong(IntPtr receiver, string selector) => MsgLong(receiver, sel_registerName(selector));
    public static ulong SendULong(IntPtr receiver, string selector) => MsgULong(receiver, sel_registerName(selector));
    public static bool SendBoolResult(IntPtr receiver, string selector) => MsgBoolResult(receiver, sel_registerName(selector));
    public static CGRect SendRect(IntPtr receiver, string selector) => MsgRect(receiver, sel_registerName(selector));
    public static void Send(IntPtr receiver, string selector, long value) => MsgSetLong(receiver, sel_registerName(selector), value);
    public static void Send(IntPtr receiver, string selector, ulong value) => MsgSetULong(receiver, sel_registerName(selector), value);
    public static void SendBool(IntPtr receiver, string selector, bool value) => MsgSetBool(receiver, sel_registerName(selector), value);

    public static void SendRectBool(IntPtr receiver, string selector, CGRect rect, bool value) =>
        MsgSetRectBool(receiver, sel_registerName(selector), rect, value);

    /// <summary>An NSSize argument (two doubles).</summary>
    public static void SendSize(IntPtr receiver, string selector, double width, double height) =>
        MsgSetSize(receiver, sel_registerName(selector), new CGSize { Width = width, Height = height });

    [StructLayout(LayoutKind.Sequential)]
    private struct CGSize
    {
        public double Width, Height;
    }

    [DllImport(Library, EntryPoint = "objc_msgSend")]
    private static extern void MsgSetSize(IntPtr receiver, IntPtr selector, CGSize size);

    public static IntPtr SendPtrPtr(IntPtr receiver, string selector, IntPtr argument) =>
        MsgPtrPtr(receiver, sel_registerName(selector), argument);

    public static void SendVoidPtr(IntPtr receiver, string selector, IntPtr argument) =>
        MsgVoidPtr(receiver, sel_registerName(selector), argument);

    public static IntPtr SendPtrULongPtr(IntPtr receiver, string selector, ulong options, IntPtr argument) =>
        MsgPtrULongPtr(receiver, sel_registerName(selector), options, argument);

    /// <summary>An autoreleased NSString with <paramref name="text"/>.</summary>
    public static IntPtr NSString(string text)
    {
        var utf8 = Marshal.StringToCoTaskMemUTF8(text);
        try
        {
            return SendPtrPtr(objc_getClass("NSString"), "stringWithUTF8String:", utf8);
        }
        finally
        {
            Marshal.FreeCoTaskMem(utf8);
        }
    }
}
