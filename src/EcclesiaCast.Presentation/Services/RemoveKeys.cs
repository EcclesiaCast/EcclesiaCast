using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// Which key takes an item out of a list (the playlist, the audios, the media
/// bar, the boxes of the stage). On Windows it is Supr. A Mac keyboard has no
/// Supr: fn + borrar sends it, and the big «borrar» key alone does nothing
/// here (it is too easy to press by mistake); with ⌘ held it removes, as in
/// the Finder. What each key does once pressed is
/// <see cref="AudioListKeys"/>' and <see cref="MediaBarKeys"/>'.
/// </summary>
public static class RemoveKeys
{
    /// <summary>
    /// ⌘ + borrar (the key that Avalonia calls Back) on a Mac, with nothing
    /// else held. Never on Windows, where Backspace is not a way to remove.
    /// </summary>
    public static bool BackspaceRemoves(PlatformSystem system, bool commandHeld, bool otherModifiersHeld) =>
        system == PlatformSystem.Mac && commandHeld && !otherModifiersHeld;
}
