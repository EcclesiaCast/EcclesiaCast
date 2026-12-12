using static EcclesiaCast.Platform.Mac.ObjC;

namespace EcclesiaCast.Platform.Mac;

/// <summary>
/// Brings to the front the copy of the program that is already open, by its
/// process number (<c>NSRunningApplication</c>), when a second one was
/// started over the same library. On any other system it does nothing.
/// </summary>
public static class MacOtherCopy
{
    // NSApplicationActivateAllWindows | NSApplicationActivateIgnoringOtherApps.
    private const ulong AllWindowsAndAhead = 1UL | 2UL;

    /// <summary>True when the copy with <paramref name="processId"/> was found and asked to come to the front.</summary>
    public static bool BringToFront(int processId)
    {
        if (!OperatingSystem.IsMacOS() || processId <= 0)
            return false;

        try
        {
            var app = SendPtrInt(objc_getClass("NSRunningApplication"), "runningApplicationWithProcessIdentifier:", processId);
            if (app == IntPtr.Zero)
                return false;

            // A hidden program (⌘H) comes back first.
            SendBoolResult(app, "unhide");
            return SendBoolULong(app, "activateWithOptions:", AllWindowsAndAhead);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
    }
}
