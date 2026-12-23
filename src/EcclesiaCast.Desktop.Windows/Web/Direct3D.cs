using System.Runtime.InteropServices;
using Windows.Graphics.DirectX.Direct3D11;
using WinRT;

namespace EcclesiaCast.Desktop.Windows.Web;

/// <summary>
/// The handful of Direct3D 11 calls that bring a picture from the video card
/// to memory, straight through the COM tables so no package is needed for
/// them. The numbers are the places of the methods in d3d11.h.
/// </summary>
internal sealed unsafe class Direct3D : IDisposable
{
    private const uint HardwareDriver = 1;
    private const uint SoftwareDriver = 5; // WARP: no video card, or a remote session.
    private const uint BgraSupport = 0x20;
    private const uint SdkVersion = 7;
    private const uint FormatBgra = 87; // DXGI_FORMAT_B8G8R8A8_UNORM

    private static readonly Guid MultithreadIid = new("9B7E4E00-342C-4106-A19F-4F2704F689F0");
    private static readonly Guid DxgiDeviceIid = new("54EC77FA-1377-44E6-8C32-88FD5F44C84C");
    private static readonly Guid TextureIid = new("6F15AAF2-D208-4E89-9AB4-489535D34F9C");
    private static readonly Guid SurfaceAccessIid = new("A9B3D012-3DF2-4EE3-B8D1-8695F457D3C1");

    private nint _device;
    private nint _context;

    public Direct3D()
    {
        if (D3D11CreateDevice(0, HardwareDriver, 0, BgraSupport, 0, 0, SdkVersion, out _device, out _, out _context) < 0)
        {
            Marshal.ThrowExceptionForHR(
                D3D11CreateDevice(0, SoftwareDriver, 0, BgraSupport, 0, 0, SdkVersion, out _device, out _, out _context));
        }

        // The capture writes from its own thread while another reads.
        if (Marshal.QueryInterface(_context, in MultithreadIid, out var multithread) >= 0)
        {
            ((delegate* unmanaged<nint, int, int>)Method(multithread, 5))(multithread, 1);
            Marshal.Release(multithread);
        }

        nint dxgi = 0;
        try
        {
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(_device, in DxgiDeviceIid, out dxgi));
            Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dxgi, out var graphics));
            Device = MarshalInterface<IDirect3DDevice>.FromAbi(graphics);
            Marshal.Release(graphics);
        }
        catch
        {
            Release(ref _context);
            Release(ref _device);
            throw;
        }
        finally
        {
            Release(ref dxgi);
        }
    }

    /// <summary>The card was reset, changed or taken out: this device is of no use any more.</summary>
    public bool IsGone => ((delegate* unmanaged<nint, int>)Method(_device, 39))(_device) < 0;

    /// <summary>The same device, as the capture wants it.</summary>
    public IDirect3DDevice Device { get; }

    /// <summary>A texture on the card that can make its own smaller copies (two sizes: whole and half).</summary>
    public nint CreateShrinkable(int width, int height) =>
        CreateTexture(new TextureDescription
        {
            Width = (uint)width, Height = (uint)height, MipLevels = 2, ArraySize = 1, Format = FormatBgra, SampleCount = 1,
            Usage = 0, BindFlags = 0x8 | 0x20, MiscFlags = 0x1, // shader resource + render target; generate mips
        });

    /// <summary>A texture in memory the processor can read.</summary>
    public nint CreateReadable(int width, int height) =>
        CreateTexture(new TextureDescription
        {
            Width = (uint)width, Height = (uint)height, MipLevels = 1, ArraySize = 1, Format = FormatBgra, SampleCount = 1,
            Usage = 3, CpuAccessFlags = 0x20000, // staging, read
        });

    private nint CreateTexture(TextureDescription description)
    {
        nint texture;
        Marshal.ThrowExceptionForHR(
            ((delegate* unmanaged<nint, TextureDescription*, nint, nint*, int>)Method(_device, 5))(_device, &description, 0, &texture));
        return texture;
    }

    public nint CreateView(nint texture)
    {
        nint view;
        Marshal.ThrowExceptionForHR(
            ((delegate* unmanaged<nint, nint, nint, nint*, int>)Method(_device, 7))(_device, texture, 0, &view));
        return view;
    }

    /// <summary>The texture behind a picture of the capture. The caller releases it.</summary>
    public static nint TextureOf(IDirect3DSurface surface)
    {
        using var access = ((IWinRTObject)surface).NativeObject.As<WinRT.Interop.IUnknownVftbl>(SurfaceAccessIid);
        var iid = TextureIid;
        nint texture;
        Marshal.ThrowExceptionForHR(
            ((delegate* unmanaged<nint, Guid*, nint*, int>)Method(access.ThisPtr, 3))(access.ThisPtr, &iid, &texture));
        return texture;
    }

    /// <summary>Copies one size of <paramref name="source"/> over one size of <paramref name="target"/> (0 is the whole picture, 1 the half).</summary>
    public void Copy(nint target, uint targetLevel, nint source, uint sourceLevel) =>
        ((delegate* unmanaged<nint, nint, uint, uint, uint, uint, nint, uint, nint, void>)Method(_context, 46))(
            _context, target, targetLevel, 0, 0, 0, source, sourceLevel, 0);

    /// <summary>Makes the half size of a texture again, from its whole one.</summary>
    public void Shrink(nint view) =>
        ((delegate* unmanaged<nint, nint, void>)Method(_context, 54))(_context, view);

    /// <summary>Waits for the copy and gives where it is. False when the card went away (it was reset, or changed).</summary>
    public bool TryMap(nint texture, out nint data, out int stride)
    {
        MappedResource mapped;
        var result = ((delegate* unmanaged<nint, nint, uint, uint, uint, MappedResource*, int>)Method(_context, 14))(
            _context, texture, 0, 1, 0, &mapped);
        data = mapped.Data;
        stride = (int)mapped.RowPitch;
        return result >= 0;
    }

    public void Unmap(nint texture) =>
        ((delegate* unmanaged<nint, nint, uint, void>)Method(_context, 15))(_context, texture, 0);

    public void Dispose()
    {
        Device.Dispose();
        Release(ref _context);
        Release(ref _device);
    }

    public static void Release(ref nint pointer)
    {
        if (pointer != 0)
            Marshal.Release(pointer);
        pointer = 0;
    }

    private static nint Method(nint instance, int index) => ((nint*)*(nint*)instance)[index];

    [StructLayout(LayoutKind.Sequential)]
    private struct TextureDescription
    {
        public uint Width, Height, MipLevels, ArraySize, Format, SampleCount, SampleQuality, Usage, BindFlags, CpuAccessFlags, MiscFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MappedResource
    {
        public nint Data;
        public uint RowPitch, DepthPitch;
    }

    [DllImport("d3d11.dll")]
    private static extern int D3D11CreateDevice(
        nint adapter, uint driverType, nint software, uint flags, nint featureLevels, uint featureLevelCount, uint sdkVersion,
        out nint device, out uint featureLevel, out nint context);

    [DllImport("d3d11.dll")]
    private static extern int CreateDirect3D11DeviceFromDXGIDevice(nint dxgiDevice, out nint graphicsDevice);
}
