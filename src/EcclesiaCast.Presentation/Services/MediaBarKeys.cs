using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Services;

/// <summary>The keys the media bar does something with, once the focus is on a card or its empty space.</summary>
public enum MediaBarKey
{
    /// <summary>Ctrl+A in Windows, ⌘A on the Mac, and nothing else held.</summary>
    SelectAll,

    /// <summary>Supr (on a Mac keyboard, fn + borrar).</summary>
    Delete,

    Escape,
}

/// <summary>
/// The keys of the media bar, the same on Windows and on the Mac: select all,
/// remove what is picked (after asking) and, with several picked, let them
/// go. Each window only says which key it was; a key that is not the bar's
/// goes on to what it always does.
/// </summary>
public static class MediaBarKeys
{
    /// <summary>
    /// Whether the bar would use the key now, without doing anything: a window
    /// whose shortcuts run before the bar sees the key (Avalonia) asks first,
    /// so Esc with one card picked still goes on to switch the output off.
    /// </summary>
    public static bool Takes(MainViewModel vm, MediaBarKey key) => key switch
    {
        MediaBarKey.SelectAll => true,
        MediaBarKey.Delete => vm.MediaSelection.Count > 0,
        // Only with several picked: a lone card stays picked after a click
        // that projected it, and Esc there must still switch the output off.
        MediaBarKey.Escape => vm.MediaSelection.Count > 1,
        _ => false,
    };

    /// <summary>True when the bar used the key, so the window stops it there.</summary>
    public static bool Press(MainViewModel vm, MediaBarKey key)
    {
        if (!Takes(vm, key))
            return false;

        switch (key)
        {
            case MediaBarKey.SelectAll:
                vm.SelectAllMedia();
                break;
            case MediaBarKey.Delete:
                vm.DeleteSelectedMedia();
                break;
            case MediaBarKey.Escape:
                vm.ClearMediaSelection();
                break;
        }

        return true;
    }
}
