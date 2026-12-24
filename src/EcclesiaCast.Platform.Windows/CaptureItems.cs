using System.Runtime.InteropServices;
using Windows.Graphics.Capture;
using WinRT;

namespace EcclesiaCast.Platform.Windows;

/// <summary>What Windows.Graphics.Capture can only be told through COM.</summary>
public static class CaptureItems
{
    private static readonly Guid GraphicsCaptureItemIid = new("79C3F95B-31F7-4EC2-A464-632EF5D30760");

    [ComImport, Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IGraphicsCaptureItemInterop
    {
        nint CreateForWindow(nint window, [In] ref Guid iid);

        nint CreateForMonitor(nint monitor, [In] ref Guid iid);
    }

    [DllImport("combase.dll", PreserveSig = false)]
    private static extern void RoGetActivationFactory(nint classId, [In] ref Guid iid, out nint factory);

    [DllImport("combase.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    private static extern void WindowsCreateString(string source, int length, out nint hstring);

    [DllImport("combase.dll", PreserveSig = false)]
    private static extern void WindowsDeleteString(nint hstring);

    /// <summary>The item that captures one window.</summary>
    public static GraphicsCaptureItem ForWindow(nint hwnd)
    {
        var className = "Windows.Graphics.Capture.GraphicsCaptureItem";
        WindowsCreateString(className, className.Length, out var hstring);
        nint factory;
        try
        {
            var interopIid = typeof(IGraphicsCaptureItemInterop).GUID;
            RoGetActivationFactory(hstring, ref interopIid, out factory);
        }
        finally
        {
            WindowsDeleteString(hstring);
        }

        try
        {
            var interop = (IGraphicsCaptureItemInterop)Marshal.GetObjectForIUnknown(factory);
            var itemIid = GraphicsCaptureItemIid;
            var pointer = interop.CreateForWindow(hwnd, ref itemIid);
            try
            {
                return MarshalInterface<GraphicsCaptureItem>.FromAbi(pointer);
            }
            finally
            {
                Marshal.Release(pointer);
            }
        }
        finally
        {
            Marshal.Release(factory);
        }
    }
}
