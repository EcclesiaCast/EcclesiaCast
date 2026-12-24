using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace EcclesiaCast.Platform.Mac;

/// <summary>The sounds of the system, as the person has them set in the Mac.</summary>
[SupportedOSPlatform("macos")]
public static class MacSounds
{
    /// <summary>The alert sound chosen in System Settings (a Mac has one for every kind of notice).</summary>
    public static void Alert() => NSBeep();

    [DllImport("/System/Library/Frameworks/AppKit.framework/AppKit")]
    private static extern void NSBeep();
}
